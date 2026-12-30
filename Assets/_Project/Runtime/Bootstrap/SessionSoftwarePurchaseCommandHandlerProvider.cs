using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionSoftwarePurchaseCommandHandlerProvider : IGameSessionCommandHandlerProvider<SoftwarePurchaseCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private SoftwarePurchaseCommandHandler _handler;

		public SessionSoftwarePurchaseCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out SoftwarePurchaseCommandHandler handler)
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded || _session.State.Software == null)
			{
				handler = null;

				return false;
			}

			GameState state = _session.State;

			if (!ReferenceEquals(_state, state))
			{
				_state = state;
				_handler = new SoftwarePurchaseCommandHandler(state, _catalogProvider.Catalog.Software);
			}

			handler = _handler;

			return true;
		}
	}
}