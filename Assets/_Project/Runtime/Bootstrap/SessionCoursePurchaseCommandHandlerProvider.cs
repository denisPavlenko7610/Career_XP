using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionCoursePurchaseCommandHandlerProvider : IGameSessionCommandHandlerProvider<CoursePurchaseCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private CoursePurchaseCommandHandler _handler;

		public SessionCoursePurchaseCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out CoursePurchaseCommandHandler handler)
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded || _session.State.Courses == null)
			{
				handler = null;

				return false;
			}

			GameState state = _session.State;

			if (!ReferenceEquals(_state, state))
			{
				_state = state;
				_handler = new CoursePurchaseCommandHandler(state, _catalogProvider.Catalog.Courses);
			}

			handler = _handler;

			return true;
		}
	}
}