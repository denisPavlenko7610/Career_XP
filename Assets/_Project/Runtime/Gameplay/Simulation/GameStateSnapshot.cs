namespace CareerXP
{
	public readonly struct GameStateSnapshot
	{
		public GameStateSnapshot(CharacterSnapshot character, long minute, ulong randomState)
		{
			Character = character;
			Minute = minute;
			RandomState = randomState;
		}

		public CharacterSnapshot Character { get; }

		public long Minute { get; }

		public ulong RandomState { get; }
	}
}
