namespace CareerXP
{
	public sealed class EducationDefinition : IContentDefinition
	{
		public EducationDefinition(
			ContentId id,
			string nameKey,
			int level,
			long costMinor,
			int durationMinutes,
			int rewardXp,
			ContentId? prerequisiteId,
			bool isStarting)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			Level = DefinitionGuard.Positive(id, "level", level);
			CostMinor = DefinitionGuard.NotNegative(id, "costMinor", costMinor);
			DurationMinutes = DefinitionGuard.NotNegative(id, "durationMinutes", durationMinutes);
			RewardXp = DefinitionGuard.NotNegative(id, "rewardXp", rewardXp);

			if (prerequisiteId.HasValue)
			{
				DefinitionGuard.Id(prerequisiteId.Value);
			}

			PrerequisiteId = prerequisiteId;
			IsStarting = isStarting;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Level { get; }

		public long CostMinor { get; }

		public int DurationMinutes { get; }

		public int RewardXp { get; }

		public ContentId? PrerequisiteId { get; }

		public bool IsStarting { get; }
	}
}