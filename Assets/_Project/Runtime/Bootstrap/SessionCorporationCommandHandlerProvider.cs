using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionCorporationCommandHandlerProvider : IGameSessionCommandHandlerProvider<OpenCorporationCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private OpenCorporationCommandHandler _handler;

		public SessionCorporationCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out OpenCorporationCommandHandler handler)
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
				_handler = new OpenCorporationCommandHandler(state, _catalogProvider.Catalog.CorporationRequirements);
			}

			handler = _handler;

			return true;
		}
	}
}