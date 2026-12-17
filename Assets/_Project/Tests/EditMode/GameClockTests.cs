using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameClockTests
	{
		private const int Day = GameCalendar.MinutesPerDay;

		private static GameCalendar Calendar
		{
			get { return new GameCalendar(30); }
		}

		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		[Test]
		public void Now_StartMinuteFromConfiguration_IsDayOneEightOClock()
		{
			string root = GameDataRoot;
			StartingConfig config = StartingConfigLoader.Load(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
			GameCalendar calendar = GameCalendarLoader.Load(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));

			GameTime now = new GameClock(calendar, config.StartMinute).Now;

			Assert.AreEqual(30, calendar.DaysPerMonth);
			Assert.AreEqual(1, now.Day);
			Assert.AreEqual(8, now.Hour);
			Assert.AreEqual(0, now.Minute);
			Assert.AreEqual(1, now.Month);
			Assert.AreEqual(1, now.DayOfMonth);
		}

		[Test]
		public void Advance_AcrossMidnight_StartsNextDay()
		{
			GameClock clock = new GameClock(Calendar, 23 * 60 + 59);

			clock.Advance(1);

			Assert.AreEqual(2, clock.Now.Day);
			Assert.AreEqual(0, clock.Now.Hour);
			Assert.AreEqual(0, clock.Now.Minute);
		}

		[Test]
		public void Advance_LastMinuteOfDay_StaysInSameDay()
		{
			GameClock clock = new GameClock(Calendar, 0);

			clock.Advance(Day - 1);

			Assert.AreEqual(1, clock.Now.Day);
			Assert.AreEqual(23, clock.Now.Hour);
			Assert.AreEqual(59, clock.Now.Minute);
		}

		[Test]
		public void Month_BoundaryAfterThirtyDays_RollsOver()
		{
			GameCalendar calendar = Calendar;

			GameTime last = calendar.At(30L * Day - 1);
			GameTime first = calendar.At(30L * Day);

			Assert.AreEqual(1, last.Month);
			Assert.AreEqual(30, last.DayOfMonth);
			Assert.AreEqual(2, first.Month);
			Assert.AreEqual(1, first.DayOfMonth);
			Assert.AreEqual(31, first.Day);
		}

		[Test]
		public void Month_SeveralMonthsAhead_AreCorrect()
		{
			GameTime time = Calendar.At(95L * Day + 13 * 60 + 5);

			Assert.AreEqual(96, time.Day);
			Assert.AreEqual(4, time.Month);
			Assert.AreEqual(6, time.DayOfMonth);
			Assert.AreEqual(13, time.Hour);
			Assert.AreEqual(5, time.Minute);
		}

		[Test]
		public void Calendar_OtherMonthLength_ChangesBoundary()
		{
			GameCalendar calendar = new GameCalendar(28);

			Assert.AreEqual(1, calendar.At(28L * Day - 1).Month);
			Assert.AreEqual(2, calendar.At(28L * Day).Month);
		}

		[TestCase(ClockPeriod.Hour, 480, 60)]
		[TestCase(ClockPeriod.Hour, 479, 1)]
		[TestCase(ClockPeriod.Day, 480, 960)]
		[TestCase(ClockPeriod.Day, 1439, 1)]
		[TestCase(ClockPeriod.Day, 1440, 1440)]
		public void MinutesUntilNext_ShortPeriods_ReturnsDistanceToBoundary(ClockPeriod period, long minute, long expected)
		{
			Assert.AreEqual(expected, new GameClock(Calendar, minute).MinutesUntilNext(period));
		}

		[Test]
		public void MinutesUntilNext_Month_UsesFullCalendarMonth()
		{
			Assert.AreEqual(30L * Day - 480, new GameClock(Calendar, 480).MinutesUntilNext(ClockPeriod.Month));
			Assert.AreEqual(30L * Day, new GameClock(Calendar, 30L * Day).MinutesUntilNext(ClockPeriod.Month));
		}

		[Test]
		public void PeriodsCrossed_AcrossSeveralMonths_CountsEachBoundaryOnce()
		{
			GameCalendar calendar = Calendar;

			Assert.AreEqual(3, calendar.PeriodsCrossed(ClockPeriod.Month, 480, 30L * Day * 3 + 480));
			Assert.AreEqual(0, calendar.PeriodsCrossed(ClockPeriod.Month, 0, 30L * Day - 1));
			Assert.AreEqual(1, calendar.PeriodsCrossed(ClockPeriod.Month, 30L * Day - 1, 30L * Day));
			Assert.AreEqual(2, calendar.PeriodsCrossed(ClockPeriod.Day, 1439, 2 * Day));
			Assert.AreEqual(0, calendar.PeriodsCrossed(ClockPeriod.Hour, 60, 60));
		}

		[Test]
		public void Advance_SplitIntoSlices_EqualsOneAdvance()
		{
			GameClock sliced = new GameClock(Calendar, 480);
			GameClock whole = new GameClock(Calendar, 480);

			sliced.Advance(30);
			sliced.Advance(30);
			whole.Advance(60);

			Assert.AreEqual(whole.TotalMinutes, sliced.TotalMinutes);
		}

		[Test]
		public void Advance_Zero_KeepsTime()
		{
			GameClock clock = new GameClock(Calendar, 480);

			Assert.AreEqual(480, clock.Advance(0));
		}

		[Test]
		public void Advance_Negative_IsRefusedAndTimeUnchanged()
		{
			GameClock clock = new GameClock(Calendar, 480);

			Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1));
			Assert.AreEqual(480, clock.TotalMinutes);
		}

		[Test]
		public void Advance_Overflow_IsRefusedAndTimeUnchanged()
		{
			GameClock clock = new GameClock(Calendar, long.MaxValue - 5);

			Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(6));
			Assert.AreEqual(long.MaxValue - 5, clock.TotalMinutes);
		}

		[Test]
		public void Constructors_InvalidArguments_AreRefused()
		{
			Assert.Throws<ArgumentNullException>(() => new GameClock(null, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClock(Calendar, -1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameCalendar(0));
			Assert.Throws<ArgumentOutOfRangeException>(() => Calendar.At(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => Calendar.PeriodsCrossed(ClockPeriod.Day, 10, 5));
		}

		[Test]
		public void Load_InvalidMonthDays_ReportsFileLineAndField()
		{
			string text = "id,value,unit\nmonthDays,0,day\n";

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => GameCalendarLoader.Load(path => text));

			Assert.AreEqual(2, exception.Line);
			StringAssert.Contains("monthDays", exception.Message);
		}

		[Test]
		public void Load_MissingMonthDays_IsRefused()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => GameCalendarLoader.Load(path => "id,value,unit\nstartXp,0,xp\n"));

			StringAssert.Contains("missing balance row 'monthDays'", exception.Message);
		}
	}
}
