using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionActionCommandHandlerProvider : IGameSessionActionCommandHandlerProvider
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private ActionCommandHandler _handler;

		public SessionActionCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out ActionCommandHandler handler)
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
				_handler = new ActionCommandHandler(
					state,
					_catalogProvider.Catalog.Actions,
					new IActionStep[] { new RankWorkActionStep(_catalogProvider.Catalog.Ranks) },
					presets: _catalogProvider.Catalog.Presets,
					rest: _catalogProvider.Catalog.Rest,
					housing: _catalogProvider.Catalog.Housing,
					transports: _catalogProvider.Catalog.Transports,
					businesses: _catalogProvider.Catalog.Businesses);
			}

			handler = _handler;

			return true;
		}
	}
}