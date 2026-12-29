using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class WorldItemEraTests
	{
		private const int LastCheckedYear = 2070;

		private ClassicCatalog _classic;
		private WorldCatalog _world;
		private WorldMarket _market;

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static Dictionary<string, string> LoadTexts(string locale)
		{
			string uiPath = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Localization", "UIStrings.csv");
			Dictionary<string, string> texts = new Dictionary<string, string>();

			foreach (string text in new[] { File.ReadAllText(uiPath, Encoding.UTF8), Read("Localization/Strings.csv") })
			{
				foreach (CatalogRow row in CatalogTable.Parse("strings", text, "key", locale).Rows)
				{
					texts[row.GetString("key")] = row.GetString(locale);
				}
			}

			return texts;
		}

		private static GameState CreateState(ClassicCatalog catalog)
		{
			return GameState.StartNew(
				new StartingConfig(200000, 0, 0, 80, 85, 480, 50),
				new NeedsConfig(3),
				new GameCalendar(30),
				1,
				new PcEquipmentState(catalog.Equipment.All),
				new SoftwareState(catalog.Software),
				new CourseState(catalog.Courses));
		}

		private static T Find<T>(IEnumerable<T> items, Func<T, bool> matches)
		{
			foreach (T item in items)
			{
				if (matches(item))
				{
					return item;
				}
			}

			throw new AssertionException("No matching item");
		}

		[SetUp]
		public void LoadCatalogs()
		{
			_classic = new ClassicCatalogLoader(Read).Load();
			_world = new WorldCatalogLoader(Read).Load();
			_market = new WorldMarket(new WorldTimeline(_world, 1));
		}

		private long Minute(int year)
		{
			return (long)(year - _world.StartYear) * _world.DaysPerYear * GameCalendar.MinutesPerDay;
		}

		private List<List<IContentDefinition>> GetGroups()
		{
			List<List<IContentDefinition>> groups = new List<List<IContentDefinition>>();

			foreach (PcEquipmentSlot slot in Enum.GetValues(typeof(PcEquipmentSlot)))
			{
				List<IContentDefinition> items = new List<IContentDefinition>();

				foreach (PcEquipmentDefinition item in _classic.Equipment.All)
				{
					if (item.Slot == slot)
					{
						items.Add(item);
					}
				}

				groups.Add(items);
			}

			groups.Add(new List<IContentDefinition>(_classic.Presets.All));
			groups.Add(new List<IContentDefinition>(_classic.Software.All));
			groups.Add(new List<IContentDefinition>(_classic.Courses.All));
			groups.Add(new List<IContentDefinition>(_classic.Food.All));
			groups.Add(new List<IContentDefinition>(_classic.Rest.All));
			groups.Add(new List<IContentDefinition>(_classic.Businesses.All));
			groups.Add(new List<IContentDefinition>(_classic.Transports.All));
			groups.Add(new List<IContentDefinition>(_classic.Housing.All));

			return groups;
		}

		[Test]
		public void Catalog_EveryItemHasANameFromTheStartYear_AndEveryRowHasAnItem()
		{
			HashSet<ContentId> named = new HashSet<ContentId>();
			HashSet<ContentId> known = new HashSet<ContentId>();
			HashSet<string> periods = new HashSet<string>();

			foreach (WorldItemEraDefinition era in _world.ItemEras.All)
			{
				Assert.IsTrue(periods.Add(era.ItemId.Value + era.FromYear), era.Id.Value);

				if (era.FromYear == _world.StartYear)
				{
					named.Add(era.ItemId);
				}
			}

			foreach (List<IContentDefinition> group in GetGroups())
			{
				foreach (IContentDefinition item in group)
				{
					known.Add(item.Id);
				}
			}

			CollectionAssert.AreEquivalent(known, named);

			foreach (WorldItemEraDefinition era in _world.ItemEras.All)
			{
				Assert.IsTrue(known.Contains(era.ItemId), era.Id.Value);
			}
		}

		[Test]
		public void Catalog_EverySlotChangesAllTiersInTheSameYears()
		{
			Dictionary<ContentId, SortedSet<int>> years = new Dictionary<ContentId, SortedSet<int>>();

			foreach (WorldItemEraDefinition era in _world.ItemEras.All)
			{
				if (!years.TryGetValue(era.ItemId, out SortedSet<int> itemYears))
				{
					itemYears = new SortedSet<int>();
					years.Add(era.ItemId, itemYears);
				}

				itemYears.Add(era.FromYear);
			}

			Dictionary<PcEquipmentSlot, SortedSet<int>> slots = new Dictionary<PcEquipmentSlot, SortedSet<int>>();

			foreach (PcEquipmentDefinition item in _classic.Equipment.All)
			{
				if (!slots.TryGetValue(item.Slot, out SortedSet<int> expected))
				{
					slots.Add(item.Slot, years[item.Id]);

					continue;
				}

				CollectionAssert.AreEqual(expected, years[item.Id], item.Id.Value);
			}
		}

		[TestCase("en")]
		[TestCase("uk")]
		[TestCase("ru")]
		public void Names_InEveryYear_ExistAndDifferInsideAGroup(string locale)
		{
			Dictionary<string, string> texts = LoadTexts(locale);
			List<List<IContentDefinition>> groups = GetGroups();

			for (int year = _world.StartYear; year <= LastCheckedYear; year++)
			{
				foreach (List<IContentDefinition> group in groups)
				{
					HashSet<string> names = new HashSet<string>();

					foreach (IContentDefinition item in group)
					{
						string key = _market.GetItemNameKey(item.Id, null, Minute(year));
						Assert.IsTrue(texts.TryGetValue(key, out string name), key);
						Assert.IsFalse(string.IsNullOrWhiteSpace(name), key);
						Assert.IsTrue(names.Add(name), year + " repeats '" + name + "'");
					}
				}
			}
		}

		[TestCase(1970, "SSD|solid-state|hard drive|floppy|LCD|CRT|internet|GPU|graphics card|\\bGB\\b|\\bMB\\b|\\bPC\\b|C\\+\\+|C#|C language|Python|JavaScript|SQL|Pascal|\\bAI\\b|cloud|\\bIDE\\b")]
		[TestCase(1985, "SSD|solid-state|LCD|internet|GPU|graphics card|\\bGB\\b|core memory|punched|C\\+\\+|C#|Python|JavaScript|web|\\bAI\\b|cloud|\\bIDE\\b")]
		[TestCase(2000, "SSD|solid-state|LCD|core memory|punched|floppy|cassette|baud|C#|COBOL|Pascal|\\bAI\\b|cloud|quad|holographic")]
		[TestCase(2020, "core memory|punched|floppy|cassette|baud|dial-up|CRT|COBOL|Pascal|\\bBASIC\\b|\\bMB\\b|quantum|holographic|neuromorphic|orbital")]
		[TestCase(2040, "core memory|punched|floppy|cassette|baud|dial-up|CRT|LCD|hard drive|COBOL|Pascal|\\bBASIC\\b|C#|C\\+\\+|JavaScript|\\bMB\\b|cloud")]
		public void Names_InACheckedYear_HaveNothingFromAnotherTime(int year, string foreign)
		{
			Dictionary<string, string> texts = LoadTexts("en");

			foreach (List<IContentDefinition> group in GetGroups())
			{
				foreach (IContentDefinition item in group)
				{
					string name = texts[_market.GetItemNameKey(item.Id, null, Minute(year))];
					Assert.IsFalse(Regex.IsMatch(name, foreign, RegexOptions.IgnoreCase), year + ": " + name);
				}
			}
		}

		[Test]
		public void Market_NameChangesExactlyOnItsYear_AndUnknownItemKeepsItsOwn()
		{
			ContentId course = ContentId.Create("classic.course.csharp");

			Assert.AreNotEqual("classic.course.csharp.name", _market.GetItemNameKey(course, null, Minute(2002) - 1));
			Assert.AreEqual("classic.course.csharp.name", _market.GetItemNameKey(course, null, Minute(2002)));
			Assert.AreEqual("own.name", _market.GetItemNameKey(ContentId.Create("classic.missing"), "own.name", 0));
		}

		[Test]
		public void Projections_WithAWorld_ChangeOnlyNames()
		{
			GameState state = CreateState(_classic);
			PcEquipmentProjection plain = new PcEquipmentProjectionQueryService(state, _classic.Equipment, _classic.Presets).GetProjection();
			PcEquipmentProjection dated = new PcEquipmentProjectionQueryService(
				state,
				_classic.Equipment,
				_classic.Presets,
				_market).GetProjection();

			Assert.AreEqual(plain.CurrentRating, dated.CurrentRating);
			Assert.AreEqual("world.item.preset_1_1970.name", dated.Presets[0].NameKey);

			for (int slot = 0; slot < plain.Slots.Count; slot++)
			{
				for (int index = 0; index < plain.Slots[slot].Items.Count; index++)
				{
					PcEquipmentItemProjection expected = plain.Slots[slot].Items[index];
					PcEquipmentItemProjection actual = dated.Slots[slot].Items[index];
					Assert.AreEqual(_classic.Equipment.Get(expected.Id).NameKey, expected.NameKey, "No world keeps the catalog name");
					Assert.AreEqual(_market.GetItemNameKey(expected.Id, null, 0), actual.NameKey);
					Assert.AreEqual(expected.Id, actual.Id);
					Assert.AreEqual(expected.PriceMinor, actual.PriceMinor);
					Assert.AreEqual(expected.ItemRatingPoints, actual.ItemRatingPoints);
					Assert.AreEqual(expected.CanPurchase, actual.CanPurchase);
				}
			}
		}

		[Test]
		public void Projections_CourseAndSoftwareReferences_UseTheSameNameAsTheShop()
		{
			GameState state = CreateState(_classic);
			LearningProjection learning = new LearningProjectionQueryService(
				state,
				_classic.Education,
				_classic.Courses,
				_classic.Ranks,
				_market).GetProjection();
			CareerWorkProjection work = new CareerWorkProjectionQueryService(
				state,
				_classic.Ranks,
				_classic.Gigs,
				_classic.Transports,
				_market).GetProjection();
			SoftwareProjection software = new SoftwareProjectionQueryService(state, _classic.Software, work, _market).GetProjection();

			foreach (LearningCourseProjection course in learning.Courses)
			{
				ContentId? prerequisite = _classic.Courses.Get(course.Id).PrerequisiteCourseId;
				Assert.AreEqual(_market.GetItemNameKey(course.Id, null, 0), course.NameKey);

				if (prerequisite.HasValue)
				{
					Assert.AreEqual(Find(learning.Courses, item => item.Id == prerequisite.Value).NameKey, course.PrerequisiteNameKey);
				}
			}

			foreach (CareerRankProjection rank in work.Ranks)
			{
				if (rank.RequiredCourseId.HasValue)
				{
					Assert.AreEqual(Find(learning.Courses, item => item.Id == rank.RequiredCourseId.Value).NameKey, rank.RequiredCourseNameKey);
				}
			}

			foreach (CareerGigProjection gig in work.Gigs)
			{
				if (gig.RequiredSoftwareId.HasValue)
				{
					Assert.AreEqual(Find(software.Licenses, item => item.Id == gig.RequiredSoftwareId.Value).NameKey, gig.RequiredSoftwareNameKey);
				}
			}
		}

		[Test]
		public void Projections_LifeAndCity_UseTheNameOfTheYearWithoutChangingPrices()
		{
			GameState state = CreateState(_classic);
			FoodRestProjection food = new FoodRestProjectionQueryService(state, _classic, _market).GetProjection();
			FoodRestProjection plainFood = new FoodRestProjectionQueryService(state, _classic).GetProjection();
			BusinessProjection business = new BusinessProjectionQueryService(
				state,
				_classic.Businesses,
				_classic.Ranks,
				_market).GetProjection();
			PropertyProjection property = new PropertyProjectionQueryService(
				state,
				_classic.Housing,
				_classic.Transports,
				_market).GetProjection();

			for (int index = 0; index < food.Food.Count; index++)
			{
				Assert.AreEqual(_market.GetItemNameKey(food.Food[index].Id, null, 0), food.Food[index].NameKey);
				Assert.AreEqual(plainFood.Food[index].CostMinor, food.Food[index].CostMinor);
			}

			foreach (BusinessOptionProjection option in business.Businesses)
			{
				Assert.AreEqual(_market.GetItemNameKey(option.Definition.Id, null, 0), option.NameKey);
			}

			foreach (HousingOptionProjection option in property.Housing)
			{
				Assert.AreEqual(_market.GetItemNameKey(option.Definition.Id, null, 0), option.NameKey);
			}

			foreach (TransportOptionProjection option in property.Transport)
			{
				Assert.AreEqual(_market.GetItemNameKey(option.Definition.Id, null, 0), option.NameKey);
			}
		}

		[Test]
		public void Journal_OldPurchase_KeepsTheNameOfItsYearAndTheSaveStaysNeutral()
		{
			GameState state = CreateState(_classic);
			ContentId course = ContentId.Create("classic.course.cpp");
			CommandResult result = new CoursePurchaseCommandHandler(state, _classic.Courses).Handle(
				new CoursePurchaseCommand(course, Guid.NewGuid()));
			Assert.IsTrue(result.Succeeded);
			state.Clock.Advance(Minute(2000) - state.Clock.TotalMinutes);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 1, 1));
				Assert.IsTrue(new GameSessionProjectionQueryService(session, () => _classic, () => _market).TryGetProjection(
					out GameSessionProjection dated));
				Assert.IsTrue(new GameSessionProjectionQueryService(session, _classic).TryGetProjection(out GameSessionProjection plain));
				FinancialTransactionSnapshot datedEntry = dated.Snapshot.FinancialJournal.Entries[0];
				FinancialTransactionSnapshot plainEntry = plain.Snapshot.FinancialJournal.Entries[0];

				Assert.AreEqual("world.item.course_cpp_1970.name", datedEntry.SourceKey);
				Assert.AreEqual("classic.course.cpp.name", plainEntry.SourceKey);
				Assert.AreEqual("classic.course.cpp.name", state.FinancialJournal.Capture().Entries[0].SourceKey);
				Assert.AreEqual(plainEntry.AmountCents, datedEntry.AmountCents);
				Assert.AreEqual(plainEntry.OperationId, datedEntry.OperationId);
			}
		}
	}
}