namespace CareerXP
{
	public sealed class ActionDefinition : IContentDefinition
	{
		public ActionDefinition(ContentId id, string nameKey, int durationMinutes, long costMinor, int rewardXp, int energyDelta, int satietyDelta, string handlerId)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			CostMinor = DefinitionGuard.NotNegative(id, "costMinor", costMinor);
			RewardXp = DefinitionGuard.NotNegative(id, "rewardXp", rewardXp);
			EnergyDelta = energyDelta;
			SatietyDelta = satietyDelta;
			HandlerId = DefinitionGuard.Text(id, "handlerId", handlerId);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int DurationMinutes { get; }

		public long CostMinor { get; }

		public int RewardXp { get; }

		public int EnergyDelta { get; }

		public int SatietyDelta { get; }

		public string HandlerId { get; }
	}
}
