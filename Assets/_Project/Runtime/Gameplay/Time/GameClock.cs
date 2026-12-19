using System;

namespace CareerXP
{
	public sealed class GameClock
	{
		private readonly GameCalendar _calendar;

		public GameClock(GameCalendar calendar, long startMinute)
		{
			_calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));

			if (startMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(startMinute), startMinute, "startMinute must not be negative");
			}

			TotalMinutes = startMinute;
		}

		public long TotalMinutes { get; private set; }

		public GameCalendar Calendar
		{
			get { return _calendar; }
		}

		public GameTime Now
		{
			get { return _calendar.At(TotalMinutes); }
		}

		public long MinutesUntilNext(ClockPeriod period)
		{
			return _calendar.MinutesUntilNext(period, TotalMinutes);
		}

		public void Restore(long totalMinutes)
		{
			if (totalMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(totalMinutes), totalMinutes, "totalMinutes must not be negative");
			}

			TotalMinutes = totalMinutes;
		}

		public long Advance(long minutes)
		{
			if (minutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minutes), minutes, "minutes must not be negative");
			}

			if (minutes > long.MaxValue - TotalMinutes)
			{
				throw new ArgumentOutOfRangeException(nameof(minutes), minutes, "the clock would overflow");
			}

			TotalMinutes += minutes;

			return TotalMinutes;
		}
	}
}
