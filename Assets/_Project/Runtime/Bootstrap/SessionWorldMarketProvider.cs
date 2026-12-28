using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionWorldMarketProvider
	{
		private readonly GameSession _session;
		private readonly WorldCatalogProvider _catalogProvider;
		private GameState _state;
		private WorldMarket _market;

		public SessionWorldMarketProvider(GameSession session, WorldCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public WorldMarket GetMarket()
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded)
			{
				return null;
			}

			if (!ReferenceEquals(_state, _session.State))
			{
				_state = _session.State;
				_market = new WorldMarket(new WorldTimeline(_catalogProvider.Catalog, _session.GameSeed));
			}

			return _market;
		}
	}
}
