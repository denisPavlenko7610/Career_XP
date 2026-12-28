using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class WorldTimelineTests
	{
		private const int CheckedDays = 200;

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static WorldCatalog LoadWorld()
		{
			return new WorldCatalogLoader(Read).Load();
		}

		private static long Minute(int day)
		{
			return (long)day * GameCalendar.MinutesPerDay;
		}

		private static string Describe(WorldTimeline timeline, int day)
		{
			long minute = Minute(day);
			StringBuilder text = new StringBuilder();

			foreach (WorldNews news in timeline.GetNews(minute))
			{
				text.Append(news.Day).Append(news.Definition.Id.Value).Append(';');
			}

			foreach (WorldVacancyDefinition vacancy in timeline.GetVacancies(minute))
			{
				text.Append(vacancy.Id.Value).Append(';');
			}

			if (timeline.TryGetChoice(minute, out WorldChoiceDefinition choice, out Guid operationId))
			{
				text.Append(choice.Id.Value).Append(operationId);
			}

			return text.ToString();
		}

		[Test]
		public void Timeline_SameSeedRebuiltOnAnyDay_GivesTheSameWorld()
		{
			WorldCatalog catalog = LoadWorld();
			WorldTimeline continuous = new WorldTimeline(catalog, 42);

			for (int day = 0; day < CheckedDays; day++)
			{
				string expected = Describe(continuous, day);

				if (day % 17 == 0)
				{
					Assert.AreEqual(expected, Describe(new WorldTimeline(catalog, 42), day), "day " + day);
				}
			}

			Assert.AreEqual(Describe(new WorldTimeline(catalog, 42), 10), Describe(continuous, 10), "Earlier days stay unchanged");
			Assert.AreNotEqual(Describe(continuous, 60), Describe(new WorldTimeline(catalog, 43), 60), "Another seed changes the world");
		}

		[Test]
		public void Timeline_OneDayIsHalfAYear_AndMilestonesArriveOnTheirDate()
		{
			WorldCatalog catalog = LoadWorld();
			WorldTimeline timeline = new WorldTimeline(catalog, 1);

			Assert.AreEqual(1970, timeline.GetYear(0));
			Assert.AreEqual(1970, timeline.GetYear(Minute(2) - 1));
			Assert.AreEqual(1971, timeline.GetYear(Minute(2)));
			Assert.AreEqual(2025, timeline.GetYear(Minute(110)));

			Dictionary<ContentId, WorldNews> published = new Dictionary<ContentId, WorldNews>();

			foreach (WorldNews news in timeline.GetNews(Minute(CheckedDays)))
			{
				published[news.Definition.Id] = news;
			}

			foreach (WorldEventDefinition milestone in catalog.Milestones.All)
			{
				Assert.IsTrue(published.TryGetValue(milestone.Id, out WorldNews news), milestone.Id.Value);
				Assert.AreEqual(milestone.FromYear, news.Year, milestone.Id.Value);
				Assert.AreEqual((milestone.FromYear - 1970) * 2 + milestone.Half - 1, news.Day, milestone.Id.Value);
			}
		}

		[Test]
		public void Timeline_IncidentsRespectYearsAndCooldown()
		{
			WorldCatalog catalog = LoadWorld();

			for (long seed = 1; seed <= 10; seed++)
			{
				Dictionary<ContentId, int> lastDays = new Dictionary<ContentId, int>();

				foreach (WorldNews news in new WorldTimeline(catalog, seed).GetNews(Minute(CheckedDays)))
				{
					if (!catalog.Incidents.TryGet(news.Definition.Id, out WorldEventDefinition incident))
					{
						continue;
					}

					Assert.That(news.Year, Is.InRange(incident.FromYear, incident.ToYear), incident.Id.Value);

					if (lastDays.TryGetValue(incident.Id, out int lastDay))
					{
						Assert.GreaterOrEqual(news.Day - lastDay, incident.CooldownDays, incident.Id.Value);
					}

					lastDays[incident.Id] = news.Day;
				}
			}
		}

		[Test]
		public void Timeline_DemandStaysInRangeAndCloseToNeutralOnAverage()
		{
			WorldCatalog catalog = LoadWorld();
			long total = 0;
			int samples = 0;

			for (long seed = 1; seed <= 10; seed++)
			{
				WorldTimeline timeline = new WorldTimeline(catalog, seed);

				for (int day = 0; day < 110; day++)
				{
					foreach (WorldTopic topic in Enum.GetValues(typeof(WorldTopic)))
					{
						int demand = timeline.GetDemandBps(topic, Minute(day));
						Assert.That(demand, Is.InRange(WorldTimeline.MinimumDemandBps, WorldTimeline.MaximumDemandBps));
						total += demand;
						samples++;
					}
				}
			}

			long average = total / samples;
			TestContext.WriteLine("Average demand bps: " + average);
			Assert.That(average, Is.InRange(10000, 10800));
		}

		[Test]
		public void Timeline_VacanciesFitTheYearAndChangeEverySecondDay()
		{
			WorldTimeline timeline = new WorldTimeline(LoadWorld(), 7);

			for (int day = 0; day < CheckedDays; day += WorldTimeline.VacancySlotDays)
			{
				IReadOnlyList<WorldVacancyDefinition> vacancies = timeline.GetVacancies(Minute(day));
				Assert.AreEqual(WorldTimeline.VacanciesPerSlot, vacancies.Count, "day " + day);
				CollectionAssert.AreEqual(vacancies, timeline.GetVacancies(Minute(day + 1)));

				foreach (WorldVacancyDefinition vacancy in vacancies)
				{
					Assert.That(timeline.GetYear(Minute(day)), Is.InRange(vacancy.FromYear, vacancy.ToYear), vacancy.Id.Value);
				}
			}

			Assert.AreEqual(2, timeline.GetVacancyDaysLeft(0));
			Assert.AreEqual(1, timeline.GetVacancyDaysLeft(Minute(1)));
		}

		[Test]
		public void Timeline_ChoiceAppearsFromTheFourthDayInEveryWindow()
		{
			WorldTimeline timeline = new WorldTimeline(LoadWorld(), 7);
			HashSet<Guid> operations = new HashSet<Guid>();

			Assert.IsFalse(timeline.TryGetChoice(Minute(3) - 1, out _, out _));

			for (int day = WorldTimeline.ChoiceSlotDays; day < CheckedDays; day += WorldTimeline.ChoiceSlotDays)
			{
				Assert.IsTrue(timeline.TryGetChoice(Minute(day), out WorldChoiceDefinition choice, out Guid operationId), "day " + day);
				Assert.That(timeline.GetYear(Minute(day)), Is.InRange(choice.FromYear, choice.ToYear), choice.Id.Value);
				Assert.IsTrue(operations.Add(operationId), "Every window has its own operation");
			}
		}

		[Test]
		public void Catalog_EveryClassicGigHasAnEraFromTheStart()
		{
			ClassicCatalog classic = new ClassicCatalogLoader(Read).Load();
			WorldCatalog world = LoadWorld();
			WorldMarket market = new WorldMarket(new WorldTimeline(world, 1));

			foreach (GigDefinition gig in classic.Gigs.All)
			{
				Assert.IsNotNull(market.GetOffer(gig, 0).Topic, gig.Id.Value);
			}

			foreach (WorldGigEraDefinition era in world.GigEras.All)
			{
				Assert.IsTrue(classic.Gigs.TryGet(era.GigId, out _), era.Id.Value);
			}
		}

		[Test]
		public void Catalog_EveryPlayerTextExists()
		{
			WorldCatalog world = LoadWorld();
			HashSet<string> keys = new HashSet<string>();
			string uiPath = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Localization", "UIStrings.csv");

			foreach (string text in new[] { File.ReadAllText(uiPath, Encoding.UTF8), Read("Localization/Strings.csv") })
			{
				foreach (CatalogRow row in CatalogTable.Parse("strings", text, "key").Rows)
				{
					keys.Add(row.GetString("key"));
				}
			}

			List<string> required = new List<string>();

			foreach (WorldEventDefinition item in world.Milestones.All)
			{
				required.Add(item.TitleKey);
				required.Add(item.BodyKey);
			}

			foreach (WorldEventDefinition item in world.Incidents.All)
			{
				required.Add(item.TitleKey);
				required.Add(item.BodyKey);
			}

			foreach (WorldVacancyDefinition item in world.Vacancies.All)
			{
				required.Add(item.NameKey);
			}

			foreach (WorldGigEraDefinition item in world.GigEras.All)
			{
				required.Add(item.NameKey);
			}

			foreach (WorldChoiceDefinition item in world.Choices.All)
			{
				required.Add(item.TitleKey);
				required.Add(item.BodyKey);
				required.Add(item.GetOptionKey(0));
				required.Add(item.GetOptionKey(1));
			}

			foreach (WorldTopic topic in Enum.GetValues(typeof(WorldTopic)))
			{
				required.Add("world.topic." + topic.ToString().ToLowerInvariant());
			}

			foreach (WorldNewsKind kind in Enum.GetValues(typeof(WorldNewsKind)))
			{
				required.Add("world.kind." + kind.ToString().ToLowerInvariant());
			}

			required.RemoveAll(keys.Contains);
			CollectionAssert.IsEmpty(required);
		}

		[TestCase(WorldCatalogLoader.MilestonesPath, "world.milestone.floppy,technology", "world.milestone.floppy,weather")]
		[TestCase(WorldCatalogLoader.IncidentsPath, "11200", "20000")]
		[TestCase(WorldCatalogLoader.TimelinePath, "start_year", "first_year")]
		public void Loader_BrokenTable_NamesTheFile(string brokenPath, string find, string replace)
		{
			Assert.IsTrue(Read(brokenPath).Contains(find), find);
			WorldCatalogLoader loader = new WorldCatalogLoader(path => path == brokenPath ? Read(path).Replace(find, replace) : Read(path));

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());
			StringAssert.Contains(brokenPath, exception.Message);
		}
	}
}
