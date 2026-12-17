using System;

namespace CareerXP.Infrastructure.Persistence
{
	[Serializable]
	public sealed class SaveData
	{
		public const int CurrentSchemaVersion = 1;

		public int schemaVersion = CurrentSchemaVersion;
		public int contentVersion;
		public long gameSeed;
		public ulong rngState;
		public SaveClockData clock;
		public SaveCharacterData character;
		public SaveWalletData wallet;
	}

	[Serializable]
	public sealed class SaveClockData
	{
		public long totalMinutes;
	}

	[Serializable]
	public sealed class SaveCharacterData
	{
		public long xp;
		public int karma;
		public int satiety;
		public int satietyRemainder;
		public int energy;
	}

	[Serializable]
	public sealed class SaveWalletData
	{
		public long balanceCents;
	}
}