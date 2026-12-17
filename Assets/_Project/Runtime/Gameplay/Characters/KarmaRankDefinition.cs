namespace CareerXP
{
	public sealed class KarmaRankDefinition : IContentDefinition
	{
		public KarmaRankDefinition(ContentId id, string nameKey, int minKarma, int maxKarma)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);

			if (minKarma < StartingConfig.MinimumKarma || minKarma > StartingConfig.MaximumKarma)
			{
				throw DefinitionGuard.Fail(id, "minKarma", "must be between " + StartingConfig.MinimumKarma + " and " + StartingConfig.MaximumKarma + ", was " + minKarma);
			}

			if (maxKarma < StartingConfig.MinimumKarma || maxKarma > StartingConfig.MaximumKarma)
			{
				throw DefinitionGuard.Fail(id, "maxKarma", "must be between " + StartingConfig.MinimumKarma + " and " + StartingConfig.MaximumKarma + ", was " + maxKarma);
			}

			if (maxKarma < minKarma)
			{
				throw DefinitionGuard.Fail(id, "maxKarma", "must not be below minKarma");
			}

			MinKarma = minKarma;
			MaxKarma = maxKarma;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int MinKarma { get; }

		public int MaxKarma { get; }
	}
}
