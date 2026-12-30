using System;

namespace CareerXP
{
	public sealed class BusinessUpgradeCommandHandler : ISessionCommandHandler<UpgradeBusinessCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<BusinessDefinition> _businesses;
		private readonly OperationLedger _ledger;

		public BusinessUpgradeCommandHandler(
			GameState state,
			ContentCatalog<BusinessDefinition> businesses,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<UpgradeBusinessCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(UpgradeBusinessCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy, command.BusinessId);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.BusinessId);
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

		private CommandResult Process(UpgradeBusinessCommand command)
		{
			if (!_businesses.TryGet(command.BusinessId, out BusinessDefinition business))
			{
				return Refuse(CommandStatus.UnknownBusiness, command.BusinessId);
			}

			if (!_state.Businesses.TryGet(business.Id, out BusinessOwnershipSnapshot ownership)
				|| ownership.OwnerId != BusinessSnapshot.PlayerOwnerId)
			{
				return Refuse(CommandStatus.BusinessNotOwned, business.Id);
			}

			if (ownership.Level >= business.MaxLevel)
			{
				return Refuse(CommandStatus.BusinessAtMaximumLevel, business.Id);
			}

			int targetLevel = checked(ownership.Level + 1);
			long priceMinor = business.GetUpgradeCostMinor(targetLevel);
			Money price = Money.FromCents(priceMinor);

			if (!_state.Character.Wallet.TrySpend(price))
			{
				return Refuse(CommandStatus.InsufficientFunds, business.Id);
			}

			if (!_state.Businesses.TryUpgrade(business.Id, business.MaxLevel))
			{
				_state.Character.Wallet.TryDeposit(price);

				return Refuse(CommandStatus.BusinessAtMaximumLevel, business.Id);
			}

			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				command.OperationId.ToString("N"),
				FinancialTransactionType.Expense,
				"finance.journal.source.business_upgrade",
				_state.Clock.TotalMinutes,
				priceMinor,
				-priceMinor,
				0));
			_state.Log.Record(_state.Clock.TotalMinutes, "business.upgrade." + business.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, -priceMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "business", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}
	}
}