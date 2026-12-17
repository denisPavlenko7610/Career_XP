using System;

namespace CareerXP
{
	public sealed class GameSessionSaveData
	{
		public GameSessionSaveData(int contentVersion, long gameSeed, CharacterSnapshot character, long totalMinutes, ulong randomState)
		{
			if (contentVersion <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(contentVersion), contentVersion, "contentVersion must be positive");
			}

			if (totalMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(totalMinutes), totalMinutes, "totalMinutes must not be negative");
			}

			ContentVersion = contentVersion;
			GameSeed = gameSeed;
			Character = character;
			TotalMinutes = totalMinutes;
			RandomState = randomState;
		}

		public int ContentVersion { get; }

		public long GameSeed { get; }

		public CharacterSnapshot Character { get; }

		public long TotalMinutes { get; }

		public ulong RandomState { get; }
	}
}