using System;

namespace CareerXP
{
	public sealed class BankTransferCommandHandler : ISessionCommandHandler<BankTransferCommand>
	{
		private readonly GameState _state;
		private readonly OperationLedger _ledger;

		public BankTransferCommandHandler(GameState state, OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<BankTransferCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(BankTransferCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation);
			}

			if (_ledger.TryGet(command.OperationId, out CommandResult previous))
			{
				return previous.AsReplay();
			}

			if (_state.FinancialJournal.ContainsOperationId(command.OperationId))
			{
				return CommandResult.Success(_state.Clock.TotalMinutes).AsReplay();
			}

			IsBusy = true;

			try
			{
				CommandResult result = Process(command);
				_ledger.Record(command.OperationId, result);

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process(BankTransferCommand command)
		{
			if (command.Direction != BankTransferDirection.Deposit && command.Direction != BankTransferDirection.Withdraw)
			{
				return Refuse(CommandStatus.InvalidOperation);
			}

			Money amount;

			if (command.IsAll)
			{
				amount = command.Direction == BankTransferDirection.Deposit
					? _state.Character.Wallet.Balance
					: _state.Bank.DepositBalance;

				if (amount.IsZero)
				{
					return Refuse(CommandStatus.InsufficientFunds);
				}
			}
			else if (!Money.TryParsePositiveCents(command.AmountCents, out amount))
			{
				return Refuse(CommandStatus.InvalidAmount);
			}

			if (command.Direction == BankTransferDirection.Deposit)
			{
				if (amount > _state.Character.Wallet.Balance)
				{
					return Refuse(CommandStatus.InsufficientFunds);
				}

				if (amount.Cents > long.MaxValue - _state.Bank.DepositBalance.Cents)
				{
					return Refuse(CommandStatus.BankLimitExceeded);
				}

				bool deposited = command.IsAll
					? _state.Bank.TryDepositAll()
					: _state.Bank.TryDeposit(amount);

				if (!deposited)
				{
					return Refuse(CommandStatus.InsufficientFunds);
				}
			}
			else
			{
				if (amount > _state.Bank.DepositBalance)
				{
					return Refuse(CommandStatus.InsufficientFunds);
				}

				if (amount.Cents > long.MaxValue - _state.Character.Wallet.Balance.Cents)
				{
					return Refuse(CommandStatus.WalletLimitExceeded);
				}

				bool withdrawn = command.IsAll
					? _state.Bank.TryWithdrawAll()
					: _state.Bank.TryWithdraw(amount);

				if (!withdrawn)
				{
					return Refuse(CommandStatus.InsufficientFunds);
				}
			}

			FinancialTransactionType transactionType = command.Direction == BankTransferDirection.Deposit
				? FinancialTransactionType.BankDeposit
				: FinancialTransactionType.BankWithdrawal;
			string sourceKey = command.Direction == BankTransferDirection.Deposit
				? "finance.journal.source.bank_deposit"
				: "finance.journal.source.bank_withdrawal";
			long walletDeltaCents = command.Direction == BankTransferDirection.Deposit ? -amount.Cents : amount.Cents;
			long depositDeltaCents = -walletDeltaCents;
			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				command.OperationId.ToString("N"),
				transactionType,
				sourceKey,
				_state.Clock.TotalMinutes,
				amount.Cents,
				walletDeltaCents,
				depositDeltaCents));

			string transferName = command.Direction == BankTransferDirection.Deposit
				? "bank.transfer.deposit"
				: "bank.transfer.withdraw";
			_state.Log.Record(_state.Clock.TotalMinutes, transferName, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes);
		}

		private CommandResult Refuse(CommandStatus status)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, "bank.transfer", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, default, minute);
		}
	}
}