using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CorporationCommandHandlerTests
	{
		private static readonly GameCalendar Calendar = new GameCalendar(30);
		private static readonly CorporationRequirements Requirements = new CorporationRequirements(3, 100000000);

		private static GameState NewGame(long startingMoneyMinor, int startMinute = 480)
		{
			return GameState.StartNew(
				new StartingConfig(startingMoneyMinor, 0, 0, 100, 100, startMinute),
				new NeedsConfig(0),
				Calendar,
				7);
		}

		private static void GivePlayerBusinesses(GameState state, int count)
		{
			for (int index = 0; index < count; index++)
			{
				ContentId businessId = ContentId.Create("classic.business." + (index + 1).ToString("00"));
				state.Businesses.TryPurchase(businessId, BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			}
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new OpenCorporationCommandHandler(null, Requirements));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRequirements_ThrowsArgumentNullException()
		{
			GameState state = NewGame(0);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new OpenCorporationCommandHandler(state, null));

			Assert.AreEqual("requirements", exception.ParamName);
		}

		[Test]
		public void Handle_ExactBusinessAndCapitalRequirementsAtMonthBoundary_CreatesWithoutSpending()
		{
			int boundaryMinute = checked((int)Calendar.MinutesPerMonth);
			GameState state = NewGame(Requirements.MinimumCapitalMinor, boundaryMinute);
			GivePlayerBusinesses(state, Requirements.MinimumBusinessCount);
			bool deposited = state.Bank.TryDeposit(Money.FromCents(Requirements.MinimumCapitalMinor / 2));
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Requirements);
			OpenCorporationCommand command = new OpenCorporationCommand(Guid.NewGuid());
			long walletBefore = state.Character.Wallet.Balance.Cents;
			long bankBefore = state.Bank.DepositBalance.Cents;

			CommandResult result = handler.Handle(command);

			Assert.IsTrue(deposited);
			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(0, result.MoneyDeltaMinor);
			Assert.AreEqual(0, result.XpDelta);
			Assert.IsTrue(state.Corporation.IsCreated);
			Assert.AreEqual(boundaryMinute, state.Corporation.CreatedAtMinute);
			Assert.AreEqual(boundaryMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(walletBefore, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(bankBefore, state.Bank.DepositBalance.Cents);
		}

		[Test]
		public void Handle_RepeatedCommandAndReload_DoNotCreateAnotherReward()
		{
			GameState state = NewGame(Requirements.MinimumCapitalMinor);
			GivePlayerBusinesses(state, Requirements.MinimumBusinessCount);
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Requirements);
			OpenCorporationCommand command = new OpenCorporationCommand(Guid.NewGuid());

			CommandResult first = handler.Handle(command);
			CommandResult replay = handler.Handle(command);
			GameStateSnapshot snapshot = state.Capture();
			GameState loadedState = NewGame(0);
			loadedState.Restore(snapshot);
			OpenCorporationCommandHandler loadedHandler = new OpenCorporationCommandHandler(loadedState, Requirements);
			CommandResult repeatedAfterLoad = loadedHandler.Handle(new OpenCorporationCommand(Guid.NewGuid()));

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.IsTrue(replay.Succeeded);
			Assert.AreEqual(CommandStatus.CorporationAlreadyCreated, repeatedAfterLoad.Status);
			Assert.AreEqual(first.MinuteAfter, loadedState.Corporation.CreatedAtMinute);
			Assert.AreEqual(state.Character.Wallet.Balance, loadedState.Character.Wallet.Balance);
			Assert.AreEqual(state.Bank.DepositBalance, loadedState.Bank.DepositBalance);
			Assert.AreEqual(0, repeatedAfterLoad.MoneyDeltaMinor);
			Assert.AreEqual(0, repeatedAfterLoad.XpDelta);
		}

		[Test]
		public void Handle_OnlyTwoPlayerBusinesses_RefusesWithoutCreating()
		{
			GameState state = NewGame(Requirements.MinimumCapitalMinor);
			GivePlayerBusinesses(state, 2);
			state.Businesses.TryPurchase(
				ContentId.Create("classic.business.03"),
				ContentId.Create("player.other"),
				state.Clock.TotalMinutes);
			long walletBefore = state.Character.Wallet.Balance.Cents;
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Requirements);

			CommandResult result = handler.Handle(new OpenCorporationCommand(Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.CorporationBusinessRequirementNotMet, result.Status);
			Assert.IsFalse(state.Corporation.IsCreated);
			Assert.AreEqual(walletBefore, state.Character.Wallet.Balance.Cents);
		}

		[Test]
		public void Handle_CapitalOneCentBelowRequirement_RefusesWithoutCreating()
		{
			GameState state = NewGame(Requirements.MinimumCapitalMinor - 1);
			GivePlayerBusinesses(state, Requirements.MinimumBusinessCount);
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Requirements);

			CommandResult result = handler.Handle(new OpenCorporationCommand(Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.CorporationCapitalRequirementNotMet, result.Status);
			Assert.IsFalse(state.Corporation.IsCreated);
			Assert.AreEqual(Requirements.MinimumCapitalMinor - 1, state.Character.Wallet.Balance.Cents);
		}
	}
}