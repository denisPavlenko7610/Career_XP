using System;

namespace CareerXP
{
	public sealed class GameSessionSnapshotQueryService
	{
		private readonly GameSession _session;

		public GameSessionSnapshotQueryService(GameSession session)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
		}

		public bool TryGetSnapshot(out GameSnapshot snapshot)
		{
			if (!_session.HasState)
			{
				snapshot = default;

				return false;
			}

			snapshot = new GameSnapshot(_session.State.Capture(), _session.SessionId, _session.Revision);

			return true;
		}
	}
}