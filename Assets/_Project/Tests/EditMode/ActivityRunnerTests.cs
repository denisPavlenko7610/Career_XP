using System;
using CareerXP.Presentation;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ActivityRunnerTests
	{
		private const string NameKey = "test.activity";

		private int _completed;
		private int _cancelled;

		[SetUp]
		public void SetUp()
		{
			_completed = 0;
			_cancelled = 0;
		}

		[TestCase(15, 2.25d)]
		[TestCase(60, 3d)]
		[TestCase(240, 4.5d)]
		public void GetSeconds_GameMinutes_FollowsTheDesignCurve(int minutes, double expected)
		{
			Assert.AreEqual(expected, ActivityRunner.GetSeconds(minutes), 0.0001d);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void GetSeconds_WithoutGameTime_Throws(int minutes)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => ActivityRunner.GetSeconds(minutes));
		}

		[Test]
		public void Tick_BeforeTheEnd_ReportsProgressWithoutCompleting()
		{
			ActivityRunner runner = StartHour();

			runner.Tick(1.5d, true);

			Assert.IsTrue(runner.IsRunning);
			Assert.AreEqual(0.5d, runner.Progress, 0.0001d);
			Assert.AreEqual(0, _completed);
		}

		[Test]
		public void Tick_AtTheEnd_CompletesOnce()
		{
			ActivityRunner runner = StartHour();

			runner.Tick(3d, true);
			runner.Tick(3d, true);

			Assert.IsFalse(runner.IsRunning);
			Assert.AreEqual(1, _completed);
			Assert.AreEqual(0, _cancelled);
		}

		[Test]
		public void Tick_WhileCompletionIsHeld_StaysFullUntilReleased()
		{
			ActivityRunner runner = StartHour();

			runner.Tick(3d, false);

			Assert.IsTrue(runner.IsRunning);
			Assert.AreEqual(1d, runner.Progress, 0.0001d);
			Assert.AreEqual(0, _completed);

			runner.Tick(0d, true);

			Assert.AreEqual(1, _completed);
		}

		[Test]
		public void TryStart_WhileRunning_IsRefusedAndKeepsTheFirstActivity()
		{
			ActivityRunner runner = StartHour();
			runner.Tick(1.5d, true);

			Assert.IsFalse(runner.TryStart("test.other", 240, () => Assert.Fail("The second activity must not run"), () => { }));
			Assert.AreEqual(NameKey, runner.NameKey);
			Assert.AreEqual(0.5d, runner.Progress, 0.0001d);
		}

		[Test]
		public void Cancel_WhileRunning_ReleasesWithoutCompleting()
		{
			ActivityRunner runner = StartHour();

			runner.Cancel();
			runner.Cancel();
			runner.Tick(3d, true);

			Assert.IsFalse(runner.IsRunning);
			Assert.AreEqual(0, _completed);
			Assert.AreEqual(1, _cancelled);
		}

		[Test]
		public void Completion_CanStartTheNextActivity()
		{
			ActivityRunner runner = new ActivityRunner();
			runner.TryStart(NameKey, 60, () => runner.TryStart("test.next", 60, () => _completed++, () => _cancelled++), () => { });

			runner.Tick(3d, true);

			Assert.IsTrue(runner.IsRunning);
			Assert.AreEqual("test.next", runner.NameKey);
			Assert.AreEqual(0d, runner.Progress, 0.0001d);
		}

		[Test]
		public void Speed_InvalidValue_Throws()
		{
			ActivityRunner runner = new ActivityRunner();

			Assert.Throws<ArgumentOutOfRangeException>(() => runner.Speed = 0d);
			Assert.Throws<ArgumentOutOfRangeException>(() => runner.Speed = double.NaN);
		}

		private ActivityRunner StartHour()
		{
			ActivityRunner runner = new ActivityRunner();
			Assert.IsTrue(runner.TryStart(NameKey, 60, () => _completed++, () => _cancelled++));

			return runner;
		}
	}
}
