using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionGoodsPurchaseCommandHandlerProvider : IGameSessionCommandHandlerProvider<GoodsPurchaseCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private readonly SessionWorldMarketProvider _marketProvider;
		private GameState _state;
		private WorldMarket _market;
		private GoodsPurchaseCommandHandler _handler;

		public SessionGoodsPurchaseCommandHandlerProvider(
			GameSession session,
			ClassicCatalogProvider catalogProvider,
			SessionWorldMarketProvider marketProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
			_marketProvider = marketProvider;
		}

		public bool TryGetHandler(out GoodsPurchaseCommandHandler handler)
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded)
			{
				handler = null;

				return false;
			}

			GameState state = _session.State;
			WorldMarket market = _marketProvider.GetMarket();

			if (!ReferenceEquals(_state, state) || !ReferenceEquals(_market, market))
			{
				_state = state;
				_market = market;
				_handler = new GoodsPurchaseCommandHandler(state, _catalogProvider.Catalog.Goods, market);
			}

			handler = _handler;

			return true;
		}
	}
}
