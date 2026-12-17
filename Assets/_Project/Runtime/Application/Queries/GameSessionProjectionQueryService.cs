using System;

namespace CareerXP
{
	public sealed class GameSessionProjectionQueryService
	{
		private readonly GameSession _session;
		private readonly Func<ContentCatalog<ActionDefinition>> _getActions;

		public GameSessionProjectionQueryService(GameSession session, ContentCatalog<ActionDefinition> actions)
			: this(session, () => actions)
		{
		}

		public GameSessionProjectionQueryService(GameSession session, Func<ContentCatalog<ActionDefinition>> getActions)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_getActions = getActions ?? throw new ArgumentNullException(nameof(getActions));
		}

		public bool TryGetProjection(out GameSessionProjection projection)
		{
			if (!_session.HasState)
			{
				projection = null;

				return false;
			}

			GameState state = _session.State;
			Guid sessionId = _session.SessionId;
			long revision = _session.Revision;
			ContentCatalog<ActionDefinition> actions = _getActions();

			if (actions == null)
			{
				projection = null;

				return false;
			}

			GameSnapshot snapshot = new GameSnapshot(state.Capture(), sessionId, revision);
			ActionQueryService actionQuery = new ActionQueryService(state, actions);
			GameSessionProjection result = new GameSessionProjection(snapshot, actionQuery.GetActions());

			if (!ReferenceEquals(_session.State, state) || _session.SessionId != sessionId || _session.Revision != revision)
			{
				projection = null;

				return false;
			}

			projection = result;

			return true;
		}
	}
}