using System;

namespace CareerXP
{
	public sealed class HousingChangeCommandHandler : ISessionCommandHandler<ChangeHousingCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly OperationLedger _ledger;

		public HousingChangeCommandHandler(
			GameState state,
			ContentCatalog<HousingDefinition> housing,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_housing = housing ?? throw new ArgumentNullException(nameof(housing));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<ChangeHousingCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(ChangeHousingCommand command)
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
				_ledger.Record(command.OperationId, result);

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process(ChangeHousingCommand command)
		{
			if (!_housing.TryGet(command.HousingId, out HousingDefinition housing))
			{
				return Refuse(CommandStatus.UnknownHousing, command.HousingId);
			}

			if (housing.OwnershipType == HousingOwnershipType.Purchase && !_state.Housing.Owns(housing.Id))
			{
				return Refuse(CommandStatus.HousingNotAvailable, housing.Id);
			}

			if (_state.Housing.ActiveHousingId == housing.Id)
			{
				return Refuse(CommandStatus.HousingAlreadyActive, housing.Id);
			}

			long rentMinor = 0;
			long nextRentPaymentMinute = 0;

			if (housing.OwnershipType == HousingOwnershipType.Rental)
			{
				long currentMinute = _state.Clock.TotalMinutes;
				long minutesPerMonth = _state.Clock.Calendar.MinutesPerMonth;

				if (currentMinute > long.MaxValue - minutesPerMonth)
				{
					return Refuse(CommandStatus.ClockLimitExceeded, housing.Id);
				}

				Money rent = Money.FromCents(housing.RentMinorMonthly);

				if (!_state.Character.Wallet.TrySpend(rent))
				{
					return Refuse(CommandStatus.InsufficientFunds, housing.Id);
				}

				rentMinor = housing.RentMinorMonthly;
				nextRentPaymentMinute = currentMinute + minutesPerMonth;
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					FinancialTransactionType.Expense,
					"finance.journal.source.housing_rent",
					currentMinute,
					rentMinor,
					-rentMinor,
					0));
			}

			_state.Housing.SetAddress(housing.Id, rentMinor, nextRentPaymentMinute);
			_state.Log.Record(_state.Clock.TotalMinutes, "housing.change." + housing.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, -rentMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "housing", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}
	}
}