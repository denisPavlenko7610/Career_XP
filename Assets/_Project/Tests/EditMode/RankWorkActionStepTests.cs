using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RankWorkActionStepTests
	{
		private const string RankId = "classic.rank.01";
		private const string RankWorkHandlerId = "rank_work";

		private static GameState CreateState(long moneyMinor = 15000)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, 480);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 1);
		}

		private static CareerRankDefinition CreateRank(long payMinorPerHour = 800)
		{
			return new CareerRankDefinition(
				ContentId.Create(RankId),
				"test.rank.work.name",
				1,
				0,
				payMinorPerHour,
				0,
				null,
				-100,
				0);
		}

		private static ActionDefinition CreateAction(string handlerId = RankWorkHandlerId)
		{
			ContentId actionId = ContentId.Create("test.action.rank_work");

			return new ActionDefinition(
				actionId,
				"test.action.rank_work.name",
				GameCalendar.MinutesPerHour,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0),
				0,
				handlerId);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new RankWorkActionStep(null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void Apply_NullState_ThrowsArgumentNullException()
		{
			RankWorkActionStep step = new RankWorkActionStep(new ContentCatalog<CareerRankDefinition>(new[] { CreateRank() }));

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => step.Apply(null, CreateAction()));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Apply_NullAction_ThrowsArgumentNullException()
		{
			RankWorkActionStep step = new RankWorkActionStep(new ContentCatalog<CareerRankDefinition>(new[] { CreateRank() }));

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => step.Apply(CreateState(), null));

			Assert.AreEqual("action", exception.ParamName);
		}

		[Test]
		public void Apply_RankWorkAction_DepositsConfiguredHourlyPay()
		{
			GameState state = CreateState(1000);
			RankWorkActionStep step = new RankWorkActionStep(new ContentCatalog<CareerRankDefinition>(new[] { CreateRank() }));

			step.Apply(state, CreateAction());

			Assert.AreEqual(1800, state.Character.Wallet.Balance.Cents);
		}

		[Test]
		public void Apply_OtherHandler_DoesNotChangeWallet()
		{
			GameState state = CreateState(1000);
			RankWorkActionStep step = new RankWorkActionStep(new ContentCatalog<CareerRankDefinition>(Array.Empty<CareerRankDefinition>()));

			step.Apply(state, CreateAction("different_handler"));

			Assert.AreEqual(1000, state.Character.Wallet.Balance.Cents);
		}

		[Test]
		public void Apply_ActiveRankMissingFromCatalog_ThrowsInvalidOperationException()
		{
			GameState state = CreateState();
			RankWorkActionStep step = new RankWorkActionStep(new ContentCatalog<CareerRankDefinition>(Array.Empty<CareerRankDefinition>()));

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => step.Apply(state, CreateAction()));

			Assert.AreEqual("The active career rank is missing from the catalog", exception.Message);
		}

		[Test]
		public void Apply_WorkRewardWouldOverflowWallet_ThrowsOverflowExceptionWithoutDeposit()
		{
			long startingBalance = long.MaxValue - 799;
			GameState state = CreateState(startingBalance);
			RankWorkActionStep step = new RankWorkActionStep(new ContentCatalog<CareerRankDefinition>(new[] { CreateRank() }));

			OverflowException exception = Assert.Throws<OverflowException>(
				() => step.Apply(state, CreateAction()));

			Assert.AreEqual("work reward would exceed the maximum money amount", exception.Message);
			Assert.AreEqual(startingBalance, state.Character.Wallet.Balance.Cents);
		}
	}
}