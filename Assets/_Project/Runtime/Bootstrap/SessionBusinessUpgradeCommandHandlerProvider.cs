using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionBusinessUpgradeCommandHandlerProvider : IGameSessionCommandHandlerProvider<BusinessUpgradeCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private BusinessUpgradeCommandHandler _handler;

		public SessionBusinessUpgradeCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out BusinessUpgradeCommandHandler handler)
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
				_handler = new BusinessUpgradeCommandHandler(state, _catalogProvider.Catalog.Businesses);
			}

			handler = _handler;

			return true;
		}
	}
}