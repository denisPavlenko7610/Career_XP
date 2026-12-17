namespace CareerXP
{
	public readonly struct GameTime
	{
		public GameTime(long totalMinutes, long day, int hour, int minute, long month, int dayOfMonth)
		{
			TotalMinutes = totalMinutes;
			Day = day;
			Hour = hour;
			Minute = minute;
			Month = month;
			DayOfMonth = dayOfMonth;
		}

		public long TotalMinutes { get; }

		public long Day { get; }

		public int Hour { get; }

		public int Minute { get; }

		public long Month { get; }

		public int DayOfMonth { get; }
	}
}
