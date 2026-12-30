using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionGigWorkCommandHandlerProvider : IGameSessionCommandHandlerProvider<GigWorkCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private readonly SessionWorldMarketProvider _marketProvider;
		private GameState _state;
		private GigWorkCommandHandler _handler;

		public SessionGigWorkCommandHandlerProvider(
			GameSession session,
			ClassicCatalogProvider catalogProvider,
			SessionWorldMarketProvider marketProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
			_marketProvider = marketProvider;
		}

		public bool TryGetHandler(out GigWorkCommandHandler handler)
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded)
			{
				handler = null;

				return false;
			}

			GameState state = _session.State;

			if (!ReferenceEquals(_state, state))
			{
				_state = state;
				_handler = new GigWorkCommandHandler(
					state,
					_catalogProvider.Catalog.Gigs,
					_catalogProvider.Catalog.Ranks,
					transports: _catalogProvider.Catalog.Transports,
					housing: _catalogProvider.Catalog.Housing,
					market: _marketProvider.GetMarket());
			}

			handler = _handler;

			return true;
		}
	}
}