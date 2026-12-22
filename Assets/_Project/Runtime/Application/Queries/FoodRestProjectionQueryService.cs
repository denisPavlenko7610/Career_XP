using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class FoodRestProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ClassicCatalog _catalog;

		public FoodRestProjectionQueryService(GameState state, ClassicCatalog catalog)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
		}

		public FoodRestProjection GetProjection()
		{
			ActionQueryService actionQuery = new ActionQueryService(
				_state,
				_catalog.Actions,
				_catalog.Rest,
				_catalog.Housing,
				_catalog.Transports,
				_catalog.Businesses);
			List<FoodRestOptionProjection> food = new List<FoodRestOptionProjection>(_catalog.Food.Count);
			List<FoodRestOptionProjection> rest = new List<FoodRestOptionProjection>(_catalog.Rest.Count);

			foreach (FoodDefinition definition in _catalog.Food.All)
			{
				ActionDefinition action = actionQuery.GetEffectiveAction(definition.Id);

				if (action == null || action.CostMinor != definition.PriceMinor || action.DurationMinutes != definition.DurationMinutes)
				{
					throw new InvalidOperationException("Food catalog does not match its action: " + definition.Id.Value);
				}

				food.Add(CreateOption(action, actionQuery));
			}

			foreach (RestDefinition definition in _catalog.Rest.All)
			{
				ActionDefinition action = actionQuery.GetEffectiveAction(definition.Id);

				if (action == null || action.CostMinor != definition.PriceMinor)
				{
					throw new InvalidOperationException("Rest catalog does not match its action: " + definition.Id.Value);
				}

				rest.Add(CreateOption(action, actionQuery));
			}

			return new FoodRestProjection(food, rest);
		}

		private FoodRestOptionProjection CreateOption(ActionDefinition action, ActionQueryService actionQuery)
		{
			ActionForecast forecast = actionQuery.Preview(action.Id);

			return new FoodRestOptionProjection(
				action.Id,
				action.NameKey,
				action.CostMinor,
				action.DurationMinutes,
				forecast.Before,
				forecast.After,
				forecast.Succeeded,
				forecast.Failure);
		}
	}
}