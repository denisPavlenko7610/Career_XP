using System;

namespace CareerXP
{
	public static class PeriodScheduler
	{
		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank)
		{
			return Process(calendar, fromMinute, toMinute, bank, null);
		}

		public static BankAccountSnapshot Process(
			GameCalendar calendar,
			long fromMinute,
			long toMinute,
			BankAccountSnapshot bank,
			Action<long, long, Money> interestAccrued)
		{
			if (calendar == null)
			{
				throw new ArgumentNullException(nameof(calendar));
			}

			if (fromMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(fromMinute), fromMinute, "fromMinute must not be negative");
			}

			if (toMinute < fromMinute)
			{
				throw new ArgumentOutOfRangeException(nameof(toMinute), toMinute, "toMinute must not be before fromMinute");
			}

			if (bank == null)
			{
				return null;
			}

			BankAccount account = new BankAccount(new Wallet(Money.Zero));
			account.Restore(bank);
			long currentMinute = fromMinute;

			while (currentMinute < toMinute)
			{
				long remainingMinutes = toMinute - currentMinute;
				long minutesToHour = calendar.MinutesUntilNext(ClockPeriod.Hour, currentMinute);
				long minutesToDay = calendar.MinutesUntilNext(ClockPeriod.Day, currentMinute);
				long minutesToMonth = calendar.MinutesUntilNext(ClockPeriod.Month, currentMinute);
				long step = Math.Min(remainingMinutes, Math.Min(minutesToHour, Math.Min(minutesToDay, minutesToMonth)));

				currentMinute += step;

				if (step == minutesToMonth)
				{
					long closedMonth = currentMinute / calendar.MinutesPerMonth;

					if (closedMonth > account.LastInterestMonth)
					{
						if (!account.TryAccrueMonthlyInterest(closedMonth, out Money interest))
						{
							throw new OverflowException("monthly interest would exceed the maximum deposit balance");
						}

						if (!interest.IsZero)
						{
							interestAccrued?.Invoke(closedMonth, currentMinute, interest);
						}
					}
				}
			}

			return account.Capture();
		}
	}
}