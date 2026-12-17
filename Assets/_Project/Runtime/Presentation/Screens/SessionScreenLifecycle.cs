using System;

namespace CareerXP.Presentation
{
	public sealed class SessionScreenLifecycle : IDisposable
	{
		public readonly struct RequestToken
		{
			internal RequestToken(long generation, Guid sessionId, long revision)
			{
				Generation = generation;
				SessionId = sessionId;
				Revision = revision;
			}

			internal long Generation { get; }

			internal Guid SessionId { get; }

			internal long Revision { get; }
		}

		private readonly GameSession _session;
		private long _generation;
		private bool _attached;
		private bool _disposed;

		public SessionScreenLifecycle(GameSession session)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
		}

		public event Action StateChanged;

		public bool IsAttached
		{
			get { return _attached; }
		}

		public void Attach()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(SessionScreenLifecycle));
			}

			if (_attached)
			{
				return;
			}

			_attached = true;
			_generation = checked(_generation + 1);
			_session.StateChanged += OnSessionStateChanged;
		}

		public void Detach()
		{
			if (!_attached)
			{
				return;
			}

			_attached = false;
			_generation = checked(_generation + 1);
			_session.StateChanged -= OnSessionStateChanged;
		}

		public RequestToken CaptureRequest()
		{
			return new RequestToken(_generation, _session.SessionId, _session.Revision);
		}

		public bool IsCurrent(RequestToken request)
		{
			return _attached
				&& request.Generation == _generation
				&& request.SessionId == _session.SessionId
				&& request.Revision == _session.Revision;
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			Detach();
			_disposed = true;
			StateChanged = null;
		}

		private void OnSessionStateChanged()
		{
			if (!_attached)
			{
				return;
			}

			_generation = checked(_generation + 1);
			StateChanged?.Invoke();
		}
	}
}