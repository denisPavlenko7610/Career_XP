using System;

namespace CareerXP
{
	internal static class ActionTransportEffectResolver
	{
		public static ActionDefinition Resolve(
			GameState state,
			ActionDefinition action,
			ContentCatalog<TransportDefinition> transports)
		{
			if (action == null)
			{
				throw new ArgumentNullException(nameof(action));
			}

			int effectiveDurationMinutes = ResolveDuration(state, action.DurationMinutes, action.RequiresTravel, transports);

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

		public static int ResolveDuration(
			GameState state,
			int durationMinutes,
			bool requiresTravel,
			ContentCatalog<TransportDefinition> transports)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}

			if (durationMinutes <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(durationMinutes), durationMinutes, "Duration must be positive");
			}

			if (!requiresTravel || transports == null || !state.Transport.ActiveTransportId.HasValue)
			{
				return durationMinutes;
			}

			if (!transports.TryGet(state.Transport.ActiveTransportId.Value, out TransportDefinition transport))
			{
				return durationMinutes;
			}

			return transport.GetEffectiveTravelDurationMinutes(durationMinutes);
		}
	}
}