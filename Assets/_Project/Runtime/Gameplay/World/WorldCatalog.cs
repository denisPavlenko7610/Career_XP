using System;

namespace CareerXP
{
	public sealed class WorldCatalog
	{
		public WorldCatalog(
			int startYear,
			int daysPerYear,
			ContentCatalog<WorldEventDefinition> milestones,
			ContentCatalog<WorldEventDefinition> incidents,
			ContentCatalog<WorldVacancyDefinition> vacancies,
			ContentCatalog<WorldChoiceDefinition> choices,
			ContentCatalog<WorldGigEraDefinition> gigEras,
			ContentCatalog<WorldItemEraDefinition> itemEras)
		{
			if (startYear <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(startYear), startYear, "startYear must be positive");
			}

			if (daysPerYear < 2 || daysPerYear % 2 != 0)
			{
				throw new ArgumentOutOfRangeException(nameof(daysPerYear), daysPerYear, "daysPerYear must be even and at least 2");
			}

			StartYear = startYear;
			DaysPerYear = daysPerYear;
			Milestones = milestones ?? throw new ArgumentNullException(nameof(milestones));
			Incidents = incidents ?? throw new ArgumentNullException(nameof(incidents));
			Vacancies = vacancies ?? throw new ArgumentNullException(nameof(vacancies));
			Choices = choices ?? throw new ArgumentNullException(nameof(choices));
			GigEras = gigEras ?? throw new ArgumentNullException(nameof(gigEras));
			ItemEras = itemEras ?? throw new ArgumentNullException(nameof(itemEras));

			foreach (WorldEventDefinition milestone in Milestones.All)
			{
				if (milestone.FromYear < startYear)
				{
					throw DefinitionGuard.Fail(milestone.Id, "year", "must not be before the start year");
				}
			}
		}

		public int StartYear { get; }

		public int DaysPerYear { get; }

		public ContentCatalog<WorldEventDefinition> Milestones { get; }

		public ContentCatalog<WorldEventDefinition> Incidents { get; }

		public ContentCatalog<WorldVacancyDefinition> Vacancies { get; }

		public ContentCatalog<WorldChoiceDefinition> Choices { get; }

		public ContentCatalog<WorldGigEraDefinition> GigEras { get; }

		public ContentCatalog<WorldItemEraDefinition> ItemEras { get; }
	}
}
