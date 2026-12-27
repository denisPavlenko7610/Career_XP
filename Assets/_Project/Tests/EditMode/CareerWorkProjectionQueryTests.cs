using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CareerWorkProjectionQueryTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(gameDataRoot, path), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long xp = 0, int energy = 85, int pcRating = 10)
		{
			return GameState.StartNew(
				new StartingConfig(15000, xp, 0, 80, energy, 480, pcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			System.ArgumentNullException exception = Assert.Throws<System.ArgumentNullException>(
				() => new CareerWorkProjectionQueryService(null, null, null));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			GameState state = CreateState();
			System.ArgumentNullException exception = Assert.Throws<System.ArgumentNullException>(
				() => new CareerWorkProjectionQueryService(state, null, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void Constructor_NullGigs_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			System.ArgumentNullException exception = Assert.Throws<System.ArgumentNullException>(
				() => new CareerWorkProjectionQueryService(state, catalog.Ranks, null));

			Assert.AreEqual("gigs", exception.ParamName);
		}

		[Test]
		public void GetProjection_StartingState_ReturnsCurrentAndNextRankAndAllGigs()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			CareerWorkProjectionQueryService query = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);

			CareerWorkProjection projection = query.GetProjection();

			Assert.AreEqual("classic.rank.01", projection.CurrentRank.Id.Value);
			Assert.AreEqual("classic.rank.02", projection.NextRank.Id.Value);
			Assert.AreEqual(10, projection.Ranks.Count);
			Assert.AreSame(projection.CurrentRank, projection.Ranks[0]);
			Assert.AreSame(projection.NextRank, projection.Ranks[1]);
			Assert.IsTrue(projection.Ranks[0].IsCurrent);
			Assert.IsTrue(projection.Ranks[1].IsNext);
			Assert.IsFalse(projection.Ranks[2].IsCurrent);
			Assert.IsFalse(projection.Ranks[2].IsReached);
			Assert.IsFalse(projection.Ranks[2].IsNext);
			Assert.IsFalse(projection.Ranks[1].XpRequirementMet);
			Assert.IsFalse(projection.Ranks[9].PcRatingRequirementMet);
			Assert.IsFalse(projection.Ranks[9].TournamentWinsRequirementMet);
			Assert.Throws<System.NotSupportedException>(() => ((System.Collections.Generic.IList<CareerRankProjection>)projection.Ranks).Clear());
			Assert.AreEqual(0, projection.CurrentXp);
			Assert.AreEqual(21, projection.Gigs.Count);
			Assert.IsTrue(projection.Gigs[0].IsAvailable);
			Assert.AreEqual(1200, projection.Gigs[0].RewardMinor);
			Assert.AreEqual(RequirementFailure.XpTooLow, projection.NextRank.Failure);
			Assert.IsFalse(projection.NextRank.RequiredCourseCompleted);
			Assert.AreEqual(catalog.Ranks.Get(ContentId.Create("classic.rank.01")).NameKey, projection.Gigs[3].CurrentRankNameKey);
			Assert.AreEqual(catalog.Ranks.Get(ContentId.Create("classic.rank.02")).NameKey, projection.Gigs[3].RequiredRankNameKey);
			Assert.AreEqual(10, projection.Gigs[3].CurrentPcRating);
			Assert.AreEqual(85, projection.Gigs[3].CurrentEnergy);
			Assert.AreEqual(RequirementFailure.RankTooLow, projection.Gigs[3].Failure);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.Throws<System.NotSupportedException>(() => ((System.Collections.Generic.IList<CareerGigProjection>)projection.Gigs).Clear());
		}

		[Test]
		public void GetProjection_RankLadderMatchesCatalogOrder()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			CareerWorkProjection projection = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs).GetProjection();

			Assert.AreEqual(catalog.Ranks.Count, projection.Ranks.Count);

			for (int index = 0; index < catalog.Ranks.Count; index++)
			{
				Assert.AreEqual(catalog.Ranks.All[index].Id, projection.Ranks[index].Id);
				Assert.AreEqual(catalog.Ranks.All[index].Rank, projection.Ranks[index].Rank);
			}
		}

		[TestCase(79, false, RequirementFailure.XpTooLow)]
		[TestCase(80, true, RequirementFailure.None)]
		public void GetProjection_PromotionAtXpBoundary_UsesSavedCourseAndXp(long xp, bool expectedAvailable, RequirementFailure expectedFailure)
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(xp);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			CareerWorkProjectionQueryService query = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);

			CareerWorkProjection projection = query.GetProjection();

			Assert.AreEqual(expectedAvailable, projection.NextRank.IsAvailable);
			Assert.AreEqual(expectedFailure, projection.NextRank.Failure);
			Assert.IsTrue(projection.NextRank.RequiredCourseCompleted);
			Assert.AreEqual(xp >= 80, projection.NextRank.XpRequirementMet);
		}

		[Test]
		public void GetProjection_MaximumRank_HasNoNextRankAndMarksPriorRanksReached()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(15000, pcRating: 85);
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create("classic.rank.10"), new ContentId[0], 1));
			CareerWorkProjection projection = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs).GetProjection();

			Assert.AreEqual(10, projection.Ranks.Count);
			Assert.IsNull(projection.NextRank);
			Assert.AreSame(projection.Ranks[9], projection.CurrentRank);
			Assert.IsTrue(projection.Ranks[9].IsCurrent);

			for (int index = 0; index < projection.Ranks.Count - 1; index++)
			{
				Assert.IsTrue(projection.Ranks[index].IsReached, projection.Ranks[index].Id.Value);
				Assert.IsFalse(projection.Ranks[index].IsCurrent, projection.Ranks[index].Id.Value);
			}
		}

		[TestCase(8, 10, true, RequirementFailure.None)]
		[TestCase(7, 10, false, RequirementFailure.EnergyTooLow)]
		[TestCase(85, 10, true, RequirementFailure.None)]
		[TestCase(85, 9, false, RequirementFailure.PcRatingTooLow)]
		public void GetProjection_GigAtEnergyAndPcBoundaries_ReportsAvailability(
			int energy,
			int pcRating,
			bool expectedAvailable,
			RequirementFailure expectedFailure)
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(energy: energy, pcRating: pcRating);
			CareerWorkProjectionQueryService query = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);

			CareerGigProjection gig = query.GetProjection().Gigs[0];

			Assert.AreEqual(expectedAvailable, gig.IsAvailable);
			Assert.AreEqual(expectedFailure, gig.Failure);
			Assert.AreEqual(pcRating, gig.CurrentPcRating);
			Assert.AreEqual(energy, gig.CurrentEnergy);
		}

		[Test]
		public void TryGetProjection_WithClassicCatalog_IncludesCareerDataInSessionSnapshot()
		{
			ClassicCatalog catalog = LoadCatalog();
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(), 17, 1));
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalog);

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);
				Assert.IsNotNull(projection.CareerWork);
				Assert.AreEqual(session.SessionId, projection.SessionId);
				Assert.AreEqual(21, projection.CareerWork.Gigs.Count);
				Assert.AreEqual(0, projection.Revision);
			}
		}
	}
}