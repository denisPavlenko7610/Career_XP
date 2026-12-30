using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionBusinessPurchaseCommandHandlerProvider : IGameSessionCommandHandlerProvider<BusinessPurchaseCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private BusinessPurchaseCommandHandler _handler;

		public SessionBusinessPurchaseCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out BusinessPurchaseCommandHandler handler)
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
				_handler = new BusinessPurchaseCommandHandler(
					state,
					_catalogProvider.Catalog.Businesses,
					_catalogProvider.Catalog.Ranks);
			}

			handler = _handler;

			return true;
		}
	}
}