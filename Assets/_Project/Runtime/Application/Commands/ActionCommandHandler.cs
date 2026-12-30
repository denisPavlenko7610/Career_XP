using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class ActionCommandHandler : ISessionCommandHandler<PerformActionCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<ActionDefinition> _actions;
		private readonly ContentCatalog<PcPresetDefinition> _presets;
		private readonly IActionStep[] _steps;
		private readonly OperationLedger _ledger;
		private readonly ContentCatalog<RestDefinition> _rest;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly ContentCatalog<TransportDefinition> _transports;

		public ActionCommandHandler(
			GameState state,
			ContentCatalog<ActionDefinition> actions,
			IEnumerable<IActionStep> steps = null,
			OperationLedger ledger = null,
			ContentCatalog<PcPresetDefinition> presets = null,
			ContentCatalog<RestDefinition> rest = null,
			ContentCatalog<HousingDefinition> housing = null,
			ContentCatalog<TransportDefinition> transports = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ledger = ledger ?? new OperationLedger(_state);
			_steps = new List<IActionStep>(steps ?? new IActionStep[0]).ToArray();
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
			_presets = presets;
			_rest = rest;
			_housing = housing;
			_transports = transports;
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<PerformActionCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(PerformActionCommand command)
		{
			if (IsBusy)
			{
				return CommandResult.Refused(CommandStatus.Busy, RequirementFailure.None, command.ActionId, _state.Clock.TotalMinutes);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(command.ActionId.IsValid ? command.ActionId.Value : "invalid", CommandStatus.InvalidOperation, RequirementFailure.None, command.ActionId);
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

		private CommandResult Process(PerformActionCommand command)
		{
			string name = command.ActionId.IsValid ? command.ActionId.Value : "invalid";

			if (!_actions.TryGet(command.ActionId, out ActionDefinition action))
			{
				return Refuse(name, CommandStatus.UnknownAction, RequirementFailure.None, command.ActionId);
			}

			action = ActionHousingEffectResolver.Resolve(_state, action, _rest, _housing);
			action = ActionTransportEffectResolver.Resolve(_state, action, _transports);

			if (command.DurationMinutes <= 0 || command.DurationMinutes != action.DurationMinutes)
			{
				return Refuse(name, CommandStatus.InvalidDuration, RequirementFailure.None, command.ActionId);
			}

			RequirementResult requirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);

			if (!requirement.IsMet)
			{
				return Refuse(name, CommandStatus.RequirementNotMet, requirement.Reason, command.ActionId);
			}

			GameStateSnapshot before = _state.Capture();
			PcEquipmentSnapshot equipmentAfter = null;
			long additionalRefundMinor = 0;

			if (_state.Equipment != null && action.Effects.TargetPcRating.HasValue)
			{
				if (!TryGetPreset(action.Effects.TargetPcRating.Value, out PcPresetDefinition preset)
					|| action.CostMinor != preset.ExpectedPriceMinor)
				{
					return Refuse(name, CommandStatus.UnknownEquipment, RequirementFailure.None, command.ActionId);
				}

				PcEquipmentTradeResult tradeResult = _state.Equipment.PurchasePreset(preset, _state.Character.Wallet, out long presetMoneyDeltaMinor);

				if (tradeResult != PcEquipmentTradeResult.Purchased)
				{
					return Refuse(name, ToCommandStatus(tradeResult), RequirementFailure.None, command.ActionId);
				}

				equipmentAfter = _state.Equipment.Capture();
				additionalRefundMinor = presetMoneyDeltaMinor + action.CostMinor;
				_state.Restore(before);
			}

			long scheduledWalletDeltaMinor;
			UnpaidRentEvent? unpaidRent;

			try
			{
				scheduledWalletDeltaMinor = Apply(action, equipmentAfter, additionalRefundMinor, out unpaidRent);
			}
			catch
			{
				_state.Restore(before);
				_state.Log.Record(before.Minute, name, CommandOutcome.Failed);

				throw;
			}

			long moneyDeltaMinor = _state.Character.MoneyMinor - before.Character.Money.Cents;
			long actionMoneyDeltaMinor = moneyDeltaMinor - scheduledWalletDeltaMinor;

			if (actionMoneyDeltaMinor != 0)
			{
				FinancialTransactionType transactionType = actionMoneyDeltaMinor > 0
					? FinancialTransactionType.Income
					: FinancialTransactionType.Expense;
				long amountCents = Math.Abs(actionMoneyDeltaMinor);
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					transactionType,
					action.NameKey,
					_state.Clock.TotalMinutes,
					amountCents,
					actionMoneyDeltaMinor,
					0));
			}

			_state.Log.Record(_state.Clock.TotalMinutes, name, CommandOutcome.Success);

			long xpDelta = _state.Character.Xp - before.Character.Xp;

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor, xpDelta, unpaidRent);
		}

		private long Apply(
			ActionDefinition action,
			PcEquipmentSnapshot equipment,
			long additionalRefundMinor,
			out UnpaidRentEvent? unpaidRent)
		{
			GameStateSnapshot outcome = ActionOutcomeCalculator.Calculate(
				_state.Capture(),
				action,
				_state.Needs,
				_state.Clock.Calendar,
				out long scheduledWalletDeltaMinor,
				out unpaidRent,
				equipment,
				additionalRefundMinor,
				housingCatalog: _housing,
				transportCatalog: _transports);
			_state.Restore(outcome);

			foreach (IActionStep step in _steps)
			{
				step.Apply(_state, action);
			}

			return scheduledWalletDeltaMinor;
		}

		private bool TryGetPreset(int targetRating, out PcPresetDefinition preset)
		{
			preset = null;

			if (_presets == null)
			{
				return false;
			}

			foreach (PcPresetDefinition candidate in _presets.All)
			{
				if (candidate.ExpectedRating != targetRating)
				{
					continue;
				}

				if (preset != null)
				{
					preset = null;

					return false;
				}

				preset = candidate;
			}

			return preset != null;
		}

		private static CommandStatus ToCommandStatus(PcEquipmentTradeResult result)
		{
			switch (result)
			{
				case PcEquipmentTradeResult.AlreadyOwned:
					return CommandStatus.EquipmentAlreadyOwned;
				case PcEquipmentTradeResult.InsufficientFunds:
					return CommandStatus.InsufficientFunds;
				case PcEquipmentTradeResult.WalletLimitExceeded:
					return CommandStatus.WalletLimitExceeded;
				default:
					return CommandStatus.UnknownEquipment;
			}
		}

		private CommandResult Refuse(string name, CommandStatus status, RequirementFailure failure, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;

			_state.Log.Record(minute, name, CommandOutcome.Refused, failure == RequirementFailure.None ? status.ToString() : failure.ToString());

			return CommandResult.Refused(status, failure, reference, minute);
		}
	}
}
