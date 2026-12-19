namespace CareerXP
{
	public sealed class CourseDefinition : IContentDefinition
	{
		public CourseDefinition(
			ContentId id,
			string nameKey,
			long costMinor,
			int durationMinutes,
			int rewardXp,
			ContentId? prerequisiteCourseId,
			int blockMinutes)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			CostMinor = DefinitionGuard.NotNegative(id, "costMinor", costMinor);
			DurationMinutes = DefinitionGuard.NotNegative(id, "durationMinutes", durationMinutes);
			RewardXp = DefinitionGuard.NotNegative(id, "rewardXp", rewardXp);
			BlockMinutes = DefinitionGuard.Positive(id, "blockMinutes", blockMinutes);

			if (prerequisiteCourseId.HasValue)
			{
				DefinitionGuard.Id(prerequisiteCourseId.Value);
			}

			PrerequisiteCourseId = prerequisiteCourseId;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long CostMinor { get; }

		public int DurationMinutes { get; }

		public int RewardXp { get; }

		public ContentId? PrerequisiteCourseId { get; }

		public int BlockMinutes { get; }
	}
}