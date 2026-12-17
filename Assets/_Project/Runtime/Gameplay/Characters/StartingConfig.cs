namespace CareerXP
{
	public sealed class StartingConfig
	{
		public const int MinimumKarma = -100;
		public const int MaximumKarma = 100;
		public const int MaximumNeed = 100;
		public const int DefaultPcRating = 10;
		public const int MaximumPcRating = 120;
		public const int MinutesPerDay = 24 * 60;

		public StartingConfig(
			long moneyMinor,
			long xp,
			int karma,
			int satiety,
			int energy,
			int startMinute,
			int pcRating = DefaultPcRating
		)
		{
			MoneyMinor = Guard.NotNegative("startMoneyMinor", moneyMinor);
			Xp = Guard.NotNegative("startXp", xp);
			Karma = Guard.Range("startKarma", karma, MinimumKarma, MaximumKarma);
			Satiety = Guard.Range("startSatiety", satiety, 0, MaximumNeed);
			Energy = Guard.Range("startEnergy", energy, 0, MaximumNeed);
			StartMinute = Guard.Range("startMinute", startMinute, 0, int.MaxValue);
			PcRating = Guard.Range("startPcRating", pcRating, 0, MaximumPcRating);
		}

		public long MoneyMinor { get; }

		public long Xp { get; }

		public int Karma { get; }

		public int Satiety { get; }

		public int Energy { get; }

		public int StartMinute { get; }

		public int PcRating { get; }

		private static class Guard
		{
			public static long NotNegative(string field, long value)
			{
				if (value < 0)
				{
					throw new System.ArgumentOutOfRangeException(field, value, field + " must not be negative");
				}

				return value;
			}

			public static int Range(string field, int value, int minimum, int maximum)
			{
				if (value < minimum || value > maximum)
				{
					throw new System.ArgumentOutOfRangeException(field, value, field + " must be between " + minimum + " and " + maximum);
				}

				return value;
			}
		}
	}
}
