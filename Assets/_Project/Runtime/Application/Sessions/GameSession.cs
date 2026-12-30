using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GameSession : IDisposable
	{
		private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
		private Guid _sessionId;
		private long _revision;
		private bool _disposed;

		public GameSession()
		{
		}

		public GameState State { get; private set; }

		public long GameSeed { get; private set; }

		public int ContentVersion { get; private set; }

		public Guid SessionId
		{
			get { return _sessionId; }
		}

		public long Revision
		{
			get { return _revision; }
		}

		public event Action StateChanged;

		public bool HasState
		{
			get { return State != null; }
		}

		public void ReplaceState(GameSessionState state)
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(GameSession));
			}

			if (state.State == null)
			{
				throw new ArgumentException("The game state is missing", nameof(state));
			}

			DisposeSubscriptions();
			SetState(state);
			_sessionId = Guid.NewGuid();
			_revision = 0;
			StateChanged?.Invoke();
		}

		public void ClearState()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(GameSession));
			}

			DisposeSubscriptions();
			State = null;
			GameSeed = default;
			ContentVersion = 0;
			_sessionId = Guid.Empty;
			_revision = 0;
			StateChanged?.Invoke();
		}

		public GameSessionSaveData CaptureSaveData()
		{
			if (State == null)
			{
				throw new InvalidOperationException("The session has no active game state");
			}

			GameStateSnapshot snapshot = State.Capture();

			return new GameSessionSaveData(
				ContentVersion,
				GameSeed,
				snapshot.Character,
				snapshot.Minute,
				snapshot.RandomState,
				snapshot.PcRating,
				snapshot.Career,
				snapshot.Equipment,
				snapshot.Software,
				snapshot.Courses,
				snapshot.Bank,
				snapshot.FinancialJournal,
				snapshot.Housing,
				snapshot.Transport,
				snapshot.Businesses,
				snapshot.Corporation,
				snapshot.ProcessedOperationIds,
				State.AdRewards.Capture(),
				State.BusinessIncome.Capture(),
				State.Goods.Capture(),
				snapshot.WorldChoiceOperationIds);
		}

		public bool IsDisposed
		{
			get { return _disposed; }
		}

		public int SubscriptionCount
		{
			get { return _subscriptions.Count; }
		}

		public void Track(IDisposable subscription)
		{
			if (subscription == null)
			{
				throw new ArgumentNullException(nameof(subscription));
			}

			if (_disposed)
			{
				subscription.Dispose();

				throw new ObjectDisposedException(nameof(GameSession));
			}

			_subscriptions.Add(subscription);
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			DisposeSubscriptions();
			State = null;
			GameSeed = default;
			ContentVersion = 0;
			_sessionId = Guid.Empty;
			_revision = 0;
		}

		internal void NotifyStateChanged()
		{
			if (!_disposed && State != null)
			{
				_revision = checked(_revision + 1);
				StateChanged?.Invoke();
			}
		}

		private void SetState(GameSessionState state)
		{
			if (state.State == null)
			{
				throw new ArgumentException("The game state is missing", nameof(state));
			}

			State = state.State;
			GameSeed = state.GameSeed;
			ContentVersion = state.ContentVersion;
		}

		private void DisposeSubscriptions()
		{
			for (int i = _subscriptions.Count - 1; i >= 0; i--)
			{
				_subscriptions[i].Dispose();
			}

			_subscriptions.Clear();
		}
	}
}
