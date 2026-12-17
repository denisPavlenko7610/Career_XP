namespace CareerXP
{
	public readonly struct CharacterSnapshot
	{
		public CharacterSnapshot(Money money, long xp, int karma, int satiety, int satietyRemainder, int energy)
		{
			Money = money;
			Xp = xp;
			Karma = karma;
			Satiety = satiety;
			SatietyRemainder = satietyRemainder;
			Energy = energy;
		}

		public Money Money { get; }

		public long Xp { get; }

		public int Karma { get; }

		public int Satiety { get; }

		public int SatietyRemainder { get; }

		public int Energy { get; }
	}
}
