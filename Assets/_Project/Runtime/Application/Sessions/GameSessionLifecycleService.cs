using System;
using System.Threading;
using System.Threading.Tasks;

namespace CareerXP
{
	public sealed class GameSessionLifecycleService : IDisposable
	{
		private readonly GameSession _session;
		private readonly IGameSessionFactory _factory;
		private readonly IGameSessionSavePort _savePort;
		private bool _busy;
		private bool _disposed;

		public GameSessionLifecycleService(GameSession session, IGameSessionFactory factory, IGameSessionSavePort savePort)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_factory = factory ?? throw new ArgumentNullException(nameof(factory));
			_savePort = savePort ?? throw new ArgumentNullException(nameof(savePort));
		}

		public GameSession CurrentSession { get; private set; }

		public async Task<SessionTransitionResult> StartNewAsync(long seed, CancellationToken cancellationToken = default)
		{
			ThrowIfDisposed();

			if (_busy)
			{
				return SessionTransitionResult.Failure(SessionTransitionStatus.Busy);
			}

			_busy = true;

			try
			{
				GameSessionState next = await _factory.CreateNewAsync(seed, cancellationToken);

				if (next.State == null)
				{
					return SessionTransitionResult.Failure(SessionTransitionStatus.Failed);
				}

				ReplaceSession(next);

				return SessionTransitionResult.Success(_session);
			}
			finally
			{
				_busy = false;
			}
		}

		public async Task<SessionTransitionResult> ContinueAsync(CancellationToken cancellationToken = default)
		{
			ThrowIfDisposed();

			if (_busy)
			{
				return SessionTransitionResult.Failure(SessionTransitionStatus.Busy);
			}

			_busy = true;

			try
			{
				SaveResult<GameSessionSaveData> loaded = await _savePort.LoadAsync(cancellationToken);

				if (!loaded.Succeeded)
				{
					return SessionTransitionResult.Failure(MapStatus(loaded.Status));
				}

				if (loaded.Data == null)
				{
					return SessionTransitionResult.Failure(SessionTransitionStatus.InvalidData);
				}

				GameSessionState next = await _factory.RestoreAsync(loaded.Data, cancellationToken);

				if (next.State == null)
				{
					return SessionTransitionResult.Failure(SessionTransitionStatus.Failed);
				}

				ReplaceSession(next);

				return SessionTransitionResult.Success(_session);
			}
			finally
			{
				_busy = false;
			}
		}

		public async Task<SessionTransitionResult> ResetAsync(bool confirmed, CancellationToken cancellationToken = default)
		{
			ThrowIfDisposed();

			if (!confirmed)
			{
				return SessionTransitionResult.Failure(SessionTransitionStatus.Cancelled);
			}

			if (_busy)
			{
				return SessionTransitionResult.Failure(SessionTransitionStatus.Busy);
			}

			_busy = true;

			try
			{
				SaveResult<GameSessionSaveData> deleted = await _savePort.DeleteAsync(cancellationToken);

				if (!deleted.Succeeded)
				{
					return SessionTransitionResult.Failure(MapStatus(deleted.Status));
				}

				_session.ClearState();
				CurrentSession = null;

				return SessionTransitionResult.SuccessWithoutSession();
			}
			finally
			{
				_busy = false;
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			CurrentSession = null;
			_session.Dispose();
		}

		private void ReplaceSession(GameSessionState next)
		{
			if (_disposed)
			{
				ThrowIfDisposed();
			}

			_session.ReplaceState(next);
			CurrentSession = _session;
		}

		private void ThrowIfDisposed()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(GameSessionLifecycleService));
			}
		}

		private static SessionTransitionStatus MapStatus(SaveStatus status)
		{
			switch (status)
			{
				case SaveStatus.NotFound:
					return SessionTransitionStatus.NotFound;
				case SaveStatus.InvalidData:
					return SessionTransitionStatus.InvalidData;
				case SaveStatus.QuotaExceeded:
					return SessionTransitionStatus.QuotaExceeded;
				case SaveStatus.Unavailable:
					return SessionTransitionStatus.Unavailable;
				default:
					return SessionTransitionStatus.Failed;
			}
		}
	}
}