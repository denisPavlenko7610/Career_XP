namespace CareerXP
{
	public sealed class TournamentDefinition : IContentDefinition
	{
		public TournamentDefinition(
			ContentId id,
			string nameKey,
			int difficulty,
			long requiredXp,
			long rewardMinor,
			int rewardXp,
			int questionCount,
			int passCount,
			int cooldownDays)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);

			if (difficulty < 1 || difficulty > 3)
			{
				throw DefinitionGuard.Fail(id, "difficulty", "must be between 1 and 3");
			}

			Difficulty = difficulty;
			RequiredXp = DefinitionGuard.NotNegative(id, "requiredXp", requiredXp);

			if (rewardMinor <= 0)
			{
				throw DefinitionGuard.Fail(id, "rewardMinor", "must be positive");
			}

			RewardMinor = rewardMinor;
			RewardXp = DefinitionGuard.NotNegative(id, "rewardXp", rewardXp);
			QuestionCount = DefinitionGuard.Positive(id, "questionCount", questionCount);

			if (passCount < 1 || passCount > questionCount)
			{
				throw DefinitionGuard.Fail(id, "passCount", "must be between 1 and questionCount");
			}

			PassCount = passCount;
			CooldownDays = DefinitionGuard.NotNegative(id, "cooldownDays", cooldownDays);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Difficulty { get; }

		public long RequiredXp { get; }

		public long RewardMinor { get; }

		public int RewardXp { get; }

		public int QuestionCount { get; }

		public int PassCount { get; }

		public int CooldownDays { get; }
	}
}