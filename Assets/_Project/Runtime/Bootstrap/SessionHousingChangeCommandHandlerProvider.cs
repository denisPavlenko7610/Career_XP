using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionHousingChangeCommandHandlerProvider : IGameSessionCommandHandlerProvider<HousingChangeCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private HousingChangeCommandHandler _handler;

		public SessionHousingChangeCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out HousingChangeCommandHandler handler)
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
				_handler = new HousingChangeCommandHandler(state, _catalogProvider.Catalog.Housing);
			}

			handler = _handler;

			return true;
		}
	}
}