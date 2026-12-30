using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionPromotionCommandHandlerProvider : IGameSessionCommandHandlerProvider<PromotionCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private PromotionCommandHandler _handler;

		public SessionPromotionCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out PromotionCommandHandler handler)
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
				_handler = new PromotionCommandHandler(state, _catalogProvider.Catalog.Ranks);
			}

			handler = _handler;

			return true;
		}
	}
}