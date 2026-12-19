using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PeriodSchedulerTests
	{
		private static GameCalendar Calendar
		{
			get { return new GameCalendar(30); }
		}

		private static BankAccountSnapshot Bank(long depositCents, long minimumBalanceCents, long lastInterestMonth = 0)
		{
			return new BankAccountSnapshot(
				Money.FromCents(depositCents),
				Money.FromCents(minimumBalanceCents),
				lastInterestMonth);
		}

		[Test]
		public void Process_ThreeMonthAdvance_AccruesInterestSequentially()
		{
			GameCalendar calendar = Calendar;
			BankAccountSnapshot before = Bank(10000, 10000);
			long startMinute = 480;
			long endMinute = startMinute + 3 * calendar.MinutesPerMonth;

			BankAccountSnapshot after = PeriodScheduler.Process(calendar, startMinute, endMinute, before);

			Assert.AreEqual(10151, after.DepositBalance.Cents);
			Assert.AreEqual(10151, after.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(3, after.LastInterestMonth);
		}

		[Test]
		public void Process_ThreeMonthAdvance_WithEmptyDepositClosesMonthsWithoutPayout()
		{
			GameCalendar calendar = Calendar;
			BankAccountSnapshot before = Bank(0, 0);
			int accrualCount = 0;

			BankAccountSnapshot after = PeriodScheduler.Process(
				calendar,
				0,
				3 * calendar.MinutesPerMonth,
				before,
				(long month, long minute, Money interest) => accrualCount++);

			Assert.AreEqual(0, accrualCount);
			Assert.AreEqual(0, after.DepositBalance.Cents);
			Assert.AreEqual(0, after.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(3, after.LastInterestMonth);
		}

		[Test]
		public void Process_ThreeMonthAdvance_WithLargeDepositCapsEveryPayout()
		{
			GameCalendar calendar = Calendar;
			BankAccountSnapshot before = Bank(30000000, 30000000);
			int accrualCount = 0;
			long accruedInterestCents = 0;

			BankAccountSnapshot after = PeriodScheduler.Process(
				calendar,
				0,
				3 * calendar.MinutesPerMonth,
				before,
				(long month, long minute, Money interest) =>
				{
					accrualCount++;
					accruedInterestCents += interest.Cents;
				});

			Assert.AreEqual(3, accrualCount);
			Assert.AreEqual(300000, accruedInterestCents);
			Assert.AreEqual(30300000, after.DepositBalance.Cents);
			Assert.AreEqual(30300000, after.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(3, after.LastInterestMonth);
		}

		[Test]
		public void Process_RepeatedInterval_DoesNotAccrueInterestAgain()
		{
			GameCalendar calendar = Calendar;
			BankAccountSnapshot before = Bank(10000, 10000);
			long startMinute = 480;
			long endMinute = startMinute + 3 * calendar.MinutesPerMonth;
			BankAccountSnapshot first = PeriodScheduler.Process(calendar, startMinute, endMinute, before);

			BankAccountSnapshot repeated = PeriodScheduler.Process(calendar, startMinute, endMinute, first);

			Assert.AreEqual(first.DepositBalance.Cents, repeated.DepositBalance.Cents);
			Assert.AreEqual(first.MinimumBalanceThisMonth.Cents, repeated.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(first.LastInterestMonth, repeated.LastInterestMonth);
		}

		[Test]
		public void Process_CrossingDayWithoutMonthBoundary_DoesNotAccrueInterest()
		{
			BankAccountSnapshot before = Bank(10000, 10000);

			BankAccountSnapshot after = PeriodScheduler.Process(Calendar, GameCalendar.MinutesPerDay - 1, GameCalendar.MinutesPerDay, before);

			Assert.AreEqual(before.DepositBalance.Cents, after.DepositBalance.Cents);
			Assert.AreEqual(before.MinimumBalanceThisMonth.Cents, after.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(before.LastInterestMonth, after.LastInterestMonth);
		}

		[Test]
		public void Process_WithoutElapsedTime_DoesNotCloseCurrentMonth()
		{
			BankAccountSnapshot before = Bank(10000, 10000);

			BankAccountSnapshot after = PeriodScheduler.Process(Calendar, 480, 480, before);

			Assert.AreEqual(before.DepositBalance.Cents, after.DepositBalance.Cents);
			Assert.AreEqual(before.LastInterestMonth, after.LastInterestMonth);
		}

		[Test]
		public void Process_BackwardTimeRange_IsRefused()
		{
			BankAccountSnapshot before = Bank(10000, 10000);

			Assert.Throws<System.ArgumentOutOfRangeException>(
				() => PeriodScheduler.Process(Calendar, 1440, 1439, before));
		}

		[Test]
		public void Process_InterestOverflow_ThrowsWithoutChangingInputSnapshot()
		{
			GameCalendar calendar = Calendar;
			BankAccountSnapshot before = Bank(long.MaxValue, long.MaxValue);

			Assert.Throws<System.OverflowException>(
				() => PeriodScheduler.Process(calendar, 0, calendar.MinutesPerMonth, before));

			Assert.AreEqual(long.MaxValue, before.DepositBalance.Cents);
			Assert.AreEqual(long.MaxValue, before.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(0, before.LastInterestMonth);
		}
	}
}