using System;

namespace CareerXP
{
	public sealed class GameCalendar
	{
		public const int MinutesPerHour = 60;
		public const int HoursPerDay = 24;
		public const int MinutesPerDay = MinutesPerHour * HoursPerDay;

		public GameCalendar(int daysPerMonth)
		{
			if (daysPerMonth < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(daysPerMonth), daysPerMonth, "daysPerMonth must be at least 1");
			}

			DaysPerMonth = daysPerMonth;
			MinutesPerMonth = (long)daysPerMonth * MinutesPerDay;
		}

		public int DaysPerMonth { get; }

		public long MinutesPerMonth { get; }

		public GameTime At(long totalMinutes)
		{
			if (totalMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(totalMinutes), totalMinutes, "totalMinutes must not be negative");
			}

			long dayIndex = totalMinutes / MinutesPerDay;
			int minuteOfDay = (int)(totalMinutes % MinutesPerDay);
			long monthIndex = dayIndex / DaysPerMonth;

			return new GameTime(
				totalMinutes,
				dayIndex + 1,
				minuteOfDay / MinutesPerHour,
				minuteOfDay % MinutesPerHour,
				monthIndex + 1,
				(int)(dayIndex % DaysPerMonth) + 1);
		}

		public long MinutesUntilNext(ClockPeriod period, long totalMinutes)
		{
			long length = LengthOf(period);

			if (totalMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(totalMinutes), totalMinutes, "totalMinutes must not be negative");
			}

			return length - totalMinutes % length;
		}

		public long PeriodsCrossed(ClockPeriod period, long fromMinutes, long toMinutes)
		{
			if (fromMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(fromMinutes), fromMinutes, "fromMinutes must not be negative");
			}

			if (toMinutes < fromMinutes)
			{
				throw new ArgumentOutOfRangeException(nameof(toMinutes), toMinutes, "toMinutes must not be before fromMinutes");
			}

			long length = LengthOf(period);

			return toMinutes / length - fromMinutes / length;
		}

		private long LengthOf(ClockPeriod period)
		{
			switch (period)
			{
				case ClockPeriod.Hour:
					return MinutesPerHour;
				case ClockPeriod.Day:
					return MinutesPerDay;
				case ClockPeriod.Month:
					return MinutesPerMonth;
			}

			throw new ArgumentOutOfRangeException(nameof(period), period, "unknown period");
		}
	}
}
