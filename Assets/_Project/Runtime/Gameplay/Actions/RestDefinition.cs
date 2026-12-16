namespace CareerXP
{
	public sealed class RestDefinition : IContentDefinition
	{
		public RestDefinition(ContentId id, string nameKey, long priceMinor, int durationMinutes, int energyGain)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			PriceMinor = DefinitionGuard.NotNegative(id, "priceMinor", priceMinor);
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			EnergyGain = DefinitionGuard.NotNegative(id, "energyGain", energyGain);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long PriceMinor { get; }

		public int DurationMinutes { get; }

		public int EnergyGain { get; }
	}
}
