using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionCourseStudyCommandHandlerProvider : IGameSessionCourseStudyCommandHandlerProvider
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private CourseStudyCommandHandler _handler;

		public SessionCourseStudyCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out CourseStudyCommandHandler handler)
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
				_handler = new CourseStudyCommandHandler(
					state,
					_catalogProvider.Catalog.Courses,
					housing: _catalogProvider.Catalog.Housing,
					transports: _catalogProvider.Catalog.Transports,
					businesses: _catalogProvider.Catalog.Businesses);
			}

			handler = _handler;

			return true;
		}
	}
}