using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GameSession : IDisposable
	{
		private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
		private bool _disposed;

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

			for (int i = _subscriptions.Count - 1; i >= 0; i--)
			{
				_subscriptions[i].Dispose();
			}

			_subscriptions.Clear();
		}
	}
}
