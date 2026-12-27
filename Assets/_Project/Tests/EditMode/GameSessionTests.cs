using System;
using System.Collections.Generic;
using System.Reflection;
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
		public void ReplaceState_AfterDispose_ThrowsObjectDisposedException()
		{
			GameSession session = CreateSession();
			session.Dispose();

			Assert.Throws<ObjectDisposedException>(() => session.ReplaceState(default(GameSessionState)));
		}

		[Test]
		public void ReplaceState_MissingState_ThrowsArgumentException()
		{
			GameSession session = new GameSession();

			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => session.ReplaceState(default(GameSessionState)));

			Assert.AreEqual("state", exception.ParamName);
			StringAssert.Contains("The game state is missing", exception.Message);
		}

		[Test]
		public void ReplaceState_ValidState_ReplacesMetadataAndNotifies()
		{
			GameSession session = CreateSession();
			InvokeNotifyStateChanged(session);
			Guid previousSessionId = session.SessionId;
			int stateChangedCalls = 0;
			session.StateChanged += () => stateChangedCalls++;
			GameState state = GameState.StartNew(
				new StartingConfig(25000, 10, 5, 90, 75, 540),
				new NeedsConfig(4),
				new GameCalendar(31),
				73);

			session.ReplaceState(new GameSessionState(state, 73, 3));

			Assert.AreSame(state, session.State);
			Assert.AreEqual(73, session.GameSeed);
			Assert.AreEqual(3, session.ContentVersion);
			Assert.AreNotEqual(Guid.Empty, session.SessionId);
			Assert.AreNotEqual(previousSessionId, session.SessionId);
			Assert.AreEqual(0, session.Revision);
			Assert.AreEqual(1, stateChangedCalls);
		}

		[Test]
		public void ClearState_AfterDispose_ThrowsObjectDisposedException()
		{
			GameSession session = CreateSession();
			session.Dispose();

			Assert.Throws<ObjectDisposedException>(() => session.ClearState());
		}

		[Test]
		public void ClearState_ActiveSession_ClearsMetadataReleasesSubscriptionsAndNotifies()
		{
			List<string> log = new List<string>();
			GameSession session = CreateSession();
			session.Track(new Probe("subscription", log));
			InvokeNotifyStateChanged(session);
			int stateChangedCalls = 0;
			session.StateChanged += () => stateChangedCalls++;

			session.ClearState();

			Assert.IsFalse(session.HasState);
			Assert.IsNull(session.State);
			Assert.AreEqual(0, session.GameSeed);
			Assert.AreEqual(0, session.ContentVersion);
			Assert.AreEqual(Guid.Empty, session.SessionId);
			Assert.AreEqual(0, session.Revision);
			Assert.AreEqual(0, session.SubscriptionCount);
			CollectionAssert.AreEqual(new[] { "subscription" }, log);
			Assert.AreEqual(1, stateChangedCalls);

			session.ClearState();

			Assert.IsFalse(session.HasState);
			Assert.AreEqual(Guid.Empty, session.SessionId);
			Assert.AreEqual(2, stateChangedCalls);
		}

		[Test]
		public void CaptureSaveData_WithoutActiveState_ThrowsInvalidOperationException()
		{
			GameSession session = new GameSession();
			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => session.CaptureSaveData());

			Assert.AreEqual("The session has no active game state", exception.Message);
		}

		[Test]
		public void NotifyStateChanged_ActiveSession_IncrementsRevisionAndNotifies()
		{
			GameSession session = CreateSession();
			int stateChangedCalls = 0;
			session.StateChanged += () => stateChangedCalls++;

			InvokeNotifyStateChanged(session);

			Assert.AreEqual(1, session.Revision);
			Assert.AreEqual(1, stateChangedCalls);
		}

		[Test]
		public void NotifyStateChanged_RevisionAtMaximum_ThrowsOverflowExceptionWithoutNotifying()
		{
			GameSession session = CreateSession();
			FieldInfo revisionField = typeof(GameSession).GetField("_revision", BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.IsNotNull(revisionField);
			revisionField.SetValue(session, long.MaxValue);
			int stateChangedCalls = 0;
			session.StateChanged += () => stateChangedCalls++;

			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => InvokeNotifyStateChanged(session));

			Assert.IsInstanceOf<OverflowException>(invocationException.InnerException);
			Assert.AreEqual(long.MaxValue, session.Revision);
			Assert.AreEqual(0, stateChangedCalls);
		}

		[Test]
		public void NotifyStateChanged_WithoutActiveState_DoesNotIncrementRevisionOrNotify()
		{
			GameSession session = new GameSession();
			int stateChangedCalls = 0;
			session.StateChanged += () => stateChangedCalls++;

			InvokeNotifyStateChanged(session);

			Assert.AreEqual(0, session.Revision);
			Assert.AreEqual(0, stateChangedCalls);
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

		private static void InvokeNotifyStateChanged(GameSession session)
		{
			MethodInfo method = typeof(GameSession).GetMethod(
				"NotifyStateChanged",
				BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.IsNotNull(method);

			method.Invoke(session, null);
		}
	}
}
