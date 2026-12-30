using System;

namespace CareerXP
{
	public sealed class HousingPurchaseCommandHandler : ISessionCommandHandler<PurchaseHousingCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly OperationLedger _ledger;

		public HousingPurchaseCommandHandler(
			GameState state,
			ContentCatalog<HousingDefinition> housing,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_housing = housing ?? throw new ArgumentNullException(nameof(housing));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<PurchaseHousingCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(PurchaseHousingCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy, command.HousingId);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.HousingId);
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

				if (result.Status != CommandStatus.HousingPurchaseCancelled)
				{
					_ledger.Record(command.OperationId, result);
				}

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process(PurchaseHousingCommand command)
		{
			if (!_housing.TryGet(command.HousingId, out HousingDefinition housing))
			{
				return Refuse(CommandStatus.UnknownHousing, command.HousingId);
			}

			if (housing.OwnershipType != HousingOwnershipType.Purchase)
			{
				return Refuse(CommandStatus.HousingNotAvailable, housing.Id);
			}

			if (_state.Housing.Owns(housing.Id))
			{
				return Refuse(CommandStatus.HousingAlreadyOwned, housing.Id);
			}

			if (!command.IsConfirmed)
			{
				return CommandResult.Refused(
					CommandStatus.HousingPurchaseCancelled,
					RequirementFailure.None,
					housing.Id,
					_state.Clock.TotalMinutes);
			}

			Money price = Money.FromCents(housing.PurchaseMinor);

			if (!_state.Character.Wallet.TrySpend(price))
			{
				return Refuse(CommandStatus.InsufficientFunds, housing.Id);
			}

			if (!_state.Housing.Purchase(housing.Id))
			{
				_state.Character.Wallet.TryDeposit(price);

				return Refuse(CommandStatus.HousingAlreadyOwned, housing.Id);
			}

			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				command.OperationId.ToString("N"),
				FinancialTransactionType.Expense,
				"finance.journal.source.housing_purchase",
				_state.Clock.TotalMinutes,
				housing.PurchaseMinor,
				-housing.PurchaseMinor,
				0));
			_state.Log.Record(_state.Clock.TotalMinutes, "housing.purchase." + housing.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, -housing.PurchaseMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "housing", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}
	}
}