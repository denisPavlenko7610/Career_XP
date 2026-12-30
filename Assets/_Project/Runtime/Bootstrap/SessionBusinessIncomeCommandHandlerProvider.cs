using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionBusinessIncomeCommandHandlerProvider : IGameSessionCommandHandlerProvider<BusinessIncomeCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private BusinessIncomeCommandHandler _handler;

		public SessionBusinessIncomeCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out BusinessIncomeCommandHandler handler)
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
				_handler = new BusinessIncomeCommandHandler(state, _catalogProvider.Catalog.Businesses);
			}

			handler = _handler;

			return true;
		}
	}
}