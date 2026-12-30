using System;

namespace CareerXP
{
	public sealed class SoftwarePurchaseCommandHandler : ISessionCommandHandler<SoftwarePurchaseCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<SoftwareDefinition> _software;
		private readonly OperationLedger _ledger;

		public SoftwarePurchaseCommandHandler(
			GameState state,
			ContentCatalog<SoftwareDefinition> software,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_software = software ?? throw new ArgumentNullException(nameof(software));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<SoftwarePurchaseCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(SoftwarePurchaseCommand command)
		{
			if (IsBusy)
			{
				return CommandResult.Refused(CommandStatus.Busy, RequirementFailure.None, command.SoftwareId, _state.Clock.TotalMinutes);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.SoftwareId);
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

		private CommandResult Process(SoftwarePurchaseCommand command)
		{
			if (_state.Software == null || !_software.TryGet(command.SoftwareId, out SoftwareDefinition software))
			{
				return Refuse(CommandStatus.UnknownSoftware, command.SoftwareId);
			}

			SoftwarePurchaseResult purchaseResult = _state.Software.Purchase(software.Id, _state.Character.Wallet, out long moneyDeltaMinor);

			if (purchaseResult != SoftwarePurchaseResult.Purchased)
			{
				return Refuse(ToCommandStatus(purchaseResult), software.Id);
			}

			if (moneyDeltaMinor != 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					FinancialTransactionType.Expense,
					software.NameKey,
					_state.Clock.TotalMinutes,
					-moneyDeltaMinor,
					moneyDeltaMinor,
					0));
			}

			_state.Log.Record(_state.Clock.TotalMinutes, "software.purchase." + software.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "software", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}

		private static CommandStatus ToCommandStatus(SoftwarePurchaseResult result)
		{
			switch (result)
			{
				case SoftwarePurchaseResult.AlreadyOwned:
					return CommandStatus.SoftwareAlreadyOwned;
				case SoftwarePurchaseResult.InsufficientFunds:
					return CommandStatus.InsufficientFunds;
				case SoftwarePurchaseResult.UnknownSoftware:
					return CommandStatus.UnknownSoftware;
				default:
					throw new ArgumentOutOfRangeException(nameof(result), result, "Unsupported software purchase result");
			}
		}
	}
}