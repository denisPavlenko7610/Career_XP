using System;

namespace CareerXP
{
	public readonly struct GameSessionState
	{
		public GameSessionState(GameState state, long gameSeed, int contentVersion)
		{
			State = state ?? throw new ArgumentNullException(nameof(state));

			if (contentVersion <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(contentVersion), contentVersion, "contentVersion must be positive");
			}

			GameSeed = gameSeed;
			ContentVersion = contentVersion;
		}

		public GameState State { get; }

		public long GameSeed { get; }

		public int ContentVersion { get; }
	}
}