using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PeriodSchedulerTests
	{
		[Test]
		public void Constructor_NegativeLastInterestMonth_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new BankAccountSnapshot(Money.FromCents(100), Money.FromCents(50), -1));

			Assert.AreEqual("lastInterestMonth", exception.ParamName);
		}

		[Test]
		public void Constructor_MinimumBalanceAboveDeposit_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new BankAccountSnapshot(Money.FromCents(100), Money.FromCents(101), 1));

			Assert.AreEqual("minimumBalanceThisMonth", exception.ParamName);
		}

		[TestCase(0L, 0L, 0L)]
		[TestCase(100L, 100L, 0L)]
		[TestCase(500L, 200L, 3L)]
		public void Constructor_ValidBalancesAndMonth_CreatesSnapshot(long depositCents, long minimumBalanceCents, long lastInterestMonth)
		{
			BankAccountSnapshot snapshot = new BankAccountSnapshot(
				Money.FromCents(depositCents),
				Money.FromCents(minimumBalanceCents),
				lastInterestMonth);

			Assert.AreEqual(depositCents, snapshot.DepositBalance.Cents);
			Assert.AreEqual(minimumBalanceCents, snapshot.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(lastInterestMonth, snapshot.LastInterestMonth);
		}

		[Test]
		public void Constructor_InvalidActiveHousingId_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new HousingSnapshot(default(ContentId), 0, 0));

			Assert.AreEqual("activeHousingId", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeMonthlyRent_ThrowsArgumentOutOfRangeException()
		{
			ContentId activeHousingId = ContentId.Create(HousingSnapshot.BasicHousingIdValue);
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new HousingSnapshot(activeHousingId, -1, 0));

			Assert.AreEqual("monthlyRentMinor", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeNextRentPaymentMinute_ThrowsArgumentOutOfRangeException()
		{
			ContentId activeHousingId = ContentId.Create("classic.housing.02");
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new HousingSnapshot(activeHousingId, 1, -1));

			Assert.AreEqual("nextRentPaymentMinute", exception.ParamName);
		}

		[Test]
		public void Constructor_ZeroRentWithPaymentDate_ThrowsArgumentException()
		{
			ContentId activeHousingId = ContentId.Create(HousingSnapshot.BasicHousingIdValue);
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new HousingSnapshot(activeHousingId, 0, 1));

			Assert.AreEqual("nextRentPaymentMinute", exception.ParamName);
		}

		[Test]
		public void Constructor_RentalWithoutPaymentDate_ThrowsArgumentException()
		{
			ContentId activeHousingId = ContentId.Create("classic.housing.02");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new HousingSnapshot(activeHousingId, 1, 0));

			Assert.AreEqual("nextRentPaymentMinute", exception.ParamName);
		}

		[Test]
		public void Constructor_BasicHousingWithRent_ThrowsArgumentException()
		{
			ContentId activeHousingId = ContentId.Create(HousingSnapshot.BasicHousingIdValue);
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new HousingSnapshot(activeHousingId, 1, 1));

			Assert.AreEqual("nextRentPaymentMinute", exception.ParamName);
		}

		[Test]
		public void Constructor_InvalidOwnedHousingId_ThrowsArgumentException()
		{
			ContentId activeHousingId = ContentId.Create(HousingSnapshot.BasicHousingIdValue);
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new HousingSnapshot(activeHousingId, 0, 0, new[] { default(ContentId) }));

			Assert.AreEqual("ownedHousingIds", exception.ParamName);
		}

		[Test]
		public void Constructor_DuplicateOwnedHousingId_ThrowsArgumentException()
		{
			ContentId activeHousingId = ContentId.Create(HousingSnapshot.BasicHousingIdValue);
			ContentId ownedHousingId = ContentId.Create("classic.housing.02");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new HousingSnapshot(activeHousingId, 0, 0, new[] { ownedHousingId, ownedHousingId }));

			Assert.AreEqual("ownedHousingIds", exception.ParamName);
		}

		[Test]
		public void Constructor_ZeroRentAndZeroPaymentDate_CreatesSnapshot()
		{
			ContentId activeHousingId = ContentId.Create(HousingSnapshot.BasicHousingIdValue);

			HousingSnapshot snapshot = new HousingSnapshot(activeHousingId, 0, 0, null);

			Assert.AreEqual(activeHousingId, snapshot.ActiveHousingId);
			Assert.AreEqual(0, snapshot.MonthlyRentMinor);
			Assert.AreEqual(0, snapshot.NextRentPaymentMinute);
			Assert.IsFalse(snapshot.HasRental);
			Assert.IsEmpty(snapshot.OwnedHousingIds);
		}

		[Test]
		public void Constructor_MinimumPositiveRentAndPaymentDate_CreatesRentalSnapshot()
		{
			ContentId activeHousingId = ContentId.Create("classic.housing.02");

			HousingSnapshot snapshot = new HousingSnapshot(activeHousingId, 1, 1, new[] { activeHousingId });

			Assert.AreEqual(activeHousingId, snapshot.ActiveHousingId);
			Assert.AreEqual(1, snapshot.MonthlyRentMinor);
			Assert.AreEqual(1, snapshot.NextRentPaymentMinute);
			Assert.IsTrue(snapshot.HasRental);
			CollectionAssert.AreEqual(new[] { activeHousingId }, snapshot.OwnedHousingIds);
		}

		private static GameCalendar Calendar
		{
			get { return new GameCalendar(30); }
		}

		[TestCase(ClockPeriod.Hour, 479L, 1L)]
		[TestCase(ClockPeriod.Hour, 480L, 60L)]
		[TestCase(ClockPeriod.Day, 480L, 960L)]
		[TestCase(ClockPeriod.Day, 1440L, 1440L)]
		[TestCase(ClockPeriod.Month, 480L, 30L * GameCalendar.MinutesPerDay - 480L)]
		[TestCase(ClockPeriod.Month, 30L * GameCalendar.MinutesPerDay, 30L * GameCalendar.MinutesPerDay)]
		public void MinutesUntilNext_ValidTime_ReturnsDistanceToPeriodBoundary(ClockPeriod period, long totalMinutes, long expectedMinutes)
		{
			long minutesUntilNext = Calendar.MinutesUntilNext(period, totalMinutes);

			Assert.AreEqual(expectedMinutes, minutesUntilNext);
		}

		[TestCase(-1L)]
		[TestCase(long.MinValue)]
		public void MinutesUntilNext_NegativeTime_ThrowsArgumentOutOfRangeException(long totalMinutes)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => Calendar.MinutesUntilNext(ClockPeriod.Hour, totalMinutes));

			Assert.AreEqual("totalMinutes", exception.ParamName);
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
			int unpaidRentCount = 0;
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
				failure => unpaidRentCount++,
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			Assert.IsNull(bank);
			Assert.AreEqual(1, paymentCount);
			Assert.AreEqual(0, unpaidRentCount);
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
			int unpaidRentCount = 0;
			UnpaidRentEvent unpaidRent = default;

			PeriodScheduler.Process(
				calendar,
				rentDueMinute - 1,
				rentDueMinute,
				null,
				housing,
				Money.FromCents(9999),
				null,
				(minute, rent) => paymentCount++,
				failure =>
				{
					unpaidRentCount++;
					unpaidRent = failure;
				},
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			Assert.AreEqual(0, paymentCount);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, housingAfter.ActiveHousingId.Value);
			Assert.IsFalse(housingAfter.HasRental);
			Assert.AreEqual(0, housingAfter.NextRentPaymentMinute);
			Assert.AreEqual(9999, walletAfter.Cents);
			Assert.AreEqual(1, unpaidRentCount);
			Assert.AreEqual(rentDueMinute, unpaidRent.Minute);
			Assert.AreEqual(10000, unpaidRent.RentMinor);
			Assert.AreEqual(9999, unpaidRent.AvailableMinor);
			Assert.AreEqual(1, unpaidRent.ShortfallMinor);
		}

		[Test]
		public void Process_LongInterval_ChargesEachAffordableRentAndFallsBackAtFirstUnpaidDate()
		{
			GameCalendar calendar = Calendar;
			long rentDueMinute = 480 + calendar.MinutesPerMonth;
			HousingSnapshot housing = new HousingSnapshot(ContentId.Create("classic.housing.02"), 10000, rentDueMinute);
			int paymentCount = 0;
			int unpaidRentCount = 0;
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
				failure => unpaidRentCount++,
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			Assert.AreEqual(2, paymentCount);
			Assert.AreEqual(1, unpaidRentCount);
			Assert.AreEqual(0, walletAfter.Cents);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, housingAfter.ActiveHousingId.Value);
			Assert.IsFalse(housingAfter.HasRental);
		}

		[Test]
		public void UnpaidRentEvent_MinimumShortfall_IsAccepted()
		{
			UnpaidRentEvent unpaidRent = new UnpaidRentEvent(0, 1, 0);

			Assert.AreEqual(0, unpaidRent.Minute);
			Assert.AreEqual(1, unpaidRent.RentMinor);
			Assert.AreEqual(0, unpaidRent.AvailableMinor);
			Assert.AreEqual(1, unpaidRent.ShortfallMinor);
		}

		[TestCase(-1, 1, 0)]
		[TestCase(0, 0, 0)]
		[TestCase(0, 1, -1)]
		[TestCase(0, 1, 1)]
		public void UnpaidRentEvent_InvalidValues_ThrowArgumentOutOfRangeException(
			long minute,
			long rentMinor,
			long availableMinor)
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(
				() => new UnpaidRentEvent(minute, rentMinor, availableMinor));
		}
	}
}