using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PromotionCommandHandlerTests
	{
		private static readonly ContentId RankOneId = ContentId.Create("classic.rank.01");
		private static readonly ContentId RankTwoId = ContentId.Create("classic.rank.02");
		private static readonly ContentId RankThreeId = ContentId.Create("classic.rank.03");
		private static readonly ContentId RequiredCourseId = ContentId.Create("classic.course.required");

		private static ContentCatalog<CareerRankDefinition> Ranks()
		{
			return new ContentCatalog<CareerRankDefinition>(new[]
			{
				new CareerRankDefinition(RankOneId, "rank.one.name", 1, 0, 800, 0, null, -100, 0),
				new CareerRankDefinition(RankTwoId, "rank.two.name", 2, 50, 1200, 25, RequiredCourseId, 0, 1),
				new CareerRankDefinition(RankThreeId, "rank.three.name", 3, 150, 1800, 25, RequiredCourseId, 0, 1)
			});
		}

		private static GameState NewState(long xp = 50, int karma = 0, int pcRating = 25, bool hasCourse = true, int tournamentWins = 1, PcEquipmentState equipment = null)
		{
			GameState state = GameState.StartNew(
				new StartingConfig(5000, xp, karma, 80, 85, 480, pcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				1,
				equipment);

			if (hasCourse)
			{
				state.Career.RecordCourseCompletion(RequiredCourseId);
			}

			for (int index = 0; index < tournamentWins; index++)
			{
				state.Career.RecordTournamentWin();
			}

			return state;
		}

		private static CommandResult Promote(GameState state, ContentId rankId, Guid operationId)
		{
			PromotionCommandHandler handler = new PromotionCommandHandler(state, Ranks());

			return handler.Handle(new PromoteCareerCommand(rankId, operationId));
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new PromotionCommandHandler(null, Ranks()));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			GameState state = NewState();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new PromotionCommandHandler(state, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void Handle_RequirementsMetAtExactThresholds_PromotesWithoutSpendingResources()
		{
			GameState state = NewState();
			long moneyBefore = state.Character.MoneyMinor;
			long xpBefore = state.Character.Xp;
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(RankTwoId, state.Career.CurrentRankId);
			Assert.AreEqual(moneyBefore, state.Character.MoneyMinor);
			Assert.AreEqual(xpBefore, state.Character.Xp);
			Assert.AreEqual(minuteBefore, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_XpBelowThreshold_RefusesWithoutChangingProgressionOrResources()
		{
			GameState state = NewState(xp: 49);

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.XpTooLow, result.Failure);
			Assert.AreEqual(RankOneId, state.Career.CurrentRankId);
			Assert.AreEqual(5000, state.Character.MoneyMinor);
			Assert.AreEqual(49, state.Character.Xp);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_PcRatingBelowThreshold_Refuses()
		{
			GameState state = NewState(pcRating: 24);

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.AreEqual(RequirementFailure.PcRatingTooLow, result.Failure);
			Assert.AreEqual(RankOneId, state.Career.CurrentRankId);
		}

		[Test]
		public void Handle_EquippedPartsAtPcRatingThreshold_SatisfyPromotionRequirement()
		{
			PcEquipmentState equipment = new PcEquipmentState();
			PcEquipmentDefinition item = new PcEquipmentDefinition(
				ContentId.Create("test.pc.cpu.1"),
				"test.pc.cpu.1.name",
				PcEquipmentSlot.Cpu,
				1,
				0,
				25m);
			equipment.TryAddOwnedItem(item);
			equipment.Equip(PcEquipmentSlot.Cpu, item.Id);
			GameState state = NewState(equipment: equipment);

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.AreEqual(25, state.PcRating);
			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(RankTwoId, state.Career.CurrentRankId);
		}

		[Test]
		public void Handle_RequiredCourseMissing_Refuses()
		{
			GameState state = NewState(hasCourse: false);

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.AreEqual(RequirementFailure.CourseMissing, result.Failure);
			Assert.AreEqual(RankOneId, state.Career.CurrentRankId);
		}

		[Test]
		public void Handle_KarmaBelowThreshold_Refuses()
		{
			GameState state = NewState(karma: -1);

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.AreEqual(RequirementFailure.KarmaTooLow, result.Failure);
			Assert.AreEqual(RankOneId, state.Career.CurrentRankId);
		}

		[Test]
		public void Handle_TournamentWinsBelowThreshold_Refuses()
		{
			GameState state = NewState(tournamentWins: 0);

			CommandResult result = Promote(state, RankTwoId, Guid.NewGuid());

			Assert.AreEqual(RequirementFailure.TournamentWinsTooLow, result.Failure);
			Assert.AreEqual(RankOneId, state.Career.CurrentRankId);
		}

		[Test]
		public void Handle_TargetSkipsRank_RefusesEvenWhenItsRequirementsAreMet()
		{
			GameState state = NewState(xp: 150);

			CommandResult result = Promote(state, RankThreeId, Guid.NewGuid());

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.RankTooLow, result.Failure);
			Assert.AreEqual(RankOneId, state.Career.CurrentRankId);
			Assert.AreEqual(5000, state.Character.MoneyMinor);
			Assert.AreEqual(150, state.Character.Xp);
		}

		[Test]
		public void Handle_ReplayedOperation_DoesNotPromoteAgain()
		{
			GameState state = NewState();
			PromotionCommandHandler handler = new PromotionCommandHandler(state, Ranks());
			PromoteCareerCommand command = new PromoteCareerCommand(RankTwoId, Guid.NewGuid());

			CommandResult first = handler.Handle(command);
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(RankTwoId, state.Career.CurrentRankId);
			Assert.AreEqual(50, state.Character.Xp);
		}
	}
}