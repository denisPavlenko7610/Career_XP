using System;

namespace CareerXP
{
	public sealed class GameSessionSaveData
	{
		public GameSessionSaveData(
			int contentVersion,
			long gameSeed,
			CharacterSnapshot character,
			long totalMinutes,
			ulong randomState,
			int pcRating = StartingConfig.DefaultPcRating
		)
		{
			if (contentVersion <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(contentVersion), contentVersion, "contentVersion must be positive");
			}

			if (totalMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(totalMinutes), totalMinutes, "totalMinutes must not be negative");
			}

			if (pcRating < 0 || pcRating > StartingConfig.MaximumPcRating)
			{
				throw new ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating is outside the supported range");
			}

			ContentVersion = contentVersion;
			GameSeed = gameSeed;
			Character = character;
			TotalMinutes = totalMinutes;
			RandomState = randomState;
			PcRating = pcRating;
		}

		public int ContentVersion { get; }

		public long GameSeed { get; }

		public CharacterSnapshot Character { get; }

		public long TotalMinutes { get; }

		public ulong RandomState { get; }

		public int PcRating { get; }
	}
}