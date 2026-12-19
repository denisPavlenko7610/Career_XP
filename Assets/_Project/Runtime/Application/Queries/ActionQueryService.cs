using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class ActionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<ActionDefinition> _actions;

		public ActionQueryService(GameState state, ContentCatalog<ActionDefinition> actions)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
		}

		public GameSnapshot GetSnapshot()
		{
			return new GameSnapshot(_state.Capture());
		}

		public IReadOnlyList<ActionQueryResult> GetActions()
		{
			List<ActionQueryResult> results = new List<ActionQueryResult>(_actions.Count);

			foreach (ActionDefinition action in _actions.All)
			{
				RequirementResult requirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);
				results.Add(new ActionQueryResult(action, requirement));
			}

			return results.AsReadOnly();
		}

		public ActionForecast Preview(ContentId actionId)
		{
			GameStateSnapshot before = _state.Capture();
			GameSnapshot beforeView = new GameSnapshot(before);

			if (!_actions.TryGet(actionId, out ActionDefinition action))
			{
				return new ActionForecast(CommandStatus.UnknownAction, RequirementFailure.None, beforeView, beforeView);
			}

			RequirementResult requirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);

			if (!requirement.IsMet)
			{
				return new ActionForecast(CommandStatus.RequirementNotMet, requirement.Reason, beforeView, beforeView);
			}

			GameStateSnapshot after = ActionOutcomeCalculator.Calculate(before, action, _state.Needs, _state.Clock.Calendar);

			return new ActionForecast(CommandStatus.Succeeded, RequirementFailure.None, beforeView, new GameSnapshot(after));
		}
	}
}