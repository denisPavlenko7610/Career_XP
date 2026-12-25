using System;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BankTransferTests
	{
		private static GameState NewGame(long money = 1000)
		{
			return GameState.StartNew(
				new StartingConfig(money, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => new BankTransferCommandHandler(null));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void TryParsePositiveCents_AcceptsPositiveAsciiDigits()
		{
			bool parsed = Money.TryParsePositiveCents("0007", out Money amount);
			bool parsedMaximum = Money.TryParsePositiveCents("9223372036854775807", out Money maximum);

			Assert.IsTrue(parsed);
			Assert.AreEqual(7, amount.Cents);
			Assert.IsTrue(parsedMaximum);
			Assert.AreEqual(long.MaxValue, maximum.Cents);
		}

		[Test]
		public void TryParsePositiveCents_RejectsInvalidOrOutOfRangeInput()
		{
			string[] invalidValues = new string[]
			{
				null,
				string.Empty,
				"0",
				"-1",
				"+1",
				" 1",
				"1 ",
				"1.00",
				"1,00",
				"9223372036854775808",
				"１２"
			};

			foreach (string value in invalidValues)
			{
				bool parsed = Money.TryParsePositiveCents(value, out Money amount);

				Assert.IsFalse(parsed, "Invalid cents input must be rejected: " + value);
				Assert.AreEqual(0, amount.Cents, "Rejected input must not produce money");
			}
		}

		[Test]
		public void Handle_DepositAmount_PreservesCombinedBalance()
		{
			GameState state = NewGame();
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			long totalBefore = state.Character.Wallet.Balance.Cents + state.Bank.DepositBalance.Cents;
			Guid operationId = Guid.NewGuid();

			CommandResult result = handler.Handle(new BankTransferCommand(BankTransferDirection.Deposit, "125", operationId));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(totalBefore, state.Character.Wallet.Balance.Cents + state.Bank.DepositBalance.Cents);
			Assert.AreEqual(875, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(125, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(0, state.Bank.MinimumBalanceThisMonth.Cents);
			FinancialTransactionSnapshot entry = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(operationId.ToString("N"), entry.OperationId);
			Assert.AreEqual(FinancialTransactionType.BankDeposit, entry.Type);
			Assert.AreEqual(-125, entry.WalletDeltaCents);
			Assert.AreEqual(125, entry.DepositDeltaCents);
		}

		[Test]
		public void Handle_ReplayedAfterHandlerRecreation_DoesNotMoveMoneyTwice()
		{
			GameState state = NewGame();
			Guid operationId = Guid.NewGuid();
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "125", operationId);
			BankTransferCommandHandler firstHandler = new BankTransferCommandHandler(state);
			CommandResult first = firstHandler.Handle(command);
			GameState restoredState = NewGame();
			restoredState.Restore(state.Capture());
			BankTransferCommandHandler restoredHandler = new BankTransferCommandHandler(restoredState);

			CommandResult replay = restoredHandler.Handle(command);

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(875, restoredState.Character.Wallet.Balance.Cents);
			Assert.AreEqual(125, restoredState.Bank.DepositBalance.Cents);
			Assert.AreEqual(1, restoredState.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public async Task Handle_ReplayedAfterSaveLoad_DoesNotMoveMoneyTwice()
		{
			GameState state = NewGame();
			state.Bank.TryDeposit(Money.FromCents(300));
			Guid operationId = Guid.NewGuid();
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Withdraw, "200", operationId);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 17, 1));
				InMemorySavePort innerSavePort = new InMemorySavePort();
				GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(innerSavePort);
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
				AutoSaveCommandResult first = await autoSave.HandleAsync(session, handler, command);
				SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

				Assert.IsTrue(first.CommandResult.Succeeded);
				Assert.AreEqual(SaveStatus.Succeeded, first.SaveStatus);
				Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);

				GameState restoredState = NewGame();
				restoredState.Restore(new GameStateSnapshot(
					loaded.Data.Character,
					loaded.Data.TotalMinutes,
					loaded.Data.RandomState,
					bank: loaded.Data.Bank,
					financialJournal: loaded.Data.FinancialJournal,
					processedOperationIds: loaded.Data.ProcessedOperationIds));
				BankTransferCommandHandler restoredHandler = new BankTransferCommandHandler(restoredState);
				CommandResult replay = restoredHandler.Handle(command);

				Assert.IsTrue(replay.IsReplay);
				Assert.AreEqual(900, restoredState.Character.Wallet.Balance.Cents);
				Assert.AreEqual(100, restoredState.Bank.DepositBalance.Cents);
				Assert.AreEqual(1, restoredState.FinancialJournal.Capture().Entries.Count);
			}
		}

		[Test]
		public void Handle_WithdrawAmount_PreservesCombinedBalanceAndLowersMonthlyMinimum()
		{
			GameState state = NewGame();
			state.Bank.TryDeposit(Money.FromCents(400));
			state.Bank.BeginMonth();
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			long totalBefore = state.Character.Wallet.Balance.Cents + state.Bank.DepositBalance.Cents;

			CommandResult result = handler.Handle(new BankTransferCommand(BankTransferDirection.Withdraw, "125", Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(totalBefore, state.Character.Wallet.Balance.Cents + state.Bank.DepositBalance.Cents);
			Assert.AreEqual(725, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(275, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(275, state.Bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void Handle_TransferAll_MovesTheEntireSourceBalance()
		{
			GameState state = NewGame();
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			long totalBefore = state.Character.Wallet.Balance.Cents + state.Bank.DepositBalance.Cents;

			CommandResult deposit = handler.Handle(BankTransferCommand.TransferAll(BankTransferDirection.Deposit, Guid.NewGuid()));
			CommandResult withdraw = handler.Handle(BankTransferCommand.TransferAll(BankTransferDirection.Withdraw, Guid.NewGuid()));

			Assert.IsTrue(deposit.Succeeded);
			Assert.IsTrue(withdraw.Succeeded);
			Assert.AreEqual(totalBefore, state.Character.Wallet.Balance.Cents + state.Bank.DepositBalance.Cents);
			Assert.AreEqual(1000, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(0, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(0, state.Bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(2, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_InvalidAmount_RejectsWithoutChangingAccounts()
		{
			GameState state = NewGame();
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			string[] invalidValues = new string[] { null, string.Empty, "0", "-1", "1.5", "9223372036854775808" };

			foreach (string value in invalidValues)
			{
				CommandResult result = handler.Handle(new BankTransferCommand(BankTransferDirection.Deposit, value, Guid.NewGuid()));

				Assert.AreEqual(CommandStatus.InvalidAmount, result.Status);
				Assert.AreEqual(1000, state.Character.Wallet.Balance.Cents);
				Assert.AreEqual(0, state.Bank.DepositBalance.Cents);
				Assert.AreEqual(0, state.Bank.MinimumBalanceThisMonth.Cents);
			}

			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_InsufficientFunds_RejectsWithoutChangingAccounts()
		{
			GameState state = NewGame(100);
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);

			CommandResult deposit = handler.Handle(new BankTransferCommand(BankTransferDirection.Deposit, "101", Guid.NewGuid()));
			CommandResult withdraw = handler.Handle(new BankTransferCommand(BankTransferDirection.Withdraw, "1", Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, deposit.Status);
			Assert.AreEqual(CommandStatus.InsufficientFunds, withdraw.Status);
			Assert.AreEqual(100, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(0, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(0, state.Bank.MinimumBalanceThisMonth.Cents);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_RecipientBalanceWouldOverflow_RejectsWithoutChangingAccounts()
		{
			GameState bankFullState = NewGame(1);
			bankFullState.Bank.Restore(new BankAccountSnapshot(Money.FromCents(long.MaxValue), Money.FromCents(long.MaxValue)));
			BankTransferCommandHandler bankFullHandler = new BankTransferCommandHandler(bankFullState);
			CommandResult deposit = bankFullHandler.Handle(new BankTransferCommand(BankTransferDirection.Deposit, "1", Guid.NewGuid()));

			GameState walletFullState = NewGame(1);
			walletFullState.Character.Wallet.Restore(Money.FromCents(long.MaxValue));
			walletFullState.Bank.Restore(new BankAccountSnapshot(Money.FromCents(1), Money.FromCents(1)));
			BankTransferCommandHandler walletFullHandler = new BankTransferCommandHandler(walletFullState);
			CommandResult withdraw = walletFullHandler.Handle(new BankTransferCommand(BankTransferDirection.Withdraw, "1", Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.BankLimitExceeded, deposit.Status);
			Assert.AreEqual(1, bankFullState.Character.Wallet.Balance.Cents);
			Assert.AreEqual(long.MaxValue, bankFullState.Bank.DepositBalance.Cents);
			Assert.AreEqual(long.MaxValue, bankFullState.Bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(CommandStatus.WalletLimitExceeded, withdraw.Status);
			Assert.AreEqual(long.MaxValue, walletFullState.Character.Wallet.Balance.Cents);
			Assert.AreEqual(1, walletFullState.Bank.DepositBalance.Cents);
			Assert.AreEqual(1, walletFullState.Bank.MinimumBalanceThisMonth.Cents);
			Assert.IsEmpty(bankFullState.FinancialJournal.Capture().Entries);
			Assert.IsEmpty(walletFullState.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_RepeatedOperationId_DoesNotTransferTwice()
		{
			GameState state = NewGame();
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "300", Guid.NewGuid());

			CommandResult first = handler.Handle(command);
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(700, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(300, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}
	}
}