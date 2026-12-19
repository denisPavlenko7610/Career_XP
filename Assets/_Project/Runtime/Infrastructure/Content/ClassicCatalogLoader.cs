using System;
using System.Collections.Generic;

namespace CareerXP.Infrastructure.Content
{
	public sealed class ClassicCatalogLoader
	{
		public const string ActionsPath = "Catalogs/Classic/Actions.csv";
		public const string FoodPath = "Catalogs/Classic/Food.csv";
		public const string RestPath = "Catalogs/Classic/Rest.csv";
		public const string RanksPath = "Catalogs/Classic/CareerRanks.csv";
		public const string GigsPath = "Catalogs/Classic/Gigs.csv";
		public const string EquipmentPath = "Catalogs/Classic/Equipment.csv";
		public const string SoftwarePath = "Catalogs/Classic/Software.csv";
		public const string EducationPath = "Catalogs/Classic/Education.csv";
		public const string CoursesPath = "Catalogs/Classic/Courses.csv";
		public const string QuizQuestionsPath = "Catalogs/Classic/QuizQuestions.csv";
		public const string TournamentsPath = "Catalogs/Classic/Tournaments.csv";
		public const string PresetsPath = DefinitionJson.PcPresetsPath;

		public static readonly string[] Paths = { ActionsPath, FoodPath, RestPath, RanksPath, GigsPath, EquipmentPath, SoftwarePath, EducationPath, CoursesPath, QuizQuestionsPath, TournamentsPath, PresetsPath };

		private readonly Func<string, string> _readText;

		public ClassicCatalogLoader(Func<string, string> readText)
		{
			_readText = readText ?? throw new ArgumentNullException(nameof(readText));
		}

		public ClassicCatalog Load()
		{
			ContentCatalog<ActionDefinition> configuredActions = Build(ActionsPath, row =>
			{
				ContentId id = Id(row, "id");

				return new ActionDefinition(
					id,
					row.GetString("nameKey"),
					row.GetInt("durationMinutes"),
					row.GetLong("costMinor"),
					new ActionRequirement(id, row.GetInt("minimumEnergy"), row.GetInt("minimumSatiety"), row.GetOptionalInt("maximumSatiety")),
					new ActionEffect(
						id,
						row.GetInt("rewardXp"),
						row.GetInt("energyDelta"),
						row.GetInt("satietyDelta"),
						row.GetLong("rewardMinor"),
						row.GetOptionalInt("targetPcRating"),
						row.GetInt("karmaDelta")),
					row.GetInt("cooldownMinutes"),
					row.GetString("handlerId"));
			});

			ContentCatalog<FoodDefinition> food = Build(FoodPath, row => new FoodDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetLong("priceMinor"),
				row.GetInt("durationMinutes"),
				row.GetInt("satietyGain")));

			ContentCatalog<RestDefinition> rest = Build(RestPath, row => new RestDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetLong("priceMinor"),
				row.GetInt("durationMinutes"),
				row.GetInt("energyGain")));

			List<ActionDefinition> actionDefinitions = new List<ActionDefinition>(configuredActions.All);

			foreach (FoodDefinition item in food.All)
			{
				actionDefinitions.Add(new ActionDefinition(
					item.Id,
					item.NameKey,
					item.DurationMinutes,
					item.PriceMinor,
					new ActionRequirement(item.Id, 0, 0, null),
					new ActionEffect(item.Id, 0, 0, item.SatietyGain),
					0,
					"always"));
			}

			foreach (RestDefinition item in rest.All)
			{
				actionDefinitions.Add(new ActionDefinition(
					item.Id,
					item.NameKey,
					item.DurationMinutes,
					item.PriceMinor,
					new ActionRequirement(item.Id, 0, 0, null),
					new ActionEffect(item.Id, 0, item.EnergyGain, 0),
					0,
					"always"));
			}

			ContentCatalog<ActionDefinition> actions = new ContentCatalog<ActionDefinition>(actionDefinitions);

			ContentCatalog<CareerRankDefinition> ranks = Build(RanksPath, row => new CareerRankDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetInt("rank"),
				row.GetInt("xpRequired"),
				row.GetLong("payMinorPerHour"),
				row.GetInt("minPcRating"),
				OptionalId(row, "requiredCourseId"),
				row.GetInt("minKarma"),
				row.GetInt("tournamentWinsRequired")));

			ContentCatalog<GigDefinition> gigs = Build(GigsPath, row => new GigDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetInt("durationMinutes"),
				row.GetLong("rewardMinor"),
				row.GetInt("rewardXp"),
				row.GetInt("energyCost"),
				Id(row, "requiredRankId"),
				row.GetInt("minPcRating"),
				OptionalId(row, "requiredSoftwareId")));

			ContentCatalog<PcEquipmentDefinition> equipment = Build(EquipmentPath, row => new PcEquipmentDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				EquipmentSlot(row.GetString("slot")),
				row.GetInt("tier"),
				row.GetLong("priceMinor"),
				row.GetDecimal("ratingPoints")));
			ContentCatalog<SoftwareDefinition> software = Build(SoftwarePath, row => new SoftwareDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				SoftwareCategoryValue(row.GetString("category")),
				row.GetLong("priceMinor")));
			ContentCatalog<EducationDefinition> education = Build(EducationPath, row => new EducationDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetInt("level"),
				row.GetLong("costMinor"),
				row.GetInt("durationMinutes"),
				row.GetInt("rewardXp"),
				OptionalId(row, "prerequisiteId"),
				row.GetBool("isStarting")));
			ContentCatalog<CourseDefinition> courses = Build(CoursesPath, row => new CourseDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetLong("costMinor"),
				row.GetInt("durationMinutes"),
				row.GetInt("rewardXp"),
				OptionalId(row, "prerequisiteCourseId"),
				row.GetInt("blockMinutes")));
			ContentCatalog<QuizQuestionDefinition> quizQuestions = Build(QuizQuestionsPath, row => new QuizQuestionDefinition(
				Id(row, "id"),
				row.GetInt("difficulty"),
				Id(row, "questionKey"),
				Id(row, "optionAKey"),
				Id(row, "optionBKey"),
				Id(row, "optionCKey"),
				row.GetInt("correctIndex"),
				Id(row, "explanationKey")));
			ContentCatalog<TournamentDefinition> tournaments = Build(TournamentsPath, row => new TournamentDefinition(
				Id(row, "id"),
				row.GetString("nameKey"),
				row.GetInt("difficulty"),
				row.GetLong("requiredXp"),
				row.GetLong("rewardMinor"),
				row.GetInt("rewardXp"),
				row.GetInt("questionCount"),
				row.GetInt("passCount"),
				row.GetInt("cooldownDays")));
			ContentCatalog<PcPresetDefinition> presets = DefinitionJson.ReadPcPresets(PresetsPath, _readText(PresetsPath));

			try
			{
				return new ClassicCatalog(actions, food, rest, ranks, gigs, equipment, presets, software, education, courses, quizQuestions, tournaments);
			}
			catch (ArgumentException exception)
			{
				throw new CatalogImportException("Classic catalog", 0, exception.Message, exception);
			}
		}

		private ContentCatalog<T> Build<T>(string path, Func<CatalogRow, T> map) where T : IContentDefinition
		{
			CatalogTable table = CatalogTable.Parse(path, _readText(path));
			List<T> items = new List<T>();

			foreach (CatalogRow row in table.Rows)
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

		private static ContentId Id(CatalogRow row, string column)
		{
			return ContentId.Create(row.GetString(column));
		}

		private static ContentId? OptionalId(CatalogRow row, string column)
		{
			string value = row.GetOptionalString(column);

			if (value == null)
			{
				return null;
			}

			return ContentId.Create(value);
		}

		private static PcEquipmentSlot EquipmentSlot(string value)
		{
			switch (value)
			{
				case "cpu": return PcEquipmentSlot.Cpu;
				case "gpu": return PcEquipmentSlot.Gpu;
				case "ram": return PcEquipmentSlot.Ram;
				case "ssd": return PcEquipmentSlot.Ssd;
				case "monitor": return PcEquipmentSlot.Monitor;
				case "internet": return PcEquipmentSlot.Internet;
				default: throw new ArgumentException("Unknown PC equipment slot '" + value + "'", nameof(value));
			}
		}

		private static SoftwareCategory SoftwareCategoryValue(string value)
		{
			switch (value)
			{
				case "ide": return SoftwareCategory.Ide;
				case "editor": return SoftwareCategory.Editor;
				case "testing": return SoftwareCategory.Testing;
				case "graphics": return SoftwareCategory.Graphics;
				case "server": return SoftwareCategory.Server;
				default: throw new ArgumentException("Unknown software category '" + value + "'", nameof(value));
			}
		}
	}
}
