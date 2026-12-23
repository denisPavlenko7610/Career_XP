using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RequirementEvaluatorTests
	{
		private static ClassicCatalog _catalog;

		private static ClassicCatalog Catalog
		{
			get
			{
				if (_catalog == null)
				{
					string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

					_catalog = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8)).Load();
				}

				return _catalog;
			}
		}

		private static ContentId Id(string value)
		{
			return ContentId.Create(value);
		}

		private static CharacterState State(long money = 15000, long xp = 0, int karma = 0, int satiety = 80, int energy = 85)
		{
			return CharacterState.StartNew(new StartingConfig(money, xp, karma, satiety, energy, 480));
		}

		private static RequirementContext Context(CharacterState state, string rank = "classic.rank.01", string[] courses = null, string[] software = null, int pcRating = 10, int wins = 0)
		{
			List<ContentId> courseIds = new List<ContentId>();
			List<ContentId> softwareIds = new List<ContentId>();

			foreach (string course in courses ?? new string[0])
			{
				courseIds.Add(Id(course));
			}

			foreach (string item in software ?? new string[0])
			{
				softwareIds.Add(Id(item));
			}

			return new RequirementContext(state, Catalog.Ranks, Id(rank), courseIds, softwareIds, pcRating, wins);
		}

		private static RequirementNode Single(RequirementKind kind, int amount)
		{
			return RequirementNode.OfAmount(Id("test.owner"), kind, amount);
		}

		[TestCase(15000L, RequirementFailure.None)]
		[TestCase(14999L, RequirementFailure.None)]
		public void Purchase_EnoughMoney_IsMet(long money, RequirementFailure expected)
		{
			Assert.AreEqual(expected, RequirementEvaluator.CheckPurchase(Money.FromCents(12000), State(money)).Reason);
		}

		[Test]
		public void Purchase_OneCentShort_IsRefusedWithoutChange()
		{
			CharacterState state = State(499);

			RequirementResult result = RequirementEvaluator.CheckPurchase(Money.FromCents(500), state);

			Assert.AreEqual(RequirementFailure.NotEnoughMoney, result.Reason);
			Assert.AreEqual(499, state.MoneyMinor);
			Assert.IsTrue(RequirementEvaluator.CheckPurchase(Money.FromCents(500), State(500)).IsMet);
		}

		[Test]
		public void Action_WorkWithLowEnergy_IsRefusedWithActionIdAndNoChange()
		{
			ActionDefinition work = Catalog.Actions.Get(Id("classic.action.work_4"));
			CharacterState state = State(energy: 14);

			RequirementResult result = RequirementEvaluator.CheckAction(work, state);

			Assert.AreEqual(RequirementFailure.EnergyTooLow, result.Reason);
			Assert.AreEqual(work.Id, result.Reference);
			Assert.AreEqual(14, state.Energy);
			Assert.AreEqual(80, state.Satiety);
		}

		[Test]
		public void Action_CostBeyondEnergy_IsRefusedEvenAboveThreshold()
		{
			ActionDefinition work = Catalog.Actions.Get(Id("classic.action.work_4"));

			Assert.AreEqual(RequirementFailure.EnergyTooLow, RequirementEvaluator.CheckAction(work, State(energy: 20)).Reason);
			Assert.IsTrue(RequirementEvaluator.CheckAction(work, State(energy: 32)).IsMet);
		}

		[Test]
		public void Action_LowSatiety_IsRefused()
		{
			ActionDefinition work = Catalog.Actions.Get(Id("classic.action.work_1"));

			Assert.AreEqual(RequirementFailure.SatietyTooLow, RequirementEvaluator.CheckAction(work, State(satiety: 19)).Reason);
		}

		[Test]
		public void Action_FoodAidWithNothing_IsAlwaysMet()
		{
			ActionDefinition aid = Catalog.Actions.Get(Id("classic.action.food_aid"));

			Assert.IsTrue(RequirementEvaluator.CheckAction(aid, State(money: 0, satiety: 0, energy: 0)).IsMet);
		}

		[TestCase(RequirementKind.MinXp, 50, 49L, 0, RequirementFailure.XpTooLow)]
		[TestCase(RequirementKind.MinXp, 50, 50L, 0, RequirementFailure.None)]
		[TestCase(RequirementKind.MinKarma, 30, 0L, 29, RequirementFailure.KarmaTooLow)]
		[TestCase(RequirementKind.MinKarma, 30, 0L, 30, RequirementFailure.None)]
		[TestCase(RequirementKind.MinKarma, -30, 0L, -31, RequirementFailure.KarmaTooLow)]
		public void Leaf_Thresholds_AreInclusive(RequirementKind kind, int amount, long xp, int karma, RequirementFailure expected)
		{
			CharacterState state = State(xp: xp, karma: karma);

			Assert.AreEqual(expected, RequirementEvaluator.Evaluate(Single(kind, amount), Context(state)).Reason);
		}

		[Test]
		public void Leaf_PcRatingAndWins_AreChecked()
		{
			CharacterState state = State();

			Assert.AreEqual(RequirementFailure.PcRatingTooLow, RequirementEvaluator.Evaluate(Single(RequirementKind.MinPcRating, 25), Context(state, pcRating: 24)).Reason);
			Assert.IsTrue(RequirementEvaluator.Evaluate(Single(RequirementKind.MinPcRating, 25), Context(state, pcRating: 25)).IsMet);
			Assert.AreEqual(RequirementFailure.TournamentWinsTooLow, RequirementEvaluator.Evaluate(Single(RequirementKind.TournamentWins, 1), Context(state)).Reason);
			Assert.IsTrue(RequirementEvaluator.Evaluate(Single(RequirementKind.TournamentWins, 1), Context(state, wins: 1)).IsMet);
		}

		[Test]
		public void Leaf_Rank_MeansAtLeastThatRank()
		{
			RequirementNode node = RequirementNode.OfReference(Id("test.owner"), RequirementKind.Rank, Id("classic.rank.03"));
			CharacterState state = State();

			RequirementResult low = RequirementEvaluator.Evaluate(node, Context(state, rank: "classic.rank.02"));

			Assert.AreEqual(RequirementFailure.RankTooLow, low.Reason);
			Assert.AreEqual(Id("classic.rank.03"), low.Reference);
			Assert.IsTrue(RequirementEvaluator.Evaluate(node, Context(state, rank: "classic.rank.03")).IsMet);
			Assert.IsTrue(RequirementEvaluator.Evaluate(node, Context(state, rank: "classic.rank.10")).IsMet);
		}

		[Test]
		public void Leaf_CourseAndSoftware_ReportMissingId()
		{
			CharacterState state = State();
			RequirementNode course = RequirementNode.OfReference(Id("test.owner"), RequirementKind.Course, Id("classic.course.sql"));
			RequirementNode software = RequirementNode.OfReference(Id("test.owner"), RequirementKind.Software, Id("classic.software.ide"));

			RequirementResult missingCourse = RequirementEvaluator.Evaluate(course, Context(state));
			RequirementResult missingSoftware = RequirementEvaluator.Evaluate(software, Context(state));

			Assert.AreEqual(RequirementFailure.CourseMissing, missingCourse.Reason);
			Assert.AreEqual(Id("classic.course.sql"), missingCourse.Reference);
			Assert.AreEqual(RequirementFailure.SoftwareMissing, missingSoftware.Reason);
			Assert.IsTrue(RequirementEvaluator.Evaluate(course, Context(state, courses: new[] { "classic.course.sql" })).IsMet);
			Assert.IsTrue(RequirementEvaluator.Evaluate(software, Context(state, software: new[] { "classic.software.ide" })).IsMet);
		}

		[Test]
		public void Any_OneMetAlternative_IsEnough()
		{
			RequirementNode node = RequirementNode.Any(Id("test.owner"), new[]
			{
				RequirementNode.OfReference(Id("test.owner"), RequirementKind.Course, Id("classic.course.sql")),
				RequirementNode.OfReference(Id("test.owner"), RequirementKind.Software, Id("classic.software.ide"))
			});

			Assert.IsTrue(RequirementEvaluator.Evaluate(node, Context(State(), software: new[] { "classic.software.ide" })).IsMet);
			Assert.AreEqual(RequirementFailure.NoAlternativeMet, RequirementEvaluator.Evaluate(node, Context(State())).Reason);
		}

		[Test]
		public void ForGig_NullGig_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => RequirementEvaluator.ForGig(null));

			Assert.AreEqual("gig", exception.ParamName);
		}

		[Test]
		public void All_ReportsFirstFailingPart()
		{
			RequirementNode node = RequirementNode.All(Id("test.owner"), new[]
			{
				Single(RequirementKind.MinXp, 10),
				Single(RequirementKind.MinKarma, 50)
			});

			Assert.AreEqual(RequirementFailure.XpTooLow, RequirementEvaluator.Evaluate(node, Context(State())).Reason);
			Assert.AreEqual(RequirementFailure.KarmaTooLow, RequirementEvaluator.Evaluate(node, Context(State(xp: 10))).Reason);
		}

		[TestCase("classic.gig.01", "classic.rank.01")]
		[TestCase("classic.gig.02", "classic.rank.01")]
		[TestCase("classic.gig.03", "classic.rank.01")]
		[TestCase("classic.gig.04", "classic.rank.02")]
		[TestCase("classic.gig.05", "classic.rank.02")]
		[TestCase("classic.gig.06", "classic.rank.02")]
		[TestCase("classic.gig.07", "classic.rank.03")]
		public void EarlyGig_ExactRankAndPcRating_AreAvailable(string gigId, string rankId)
		{
			GigDefinition gig = Catalog.Gigs.Get(Id(gigId));
			RequirementNode requirements = RequirementEvaluator.ForGig(gig);
			string[] softwareIds = gig.RequiredSoftwareId.HasValue
				? new string[] { gig.RequiredSoftwareId.Value.Value }
				: new string[0];
			CharacterState state = State();

			RequirementResult exactBoundary = RequirementEvaluator.Evaluate(
				requirements,
				Context(state, rank: rankId, software: softwareIds, pcRating: 10));
			RequirementResult belowPcBoundary = RequirementEvaluator.Evaluate(
				requirements,
				Context(state, rank: rankId, software: softwareIds, pcRating: 9));

			Assert.IsTrue(exactBoundary.IsMet, gigId);
			Assert.AreEqual(RequirementFailure.PcRatingTooLow, belowPcBoundary.Reason, gigId);
		}

		[TestCase("classic.gig.04", "classic.rank.01")]
		[TestCase("classic.gig.05", "classic.rank.01")]
		[TestCase("classic.gig.06", "classic.rank.01")]
		[TestCase("classic.gig.07", "classic.rank.02")]
		public void EarlyGig_RankBelowRequirement_IsRefused(string gigId, string currentRankId)
		{
			GigDefinition gig = Catalog.Gigs.Get(Id(gigId));
			RequirementResult result = RequirementEvaluator.Evaluate(
				RequirementEvaluator.ForGig(gig),
				Context(State(), rank: currentRankId, software: new[] { "classic.software.editor" }, pcRating: 10));

			Assert.AreEqual(RequirementFailure.RankTooLow, result.Reason, gigId);
		}

		[Test]
		public void ForPromotion_NullRank_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => RequirementEvaluator.ForPromotion(null));

			Assert.AreEqual("rank", exception.ParamName);
		}

		[Test]
		public void Gig_RealDefinition_NeedsRankRatingAndSoftware()
		{
			GigDefinition gig = Catalog.Gigs.Get(Id("classic.gig.07"));
			RequirementNode node = RequirementEvaluator.ForGig(gig);
			CharacterState state = State();

			Assert.AreEqual(RequirementFailure.RankTooLow, RequirementEvaluator.Evaluate(node, Context(state, rank: "classic.rank.02")).Reason);
			Assert.AreEqual(RequirementFailure.SoftwareMissing, RequirementEvaluator.Evaluate(node, Context(state, rank: "classic.rank.03")).Reason);
			Assert.IsTrue(RequirementEvaluator.Evaluate(node, Context(state, rank: "classic.rank.03", software: new[] { "classic.software.editor" })).IsMet);
		}

		[Test]
		public void Promotion_RealRank_ChecksXpCourseKarmaAndWins()
		{
			CareerRankDefinition rank = Catalog.Ranks.Get(Id("classic.rank.10"));
			RequirementNode node = RequirementEvaluator.ForPromotion(rank);

			Assert.AreEqual(RequirementFailure.XpTooLow, RequirementEvaluator.Evaluate(node, Context(State(xp: 14999, karma: 70), pcRating: 85, wins: 1)).Reason);
			Assert.AreEqual(RequirementFailure.TournamentWinsTooLow, RequirementEvaluator.Evaluate(node, Context(State(xp: 15000, karma: 70), pcRating: 85)).Reason);
			Assert.IsTrue(RequirementEvaluator.Evaluate(node, Context(State(xp: 15000, karma: 70), pcRating: 85, wins: 1)).IsMet);
		}

		[Test]
		public void Evaluate_DoesNotChangeState()
		{
			CharacterState state = State(money: 100, xp: 5, karma: 3, satiety: 10, energy: 12);
			RequirementNode node = RequirementEvaluator.ForPromotion(Catalog.Ranks.Get(Id("classic.rank.05")));

			RequirementEvaluator.Evaluate(node, Context(state));

			Assert.AreEqual(100, state.MoneyMinor);
			Assert.AreEqual(5, state.Xp);
			Assert.AreEqual(3, state.Karma);
			Assert.AreEqual(10, state.Satiety);
			Assert.AreEqual(12, state.Energy);
		}

		[Test]
		public void InvalidArguments_AreRefused()
		{
			CharacterState state = State();

			Assert.Throws<ArgumentNullException>(() => RequirementEvaluator.Evaluate(null, Context(state)));
			Assert.Throws<ArgumentNullException>(() => RequirementEvaluator.Evaluate(Single(RequirementKind.MinXp, 1), null));
			Assert.Throws<ArgumentException>(() => Context(state, rank: "classic.rank.99"));
			Assert.Throws<ArgumentOutOfRangeException>(() => Context(state, pcRating: -1));
			Assert.Throws<ArgumentNullException>(() => RequirementEvaluator.CheckAction(null, state));
		}
	}
}
