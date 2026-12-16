namespace CareerXP
{
	public sealed class FoodDefinition : IContentDefinition
	{
		public FoodDefinition(ContentId id, string nameKey, long priceMinor, int durationMinutes, int satietyGain)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			PriceMinor = DefinitionGuard.NotNegative(id, "priceMinor", priceMinor);
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			SatietyGain = DefinitionGuard.NotNegative(id, "satietyGain", satietyGain);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long PriceMinor { get; }

		public int DurationMinutes { get; }

		public int SatietyGain { get; }
	}
}
