namespace CareerXP
{
	public sealed class WorldVacancyDefinition : IContentDefinition
	{
		public WorldVacancyDefinition(
			ContentId id,
			WorldTopic topic,
			int fromYear,
			int toYear,
			int durationMinutes,
			int energyCost,
			int payBps)
		{
			Id = DefinitionGuard.Id(id);
			Topic = topic;
			FromYear = DefinitionGuard.Positive(id, "fromYear", fromYear);
			ToYear = toYear;
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			EnergyCost = DefinitionGuard.Positive(id, "energyCost", energyCost);
			PayBps = DefinitionGuard.Positive(id, "payBps", payBps);

			if (toYear < fromYear)
			{
				throw DefinitionGuard.Fail(id, "toYear", "must not be before fromYear");
			}

			if (durationMinutes % GameCalendar.MinutesPerHour != 0)
			{
				throw DefinitionGuard.Fail(id, "durationMinutes", "must use whole hours");
			}
		}

		public ContentId Id { get; }

		public WorldTopic Topic { get; }

		public int FromYear { get; }

		public int ToYear { get; }

		public int DurationMinutes { get; }

		public int EnergyCost { get; }

		public int PayBps { get; }

		public string NameKey
		{
			get { return Id.Value + ".name"; }
		}
	}
}
