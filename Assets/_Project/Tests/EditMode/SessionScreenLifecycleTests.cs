using NUnit.Framework;
using CareerXP.Presentation;

namespace CareerXP.Tests
{
	public sealed class SessionScreenLifecycleTests
	{
		private static GameState CreateState(long seed)
		{
			return GameState.StartNew(
				new StartingConfig(15000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				seed);
		}

		[Test]
		public void AttachDetach_AfterFiftyCycles_LeavesOneStateSubscription()
		{
			using (GameSession session = new GameSession())
			using (SessionScreenLifecycle lifecycle = new SessionScreenLifecycle(session))
			{
				int stateChanges = 0;
				lifecycle.StateChanged += () => stateChanges++;

				for (int cycle = 0; cycle < 50; cycle++)
				{
					lifecycle.Attach();
					lifecycle.Attach();
					lifecycle.Detach();
					lifecycle.Detach();
				}

				lifecycle.Attach();
				session.ReplaceState(new GameSessionState(CreateState(17), 17, 1));

				Assert.AreEqual(1, stateChanges);
				Assert.IsTrue(lifecycle.IsAttached);

				lifecycle.Detach();
				session.ReplaceState(new GameSessionState(CreateState(18), 18, 1));

				Assert.AreEqual(1, stateChanges);
				Assert.IsFalse(lifecycle.IsAttached);
			}
		}

		[Test]
		public void RequestToken_AfterSessionReplacementOrDetach_IsStale()
		{
			using (GameSession session = new GameSession())
			using (SessionScreenLifecycle lifecycle = new SessionScreenLifecycle(session))
			{
				session.ReplaceState(new GameSessionState(CreateState(17), 17, 1));
				lifecycle.Attach();
				SessionScreenLifecycle.RequestToken firstLife = lifecycle.CaptureRequest();

				Assert.IsTrue(lifecycle.IsCurrent(firstLife));

				session.ReplaceState(new GameSessionState(CreateState(18), 18, 1));

				Assert.IsFalse(lifecycle.IsCurrent(firstLife));

				SessionScreenLifecycle.RequestToken secondLife = lifecycle.CaptureRequest();

				Assert.IsTrue(lifecycle.IsCurrent(secondLife));

				lifecycle.Detach();

				Assert.IsFalse(lifecycle.IsCurrent(secondLife));

				lifecycle.Attach();

				Assert.IsFalse(lifecycle.IsCurrent(secondLife));
			}
		}
	}
}