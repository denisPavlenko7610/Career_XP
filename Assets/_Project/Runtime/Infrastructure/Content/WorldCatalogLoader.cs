using System;
using System.Collections.Generic;

namespace CareerXP.Infrastructure.Content
{
	public sealed class WorldCatalogLoader
	{
		public const string TimelinePath = "Catalogs/World/Timeline.csv";
		public const string MilestonesPath = "Catalogs/World/Milestones.csv";
		public const string IncidentsPath = "Catalogs/World/Incidents.csv";
		public const string VacanciesPath = "Catalogs/World/Vacancies.csv";
		public const string ChoicesPath = "Catalogs/World/Choices.csv";
		public const string GigErasPath = "Catalogs/World/GigEras.csv";
		public const string ItemErasPath = "Catalogs/World/ItemEras.csv";

		public static readonly string[] Paths =
		{
			TimelinePath,
			MilestonesPath,
			IncidentsPath,
			VacanciesPath,
			ChoicesPath,
			GigErasPath,
			ItemErasPath
		};

		private readonly Func<string, string> _readText;

		public WorldCatalogLoader(Func<string, string> readText)
		{
			_readText = readText ?? throw new ArgumentNullException(nameof(readText));
		}

		public WorldCatalog Load()
		{
			ContentCatalog<WorldEventDefinition> milestones = Build(MilestonesPath, row =>
			{
				int year = row.GetInt("year");

				return new WorldEventDefinition(
					Id(row, "id"),
					EnumValue<WorldNewsKind>(row, "kind"),
					EnumValue<WorldTopic>(row, "topic"),
					year,
					year,
					row.GetInt("half"),
					row.GetInt("demandBps"),
					row.GetInt("durationDays"),
					0);
			});
			ContentCatalog<WorldEventDefinition> incidents = Build(IncidentsPath, row => new WorldEventDefinition(
				Id(row, "id"),
				EnumValue<WorldNewsKind>(row, "kind"),
				EnumValue<WorldTopic>(row, "topic"),
				row.GetInt("fromYear"),
				row.GetInt("toYear"),
				1,
				row.GetInt("demandBps"),
				row.GetInt("durationDays"),
				row.GetInt("cooldownDays")));
			ContentCatalog<WorldVacancyDefinition> vacancies = Build(VacanciesPath, row => new WorldVacancyDefinition(
				Id(row, "id"),
				EnumValue<WorldTopic>(row, "topic"),
				row.GetInt("fromYear"),
				row.GetInt("toYear"),
				row.GetInt("durationMinutes"),
				row.GetInt("energyCost"),
				row.GetInt("payBps")));
			ContentCatalog<WorldChoiceDefinition> choices = Build(ChoicesPath, row => new WorldChoiceDefinition(
				Id(row, "id"),
				row.GetInt("fromYear"),
				row.GetInt("toYear"),
				Option(row, "a"),
				Option(row, "b")));
			ContentCatalog<WorldGigEraDefinition> gigEras = Build(GigErasPath, row => new WorldGigEraDefinition(
				Id(row, "id"),
				Id(row, "gigId"),
				EnumValue<WorldTopic>(row, "topic"),
				row.GetInt("fromYear"),
				row.GetString("text")));
			ContentCatalog<WorldItemEraDefinition> itemEras = Build(ItemErasPath, row => new WorldItemEraDefinition(
				Id(row, "id"),
				Id(row, "itemId"),
				row.GetInt("fromYear"),
				row.GetString("text")));

			try
			{
				return new WorldCatalog(
					ReadTimelineValue("start_year"),
					ReadTimelineValue("days_per_year"),
					milestones,
					incidents,
					vacancies,
					choices,
					gigEras,
					itemEras);
			}
			catch (ArgumentException exception)
			{
				throw new CatalogImportException("World catalog", 0, exception.Message, exception);
			}
		}

		private static WorldChoiceOption Option(CatalogRow row, string prefix)
		{
			return new WorldChoiceOption(
				row.GetInt(prefix + "MoneyHours"),
				row.GetInt(prefix + "XpHours"),
				row.GetInt(prefix + "Energy"),
				row.GetInt(prefix + "Karma"));
		}

		private static ContentId Id(CatalogRow row, string column)
		{
			return ContentId.Create(row.GetString(column));
		}

		private static T EnumValue<T>(CatalogRow row, string column) where T : struct, Enum
		{
			string text = row.GetString(column);

			foreach (T value in Enum.GetValues(typeof(T)))
			{
				if (string.Equals(value.ToString(), text, StringComparison.OrdinalIgnoreCase))
				{
					return value;
				}
			}

			throw new ArgumentException("Unknown " + column + " '" + text + "'", column);
		}

		private int ReadTimelineValue(string name)
		{
			foreach (CatalogRow row in CatalogTable.Parse(TimelinePath, _readText(TimelinePath), "id", "value").Rows)
			{
				if (row.GetString("id") == name)
				{
					return row.GetInt("value");
				}
			}

			throw new CatalogImportException(TimelinePath, 0, "missing row '" + name + "'");
		}

		private ContentCatalog<T> Build<T>(string path, Func<CatalogRow, T> map) where T : IContentDefinition
		{
			List<T> items = new List<T>();

			foreach (CatalogRow row in CatalogTable.Parse(path, _readText(path)).Rows)
			{
				try
				{
					items.Add(map(row));
				}
				catch (ArgumentException exception)
				{
					throw new CatalogImportException(path, row.Line, exception.Message, exception);
				}
			}

			try
			{
				return new ContentCatalog<T>(items);
			}
			catch (ArgumentException exception)
			{
				throw new CatalogImportException(path, 0, exception.Message, exception);
			}
		}
	}
}
