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
			ActionQueryService actionQuery = new ActionQueryService(_state, _catalog.Actions);
			List<FoodRestOptionProjection> food = new List<FoodRestOptionProjection>(_catalog.Food.Count);
			List<FoodRestOptionProjection> rest = new List<FoodRestOptionProjection>(_catalog.Rest.Count);

			foreach (FoodDefinition definition in _catalog.Food.All)
			{
				food.Add(CreateOption(
					definition.Id,
					definition.NameKey,
					definition.PriceMinor,
					definition.DurationMinutes,
					actionQuery));
			}

			foreach (RestDefinition definition in _catalog.Rest.All)
			{
				rest.Add(CreateOption(
					definition.Id,
					definition.NameKey,
					definition.PriceMinor,
					definition.DurationMinutes,
					actionQuery));
			}

			return new FoodRestProjection(food, rest);
		}

		private FoodRestOptionProjection CreateOption(
			ContentId id,
			string nameKey,
			long costMinor,
			int durationMinutes,
			ActionQueryService actionQuery)
		{
			if (!_catalog.Actions.TryGet(id, out ActionDefinition action))
			{
				throw new InvalidOperationException("Food or rest item has no matching action: " + id.Value);
			}

			if (action.CostMinor != costMinor || action.DurationMinutes != durationMinutes)
			{
				throw new InvalidOperationException("Food or rest catalog does not match its action: " + id.Value);
			}

			ActionForecast forecast = actionQuery.Preview(id);

			return new FoodRestOptionProjection(
				id,
				nameKey,
				costMinor,
				durationMinutes,
				forecast.Before,
				forecast.After,
				forecast.Succeeded,
				forecast.Failure);
		}
	}
}