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
			GameSession session = CreateSession();

			Assert.Throws<ArgumentNullException>(() => session.Track(null));
		}

		[Test]
		public void Dispose_TrackedSubscriptions_ReleasedInReverseOrder()
		{
			List<string> log = new List<string>();
			GameSession session = CreateSession();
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
			GameSession session = CreateSession();
			session.Track(new Probe("only", log));

			session.Dispose();
			session.Dispose();

			Assert.AreEqual(1, log.Count, "A second Dispose must not release subscriptions again");
		}

		[Test]
		public void Track_AfterDispose_ReleasesSubscriptionAndThrows()
		{
			List<string> log = new List<string>();
			GameSession session = CreateSession();
			session.Dispose();

			Assert.Throws<ObjectDisposedException>(() => session.Track(new Probe("late", log)));
			CollectionAssert.AreEqual(new[] { "late" }, log, "A late subscription must be released immediately");
			Assert.AreEqual(0, session.SubscriptionCount);
		}

		[Test]
		public void CaptureSaveData_CopiesSessionMetadataAndGameplayState()
		{
			GameSession session = CreateSession();
			session.State.Clock.Advance(15);
			session.State.Character.AddXp(3);

			GameSessionSaveData data = session.CaptureSaveData();

			Assert.AreEqual(41, data.GameSeed);
			Assert.AreEqual(2, data.ContentVersion);
			Assert.AreEqual(495, data.TotalMinutes);
			Assert.AreEqual(3, data.Character.Xp);
			Assert.AreEqual(session.State.Random.State, data.RandomState);
		}

		private static GameSession CreateSession()
		{
			StartingConfig starting = new StartingConfig(15000, 0, 0, 80, 85, 480);
			NeedsConfig needs = new NeedsConfig(3);
			GameCalendar calendar = new GameCalendar(30);
			GameState state = GameState.StartNew(starting, needs, calendar, 41);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 41, 2));

			return session;
		}
	}
}
