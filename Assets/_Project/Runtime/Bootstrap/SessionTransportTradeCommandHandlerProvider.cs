using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionTransportTradeCommandHandlerProvider : IGameSessionCommandHandlerProvider<TransportTradeCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private TransportTradeCommandHandler _handler;

		public SessionTransportTradeCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out TransportTradeCommandHandler handler)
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
				_handler = new TransportTradeCommandHandler(state, _catalogProvider.Catalog.Transports);
			}

			handler = _handler;

			return true;
		}
	}
}