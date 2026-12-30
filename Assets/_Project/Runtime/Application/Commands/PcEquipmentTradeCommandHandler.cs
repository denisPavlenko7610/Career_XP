using System;

namespace CareerXP
{
	public sealed class PcEquipmentTradeCommandHandler : ISessionCommandHandler<PcEquipmentTradeCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<PcEquipmentDefinition> _equipment;
		private readonly OperationLedger _ledger;

		public PcEquipmentTradeCommandHandler(
			GameState state,
			ContentCatalog<PcEquipmentDefinition> equipment,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<PcEquipmentTradeCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(PcEquipmentTradeCommand command)
		{
			if (IsBusy)
			{
				return CommandResult.Refused(CommandStatus.Busy, RequirementFailure.None, command.EquipmentId, _state.Clock.TotalMinutes);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.EquipmentId);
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

		private CommandResult Process(PcEquipmentTradeCommand command)
		{
			if (_state.Equipment == null)
			{
				return Refuse(CommandStatus.UnknownEquipment, command.EquipmentId);
			}

			if (!_equipment.TryGet(command.EquipmentId, out PcEquipmentDefinition item))
			{
				return Refuse(CommandStatus.UnknownEquipment, command.EquipmentId);
			}

			long moneyDeltaMinor;
			PcEquipmentTradeResult tradeResult;

			if (command.Kind == PcEquipmentTradeKind.Purchase)
			{
				tradeResult = _state.Equipment.Purchase(item, _state.Character.Wallet, out moneyDeltaMinor);
			}
			else if (command.Kind == PcEquipmentTradeKind.Sell)
			{
				tradeResult = _state.Equipment.Sell(item.Id, _state.Character.Wallet, out moneyDeltaMinor);
			}
			else
			{
				return Refuse(CommandStatus.UnknownEquipment, command.EquipmentId);
			}

			if (tradeResult != PcEquipmentTradeResult.Purchased && tradeResult != PcEquipmentTradeResult.Sold)
			{
				return Refuse(ToCommandStatus(tradeResult), item.Id);
			}

			if (moneyDeltaMinor != 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					moneyDeltaMinor > 0 ? FinancialTransactionType.Income : FinancialTransactionType.Expense,
					item.NameKey,
					_state.Clock.TotalMinutes,
					Math.Abs(moneyDeltaMinor),
					moneyDeltaMinor,
					0));
			}

			string action = command.Kind == PcEquipmentTradeKind.Purchase ? "equipment.purchase." : "equipment.sell.";
			_state.Log.Record(_state.Clock.TotalMinutes, action + item.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "equipment", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}

		private static CommandStatus ToCommandStatus(PcEquipmentTradeResult result)
		{
			switch (result)
			{
				case PcEquipmentTradeResult.AlreadyOwned:
					return CommandStatus.EquipmentAlreadyOwned;
				case PcEquipmentTradeResult.NotOwned:
					return CommandStatus.EquipmentNotOwned;
				case PcEquipmentTradeResult.InsufficientFunds:
					return CommandStatus.InsufficientFunds;
				case PcEquipmentTradeResult.WalletLimitExceeded:
					return CommandStatus.WalletLimitExceeded;
				default:
					throw new ArgumentOutOfRangeException(nameof(result), result, "Unsupported equipment trade result");
			}
		}
	}
}