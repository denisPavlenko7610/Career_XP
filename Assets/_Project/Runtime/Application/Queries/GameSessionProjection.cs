using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GameSessionProjection
	{
		private readonly IReadOnlyList<ActionQueryResult> _actions;

		internal GameSessionProjection(GameSnapshot snapshot, IReadOnlyList<ActionQueryResult> actions)
		{
			if (snapshot.SessionId == Guid.Empty)
			{
				throw new ArgumentException("A session projection requires an active session id", nameof(snapshot));
			}

			if (actions == null)
			{
				throw new ArgumentNullException(nameof(actions));
			}

			Snapshot = snapshot;
			List<ActionQueryResult> copy = new List<ActionQueryResult>(actions);
			_actions = copy.AsReadOnly();
		}

		public GameSnapshot Snapshot { get; }

		public Guid SessionId
		{
			get { return Snapshot.SessionId; }
		}

		public long Revision
		{
			get { return Snapshot.Revision; }
		}

		public IReadOnlyList<ActionQueryResult> Actions
		{
			get { return _actions; }
		}
	}
}