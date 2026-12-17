namespace CareerXP
{
	public readonly struct GameStateSnapshot
	{
		public GameStateSnapshot(
			CharacterSnapshot character,
			long minute,
			ulong randomState,
			int pcRating = StartingConfig.DefaultPcRating
		)
		{
			if (pcRating < 0 || pcRating > StartingConfig.MaximumPcRating)
			{
				throw new System.ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating is outside the supported range");
			}

			Character = character;
			Minute = minute;
			RandomState = randomState;
			PcRating = pcRating;
		}

		public CharacterSnapshot Character { get; }

		public long Minute { get; }

		public ulong RandomState { get; }

		public int PcRating { get; }
	}
}
