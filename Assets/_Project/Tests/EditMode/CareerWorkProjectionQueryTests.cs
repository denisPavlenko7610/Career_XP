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
		public void GetProjection_StartingState_ReturnsCurrentAndNextRankAndAllGigs()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			CareerWorkProjectionQueryService query = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);

			CareerWorkProjection projection = query.GetProjection();

			Assert.AreEqual("classic.rank.01", projection.CurrentRank.Id.Value);
			Assert.AreEqual("classic.rank.02", projection.NextRank.Id.Value);
			Assert.AreEqual(0, projection.CurrentXp);
			Assert.AreEqual(21, projection.Gigs.Count);
			Assert.IsTrue(projection.Gigs[0].IsAvailable);
			Assert.AreEqual(1200, projection.Gigs[0].RewardMinor);
			Assert.AreEqual(RequirementFailure.XpTooLow, projection.NextRank.Failure);
			Assert.AreEqual(RequirementFailure.RankTooLow, projection.Gigs[3].Failure);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.Throws<System.NotSupportedException>(() => ((System.Collections.Generic.IList<CareerGigProjection>)projection.Gigs).Clear());
		}

		[TestCase(49, false, RequirementFailure.XpTooLow)]
		[TestCase(50, true, RequirementFailure.None)]
		public void GetProjection_PromotionAtXpBoundary_UsesSavedCourseAndXp(long xp, bool expectedAvailable, RequirementFailure expectedFailure)
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(xp);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			CareerWorkProjectionQueryService query = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs);

			CareerWorkProjection projection = query.GetProjection();

			Assert.AreEqual(expectedAvailable, projection.NextRank.IsAvailable);
			Assert.AreEqual(expectedFailure, projection.NextRank.Failure);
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