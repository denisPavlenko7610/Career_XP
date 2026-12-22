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

		[Test]
		public void Process_RentDueAtEndMinute_IsChargedAndRescheduled()
		{
			GameCalendar calendar = Calendar;
			ContentId rentalId = ContentId.Create("classic.housing.02");
			long rentDueMinute = 480 + calendar.MinutesPerMonth;
			HousingSnapshot housing = new HousingSnapshot(rentalId, 10000, rentDueMinute);
			int paymentCount = 0;
			long paymentMinute = -1;

			BankAccountSnapshot bank = PeriodScheduler.Process(
				calendar,
				rentDueMinute - 1,
				rentDueMinute,
				null,
				housing,
				Money.FromCents(10001),
				null,
				(minute, rent) =>
				{
					paymentCount++;
					paymentMinute = minute;
				},
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			Assert.IsNull(bank);
			Assert.AreEqual(1, paymentCount);
			Assert.AreEqual(rentDueMinute, paymentMinute);
			Assert.AreEqual(1, walletAfter.Cents);
			Assert.AreEqual(rentalId, housingAfter.ActiveHousingId);
			Assert.AreEqual(rentDueMinute + calendar.MinutesPerMonth, housingAfter.NextRentPaymentMinute);
		}

		[Test]
		public void Process_RentDueWithoutEnoughMoney_MovesToBasicHousingWithoutOverdraft()
		{
			GameCalendar calendar = Calendar;
			long rentDueMinute = 480 + calendar.MinutesPerMonth;
			HousingSnapshot housing = new HousingSnapshot(ContentId.Create("classic.housing.02"), 10000, rentDueMinute);
			int paymentCount = 0;

			PeriodScheduler.Process(
				calendar,
				rentDueMinute - 1,
				rentDueMinute,
				null,
				housing,
				Money.FromCents(9999),
				null,
				(minute, rent) => paymentCount++,
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			Assert.AreEqual(0, paymentCount);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, housingAfter.ActiveHousingId.Value);
			Assert.IsFalse(housingAfter.HasRental);
			Assert.AreEqual(0, housingAfter.NextRentPaymentMinute);
			Assert.AreEqual(9999, walletAfter.Cents);
		}

		[Test]
		public void Process_LongInterval_ChargesEachAffordableRentAndFallsBackAtFirstUnpaidDate()
		{
			GameCalendar calendar = Calendar;
			long rentDueMinute = 480 + calendar.MinutesPerMonth;
			HousingSnapshot housing = new HousingSnapshot(ContentId.Create("classic.housing.02"), 10000, rentDueMinute);
			int paymentCount = 0;
			long endMinute = rentDueMinute + 2 * calendar.MinutesPerMonth;

			PeriodScheduler.Process(
				calendar,
				rentDueMinute - 1,
				endMinute,
				null,
				housing,
				Money.FromCents(20000),
				null,
				(minute, rent) => paymentCount++,
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			Assert.AreEqual(2, paymentCount);
			Assert.AreEqual(0, walletAfter.Cents);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, housingAfter.ActiveHousingId.Value);
			Assert.IsFalse(housingAfter.HasRental);
		}
	}
}