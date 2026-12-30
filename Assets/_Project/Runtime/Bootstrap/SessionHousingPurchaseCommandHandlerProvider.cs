using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionHousingPurchaseCommandHandlerProvider : IGameSessionCommandHandlerProvider<HousingPurchaseCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private HousingPurchaseCommandHandler _handler;

		public SessionHousingPurchaseCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out HousingPurchaseCommandHandler handler)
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
				_handler = new HousingPurchaseCommandHandler(state, _catalogProvider.Catalog.Housing);
			}

			handler = _handler;

			return true;
		}
	}
}