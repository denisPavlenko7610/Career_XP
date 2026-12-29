namespace CareerXP
{
	internal static class ActionHousingEffectResolver
	{
		public static ActionDefinition Resolve(
			GameState state,
			ActionDefinition action,
			ContentCatalog<RestDefinition> rest,
			ContentCatalog<HousingDefinition> housing)
		{
			if (rest == null || housing == null || !rest.TryGet(action.Id, out RestDefinition restDefinition))
			{
				return action;
			}

			if (restDefinition.DurationMinutes != action.DurationMinutes || restDefinition.PriceMinor != action.CostMinor)
			{
				throw new System.InvalidOperationException("Rest catalog does not match its action: " + action.Id.Value);
			}

			if (!housing.TryGet(state.Housing.ActiveHousingId, out HousingDefinition activeHousing))
			{
				return action;
			}

			int effectiveDurationMinutes = restDefinition.GetEffectiveDurationMinutes(activeHousing.Comfort, state.Goods.RestBonusBps);

			if (effectiveDurationMinutes == action.DurationMinutes)
			{
				return action;
			}

			return new ActionDefinition(
				action.Id,
				action.NameKey,
				effectiveDurationMinutes,
				action.CostMinor,
				action.Requirements,
				action.Effects,
				action.CooldownMinutes,
				action.HandlerId,
				action.RequiresTravel);
		}
	}
}