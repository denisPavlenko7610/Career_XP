namespace CareerXP
{
	public sealed class WorldEventDefinition : IContentDefinition
	{
		public WorldEventDefinition(
			ContentId id,
			WorldNewsKind kind,
			WorldTopic topic,
			int fromYear,
			int toYear,
			int half,
			int demandBps,
			int durationDays,
			int cooldownDays)
		{
			Id = DefinitionGuard.Id(id);
			Kind = kind;
			Topic = topic;
			FromYear = DefinitionGuard.Positive(id, "fromYear", fromYear);
			ToYear = toYear;
			Half = half;
			DemandBps = demandBps;
			DurationDays = DefinitionGuard.Positive(id, "durationDays", durationDays);
			CooldownDays = DefinitionGuard.NotNegative(id, "cooldownDays", cooldownDays);

			if (toYear < fromYear)
			{
				throw DefinitionGuard.Fail(id, "toYear", "must not be before fromYear");
			}

			if (half < 1 || half > 2)
			{
				throw DefinitionGuard.Fail(id, "half", "must be 1 or 2");
			}

			if (demandBps < WorldTimeline.MinimumDemandBps || demandBps > WorldTimeline.MaximumDemandBps)
			{
				throw DefinitionGuard.Fail(id, "demandBps", "is outside the supported demand range");
			}
		}

		public ContentId Id { get; }

		public WorldNewsKind Kind { get; }

		public WorldTopic Topic { get; }

		public int FromYear { get; }

		public int ToYear { get; }

		public int Half { get; }

		public int DemandBps { get; }

		public int DurationDays { get; }

		public int CooldownDays { get; }

		public string TitleKey
		{
			get { return Id.Value + ".title"; }
		}

		public string BodyKey
		{
			get { return Id.Value + ".body"; }
		}
	}
}
