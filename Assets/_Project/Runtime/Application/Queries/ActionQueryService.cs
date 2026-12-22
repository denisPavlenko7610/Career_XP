using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class ActionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<ActionDefinition> _actions;
		private readonly ContentCatalog<RestDefinition> _rest;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly ContentCatalog<TransportDefinition> _transports;
		private readonly ContentCatalog<BusinessDefinition> _businesses;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;

		public ActionQueryService(
			GameState state,
			ContentCatalog<ActionDefinition> actions,
			ContentCatalog<RestDefinition> rest = null,
			ContentCatalog<HousingDefinition> housing = null,
			ContentCatalog<TransportDefinition> transports = null,
			ContentCatalog<BusinessDefinition> businesses = null,
			ContentCatalog<CareerRankDefinition> ranks = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
			_rest = rest;
			_housing = housing;
			_transports = transports;
			_businesses = businesses;
			_ranks = ranks;
		}

		public GameSnapshot GetSnapshot()
		{
			return new GameSnapshot(_state.Capture());
		}

		public IReadOnlyList<ActionQueryResult> GetActions()
		{
			List<ActionQueryResult> results = new List<ActionQueryResult>(_actions.Count);

			foreach (ActionDefinition definition in _actions.All)
			{
				ActionDefinition action = GetEffectiveAction(definition.Id);
				RequirementResult requirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);
				results.Add(new ActionQueryResult(action, requirement));
			}

			return results.AsReadOnly();
		}

		public ActionForecast Preview(ContentId actionId)
		{
			GameStateSnapshot before = _state.Capture();
			GameSnapshot beforeView = new GameSnapshot(before);

			ActionDefinition action = GetEffectiveAction(actionId);

			if (action == null)
			{
				return new ActionForecast(CommandStatus.UnknownAction, RequirementFailure.None, beforeView, beforeView);
			}

			RequirementResult requirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);

			if (!requirement.IsMet)
			{
				return new ActionForecast(CommandStatus.RequirementNotMet, requirement.Reason, beforeView, beforeView);
			}

			GameStateSnapshot after = ActionOutcomeCalculator.Calculate(
				before,
				action,
				_state.Needs,
				_state.Clock.Calendar,
				housingCatalog: _housing,
				transportCatalog: _transports,
				businessCatalog: _businesses);

			return new ActionForecast(CommandStatus.Succeeded, RequirementFailure.None, beforeView, new GameSnapshot(after));
		}

		internal ActionDefinition GetEffectiveAction(ContentId actionId)
		{
			if (!_actions.TryGet(actionId, out ActionDefinition action))
			{
				return null;
			}

			action = ActionHousingEffectResolver.Resolve(_state, action, _rest, _housing);
			action = ActionTransportEffectResolver.Resolve(_state, action, _transports);

			return ResolveRankWorkReward(action);
		}

		private ActionDefinition ResolveRankWorkReward(ActionDefinition action)
		{
			if (_ranks == null || action.HandlerId != "rank_work")
			{
				return action;
			}

			if (!_ranks.TryGet(_state.Career.CurrentRankId, out CareerRankDefinition rank))
			{
				throw new InvalidOperationException("The active career rank is missing from the catalog");
			}

			Money income = RewardCalculator.RankWorkIncome(rank, action.DurationMinutes, _state.PcRating);
			ActionEffect effects = new ActionEffect(
				action.Id,
				action.Effects.RewardXp,
				action.Effects.EnergyDelta,
				action.Effects.SatietyDelta,
				income.Cents,
				action.Effects.TargetPcRating,
				action.Effects.KarmaDelta);

			return new ActionDefinition(
				action.Id,
				action.NameKey,
				action.DurationMinutes,
				action.CostMinor,
				action.Requirements,
				effects,
				action.CooldownMinutes,
				action.HandlerId,
				action.RequiresTravel);
		}
	}
}