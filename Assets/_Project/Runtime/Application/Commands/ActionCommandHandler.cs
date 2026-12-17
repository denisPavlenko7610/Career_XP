using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class ActionCommandHandler
	{
		private readonly GameState _state;
		private readonly ContentCatalog<ActionDefinition> _actions;
		private readonly IActionStep[] _steps;
		private readonly OperationLedger _ledger;

		public ActionCommandHandler(GameState state, ContentCatalog<ActionDefinition> actions, IEnumerable<IActionStep> steps = null, OperationLedger ledger = null)
		{
			_ledger = ledger ?? new OperationLedger();
			_steps = new List<IActionStep>(steps ?? new IActionStep[0]).ToArray();
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
		}

		public bool IsBusy { get; private set; }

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

			try
			{
				Apply(action);
			}
			catch
			{
				_state.Restore(before);
				_state.Log.Record(before.Minute, name, CommandOutcome.Failed);

				throw;
			}

			_state.Log.Record(_state.Clock.TotalMinutes, name, CommandOutcome.Success);

			long moneyDeltaMinor = _state.Character.MoneyMinor - before.Character.Money.Cents;
			long xpDelta = _state.Character.Xp - before.Character.Xp;

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor, xpDelta);
		}

		private void Apply(ActionDefinition action)
		{
			GameStateSnapshot outcome = ActionOutcomeCalculator.Calculate(_state.Capture(), action, _state.Needs);
			_state.Restore(outcome);

			foreach (IActionStep step in _steps)
			{
				step.Apply(_state, action);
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
