using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionTournamentPlayCommandHandlerProvider : IGameSessionCommandHandlerProvider<TournamentPlayCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private TournamentPlayCommandHandler _handler;

		public SessionTournamentPlayCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out TournamentPlayCommandHandler handler)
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
				_handler = new TournamentPlayCommandHandler(state, _catalogProvider.Catalog.Tournaments, _catalogProvider.Catalog.QuizQuestions);
			}

			handler = _handler;

			return true;
		}
	}
}