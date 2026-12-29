using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GoodsProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<GoodsDefinition> _goods;
		private readonly WorldMarket _market;

		public GoodsProjectionQueryService(GameState state, ContentCatalog<GoodsDefinition> goods, WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_goods = goods ?? throw new ArgumentNullException(nameof(goods));
			_market = market;
		}

		public GoodsProjection GetProjection()
		{
			int year = _market == null ? int.MaxValue : _market.Timeline.GetYear(_state.Clock.TotalMinutes);
			Dictionary<GoodsCategory, GoodsDefinition> upcoming = GetUpcoming(year);
			List<GoodsItemProjection> items = new List<GoodsItemProjection>(_goods.Count);

			foreach (GoodsDefinition goods in _goods.All)
			{
				bool isOwned = _state.Goods.Owns(goods.Id);
				bool isReleased = goods.FromYear <= year;

				if (!isOwned && !isReleased && !ReferenceEquals(upcoming[goods.Category], goods))
				{
					continue;
				}

				items.Add(new GoodsItemProjection(
					goods,
					isOwned,
					isReleased,
					!isOwned && isReleased && _state.Character.MoneyMinor >= goods.PriceMinor));
			}

			return new GoodsProjection(items, _goods.Count, _state.Goods.OwnedCount, _state.Goods.RestBonusBps);
		}

		private Dictionary<GoodsCategory, GoodsDefinition> GetUpcoming(int year)
		{
			Dictionary<GoodsCategory, GoodsDefinition> upcoming = new Dictionary<GoodsCategory, GoodsDefinition>();

			foreach (GoodsDefinition goods in _goods.All)
			{
				if (goods.FromYear > year
					&& (!upcoming.TryGetValue(goods.Category, out GoodsDefinition current) || goods.FromYear < current.FromYear))
				{
					upcoming[goods.Category] = goods;
				}
			}

			return upcoming;
		}
	}
}
