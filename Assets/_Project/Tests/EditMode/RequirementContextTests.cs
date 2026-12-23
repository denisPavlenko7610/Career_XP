using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RequirementContextTests
	{
		private static ContentId RankId(int rank)
		{
			return ContentId.Create("test.rank." + rank);
		}

		private static ContentCatalog<CareerRankDefinition> CreateRanks()
		{
			CareerRankDefinition[] ranks =
			{
				new CareerRankDefinition(RankId(1), "test.rank.1.name", 1, 0, 0, 0, null, 0, 0),
				new CareerRankDefinition(RankId(2), "test.rank.2.name", 2, 0, 0, 0, null, 0, 0),
				new CareerRankDefinition(RankId(3), "test.rank.3.name", 3, 0, 0, 0, null, 0, 0)
			};

			return new ContentCatalog<CareerRankDefinition>(ranks);
		}

		private static CharacterState CreateCharacter()
		{
			return CharacterState.StartNew(new StartingConfig(15000, 0, 0, 80, 85, 480));
		}

		private static RequirementContext CreateContext(int currentRank = 2, int pcRating = 0, int tournamentWins = 0)
		{
			return new RequirementContext(
				CreateCharacter(),
				CreateRanks(),
				RankId(currentRank),
				null,
				null,
				pcRating,
				tournamentWins);
		}

		[Test]
		public void Constructor_NullCharacter_ThrowsArgumentNullException()
		{
			ContentCatalog<CareerRankDefinition> ranks = CreateRanks();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new RequirementContext(null, ranks, RankId(1), null, null, 0, 0));

			Assert.AreEqual("character", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new RequirementContext(CreateCharacter(), null, RankId(1), null, null, 0, 0));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void Constructor_UnknownCurrentRank_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new RequirementContext(CreateCharacter(), CreateRanks(), RankId(4), null, null, 0, 0));

			Assert.AreEqual("currentRankId", exception.ParamName);
			StringAssert.StartsWith("Unknown current rank", exception.Message);
		}

		[TestCase(-1)]
		public void Constructor_NegativePcRating_ThrowsArgumentOutOfRangeException(int pcRating)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateContext(pcRating: pcRating));

			Assert.AreEqual("pcRating", exception.ParamName);
		}

		[TestCase(-1)]
		public void Constructor_NegativeTournamentWins_ThrowsArgumentOutOfRangeException(int tournamentWins)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateContext(tournamentWins: tournamentWins));

			Assert.AreEqual("tournamentWins", exception.ParamName);
		}

		[Test]
		public void Constructor_ValidInputs_StoresRequirements()
		{
			CharacterState character = CreateCharacter();
			ContentId courseId = ContentId.Create("test.course");
			ContentId softwareId = ContentId.Create("test.software");
			List<ContentId> completedCourses = new List<ContentId> { courseId };
			List<ContentId> ownedSoftware = new List<ContentId> { softwareId };

			RequirementContext context = new RequirementContext(
				character,
				CreateRanks(),
				RankId(2),
				completedCourses,
				ownedSoftware,
				42,
				3);

			Assert.AreSame(character, context.Character);
			Assert.AreEqual(RankId(2), context.CurrentRankId);
			Assert.AreEqual(42, context.PcRating);
			Assert.AreEqual(3, context.TournamentWins);
			Assert.IsTrue(context.HasCourse(courseId));
			Assert.IsTrue(context.HasSoftware(softwareId));
		}

		[Test]
		public void Constructor_ZeroPcRatingAndTournamentWins_AcceptsBoundary()
		{
			RequirementContext context = CreateContext();

			Assert.AreEqual(0, context.PcRating);
			Assert.AreEqual(0, context.TournamentWins);
		}

		[TestCase(1, true)]
		[TestCase(2, true)]
		[TestCase(3, false)]
		public void HasReachedRank_RequiredRankAtOrBelowCurrentRank_ReturnsExpected(int requiredRank, bool expected)
		{
			RequirementContext context = CreateContext();

			bool reached = context.HasReachedRank(RankId(requiredRank));

			Assert.AreEqual(expected, reached);
		}

		[Test]
		public void HasReachedRank_UnknownRequiredRank_ReturnsFalse()
		{
			RequirementContext context = CreateContext();

			bool reached = context.HasReachedRank(RankId(4));

			Assert.IsFalse(reached);
		}
	}
}