using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameSessionTests
	{
		private sealed class Probe : IDisposable
		{
			private readonly string _name;
			private readonly List<string> _log;

			public Probe(string name, List<string> log)
			{
				_name = name;
				_log = log;
			}

			public void Dispose()
			{
				_log.Add(_name);
			}
		}

		[Test]
		public void Track_NullSubscription_Throws()
		{
			GameSession session = new GameSession();

			Assert.Throws<ArgumentNullException>(() => session.Track(null));
		}

		[Test]
		public void Dispose_TrackedSubscriptions_ReleasedInReverseOrder()
		{
			List<string> log = new List<string>();
			GameSession session = new GameSession();
			session.Track(new Probe("first", log));
			session.Track(new Probe("second", log));

			session.Dispose();

			CollectionAssert.AreEqual(new[] { "second", "first" }, log, "Subscriptions must be released in reverse order");
			Assert.AreEqual(0, session.SubscriptionCount, "Released subscriptions must not stay tracked");
			Assert.IsTrue(session.IsDisposed);
		}

		[Test]
		public void Dispose_CalledTwice_ReleasesSubscriptionsOnce()
		{
			List<string> log = new List<string>();
			GameSession session = new GameSession();
			session.Track(new Probe("only", log));

			session.Dispose();
			session.Dispose();

			Assert.AreEqual(1, log.Count, "A second Dispose must not release subscriptions again");
		}

		[Test]
		public void Track_AfterDispose_ReleasesSubscriptionAndThrows()
		{
			List<string> log = new List<string>();
			GameSession session = new GameSession();
			session.Dispose();

			Assert.Throws<ObjectDisposedException>(() => session.Track(new Probe("late", log)));
			CollectionAssert.AreEqual(new[] { "late" }, log, "A late subscription must be released immediately");
			Assert.AreEqual(0, session.SubscriptionCount);
		}
	}
}
