using System;

namespace CareerXP
{
	public sealed class HousingSaleCommandHandler : ISessionCommandHandler<SellHousingCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly OperationLedger _ledger;

		public HousingSaleCommandHandler(GameState state, ContentCatalog<HousingDefinition> housing, OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_housing = housing ?? throw new ArgumentNullException(nameof(housing));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<SellHousingCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(SellHousingCommand command)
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

				if (result.Status != CommandStatus.HousingSaleCancelled)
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

		private CommandResult Process(SellHousingCommand command)
		{
			if (!_housing.TryGet(command.HousingId, out HousingDefinition housing))
			{
				return Refuse(CommandStatus.UnknownHousing, command.HousingId);
			}

			if (housing.OwnershipType != HousingOwnershipType.Purchase || !_state.Housing.Owns(housing.Id))
			{
				return Refuse(CommandStatus.HousingNotOwned, housing.Id);
			}

			if (!command.IsConfirmed)
			{
				return CommandResult.Refused(
					CommandStatus.HousingSaleCancelled,
					RequirementFailure.None,
					housing.Id,
					_state.Clock.TotalMinutes);
			}

			Money saleValue = Money.FromCents(housing.GetResaleValueMinor());

			if (!_state.Character.Wallet.Balance.TryAdd(saleValue, out Money balanceAfterSale))
			{
				return Refuse(CommandStatus.WalletLimitExceeded, housing.Id);
			}

			if (!_state.Housing.Sell(housing.Id))
			{
				return Refuse(CommandStatus.HousingNotOwned, housing.Id);
			}

			_state.Character.Wallet.Restore(balanceAfterSale);

			if (!saleValue.IsZero)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					FinancialTransactionType.Income,
					"finance.journal.source.housing_sale",
					_state.Clock.TotalMinutes,
					saleValue.Cents,
					saleValue.Cents,
					0));
			}

			_state.Log.Record(_state.Clock.TotalMinutes, "housing.sale." + housing.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, saleValue.Cents);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "housing", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}
	}
}