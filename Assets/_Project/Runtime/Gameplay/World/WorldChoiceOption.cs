namespace CareerXP
{
	public readonly struct WorldChoiceOption
	{
		public WorldChoiceOption(int moneyHours, int xpHours, int energy, int karma)
		{
			MoneyHours = moneyHours;
			XpHours = xpHours;
			Energy = energy;
			Karma = karma;
		}

		public int MoneyHours { get; }

		public int XpHours { get; }

		public int Energy { get; }

		public int Karma { get; }
	}
}
