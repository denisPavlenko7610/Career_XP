namespace CareerXP
{
	public sealed class GigDefinition : IContentDefinition
	{
		public GigDefinition(ContentId id, string nameKey, int durationMinutes, long rewardMinor, int rewardXp, int energyCost, ContentId requiredRankId, int minPcRating, ContentId? requiredSoftwareId, bool requiresTravel = false)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			RewardMinor = DefinitionGuard.NotNegative(id, "rewardMinor", rewardMinor);
			RewardXp = DefinitionGuard.NotNegative(id, "rewardXp", rewardXp);
			EnergyCost = DefinitionGuard.NotNegative(id, "energyCost", energyCost);

			if (!requiredRankId.IsValid)
			{
				throw DefinitionGuard.Fail(id, "requiredRankId", "is missing or invalid");
			}

			RequiredRankId = requiredRankId;
			MinPcRating = DefinitionGuard.NotNegative(id, "minPcRating", minPcRating);
			RequiredSoftwareId = requiredSoftwareId;
			RequiresTravel = requiresTravel;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int DurationMinutes { get; }

		public long RewardMinor { get; }

		public int RewardXp { get; }

		public int EnergyCost { get; }

		public ContentId RequiredRankId { get; }

		public int MinPcRating { get; }

		public ContentId? RequiredSoftwareId { get; }

		public bool RequiresTravel { get; }
	}
}
