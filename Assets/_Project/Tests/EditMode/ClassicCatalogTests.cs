using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Localization;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ClassicCatalogTests
	{
		private sealed class InvalidDefinition : IContentDefinition
		{
			public ContentId Id
			{
				get { return default; }
			}
		}

		private const string ActionsHeader = "id,nameKey,durationMinutes,costMinor,rewardMinor,minimumEnergy,minimumSatiety,maximumSatiety,rewardXp,energyDelta,satietyDelta,cooldownMinutes,handlerId,targetPcRating,karmaDelta,requiresTravel\n";
		private const string FoodHeader = "id,nameKey,priceMinor,durationMinutes,satietyGain\n";
		private const string RestHeader = "id,nameKey,priceMinor,durationMinutes,energyGain\n";
		private const string RanksHeader = "id,nameKey,rank,xpRequired,payMinorPerHour,minPcRating,requiredCourseId,minKarma,tournamentWinsRequired\n";
		private const string GigsHeader = "id,nameKey,durationMinutes,rewardMinor,rewardXp,energyCost,requiredRankId,minPcRating,requiredSoftwareId,requiresTravel\n";
		private const string EquipmentHeader = "id,nameKey,slot,tier,priceMinor,ratingPoints\n";
		private const string SoftwareHeader = "id,nameKey,category,priceMinor\n";
		private const string EducationHeader = "id,nameKey,level,costMinor,durationMinutes,rewardXp,prerequisiteId,isStarting\n";
		private const string TransportHeader = "id,nameKey,priceMinor,travelTimeReductionBps,resaleBps,maintenanceMinorMonthly\n";
		private const string BusinessHeader = "id,nameKey,setupCostMinor,grossPerMinuteMinor,upkeepPerMinuteMinor,requiredRankId,maxLevel,upgradeBaseCostMinor,incomeGrowthBpsPerLevel,maxNetReturnBps\n";
		private const string BusinessData = BusinessHeader
			+ "classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.01,5,10000,1000,700\n"
			+ "classic.business.02,classic.business.02.name,300000,24000,9000,classic.rank.01,5,30000,1000,700\n"
			+ "classic.business.03,classic.business.03.name,800000,64000,24000,classic.rank.01,5,80000,1000,700\n"
			+ "classic.business.04,classic.business.04.name,1500000,120000,45000,classic.rank.01,5,150000,1000,700\n"
			+ "classic.business.05,classic.business.05.name,3000000,240000,90000,classic.rank.01,5,300000,1000,700\n"
			+ "classic.business.06,classic.business.06.name,6000000,480000,180000,classic.rank.01,5,600000,1000,700\n"
			+ "classic.business.07,classic.business.07.name,12000000,960000,360000,classic.rank.01,5,1200000,1000,700\n"
			+ "classic.business.08,classic.business.08.name,25000000,2000000,750000,classic.rank.01,5,2500000,1000,700\n"
			+ "classic.business.09,classic.business.09.name,50000000,4000000,1500000,classic.rank.01,5,5000000,1000,700\n";
		private const string EducationData = EducationHeader
			+ "classic.education.1,classic.education.1.name,1,0,0,0,,true\n"
			+ "classic.education.2,classic.education.2.name,2,30000,2400,500,classic.education.1,false\n"
			+ "classic.education.3,classic.education.3.name,3,120000,7200,1600,classic.education.2,false\n"
			+ "classic.education.4,classic.education.4.name,4,300000,9600,2800,classic.education.3,false\n";

		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		private static ClassicCatalogLoader Loader(
			string actions = null,
			string food = null,
			string rest = null,
			string housing = null,
			string ranks = null,
			string gigs = null,
			string equipment = null,
			string presets = null,
			string software = null,
			string education = null,
			string courses = null,
			string quizQuestions = null,
			string tournaments = null,
			string transports = null,
			string businesses = null,
			string balance = null)
		{
			string a = actions ?? ActionsHeader + "classic.action.study,k,60,0,0,0,0,,12,-5,0,0,always,,0,false\n";
			string f = food ?? FoodHeader + "classic.food.1,k,500,30,35\n";
			string r = rest ?? RestHeader + "classic.rest.1,k,0,120,25\n";
			string h = housing ?? ReadGameDataHousing();
			string k = ranks ?? RanksHeader + "classic.rank.01,k,1,0,800,10,,-100,0\n";
			string g = gigs ?? GigsHeader + "classic.gig.01,k,60,1200,10,8,classic.rank.01,10,,false\n";
			string e = equipment ?? ReadGameDataEquipment();
			string gd = ReadGameDataGoods();
			string p = presets ?? ReadGameDataPresets();
			string s = software ?? SoftwareHeader;
			string ed = education ?? ReadGameDataEducation();
			string c = courses ?? ReadGameDataCourses();
			string q = quizQuestions ?? ReadGameDataQuizQuestions();
			string t = tournaments ?? ReadGameDataTournaments();
			string tr = transports ?? ReadGameDataTransports();
			string b = businesses ?? BusinessData;
			string bl = balance ?? ReadGameDataBalance();

			return new ClassicCatalogLoader(path =>
			{
				switch (path)
				{
					case ClassicCatalogLoader.ActionsPath: return a;
					case ClassicCatalogLoader.FoodPath: return f;
					case ClassicCatalogLoader.RestPath: return r;
					case ClassicCatalogLoader.HousingPath: return h;
					case ClassicCatalogLoader.TransportPath: return tr;
					case ClassicCatalogLoader.RanksPath: return k;
					case ClassicCatalogLoader.GigsPath: return g;
					case ClassicCatalogLoader.EquipmentPath: return e;
					case ClassicCatalogLoader.SoftwarePath: return s;
					case ClassicCatalogLoader.GoodsPath: return gd;
					case ClassicCatalogLoader.EducationPath: return ed;
					case ClassicCatalogLoader.CoursesPath: return c;
					case ClassicCatalogLoader.QuizQuestionsPath: return q;
					case ClassicCatalogLoader.TournamentsPath: return t;
					case ClassicCatalogLoader.BusinessesPath: return b;
					case ClassicCatalogLoader.PresetsPath: return p;
					case StartingConfigLoader.BalancePath: return bl;
				}

				throw new InvalidOperationException(path);
			});
		}

		private static ClassicCatalog CreateCatalogWithNullArgument(int nullArgumentIndex)
		{
			ClassicCatalog catalog = Loader().Load();

			return new ClassicCatalog(
				nullArgumentIndex == 0 ? null : catalog.Actions,
				nullArgumentIndex == 1 ? null : catalog.Food,
				nullArgumentIndex == 2 ? null : catalog.Rest,
				nullArgumentIndex == 3 ? null : catalog.Housing,
				nullArgumentIndex == 4 ? null : catalog.Ranks,
				nullArgumentIndex == 5 ? null : catalog.Gigs,
				nullArgumentIndex == 6 ? null : catalog.Equipment,
				nullArgumentIndex == 7 ? null : catalog.Presets,
				nullArgumentIndex == 8 ? null : catalog.Software,
				nullArgumentIndex == 9 ? null : catalog.Education,
				nullArgumentIndex == 10 ? null : catalog.Courses,
				nullArgumentIndex == 11 ? null : catalog.QuizQuestions,
				nullArgumentIndex == 12 ? null : catalog.Tournaments,
				nullArgumentIndex == 13 ? null : catalog.Transports,
				nullArgumentIndex == 14 ? null : catalog.Businesses,
				nullArgumentIndex == 15 ? null : catalog.CorporationRequirements);
		}

		private static string ReadGameDataEquipment()
		{
			string path = ClassicCatalogLoader.EquipmentPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataGoods()
		{
			string path = ClassicCatalogLoader.GoodsPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataBalance()
		{
			string path = StartingConfigLoader.BalancePath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataHousing()
		{
			string path = ClassicCatalogLoader.HousingPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataTransports()
		{
			string path = ClassicCatalogLoader.TransportPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataPresets()
		{
			string path = ClassicCatalogLoader.PresetsPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataEducation()
		{
			string path = ClassicCatalogLoader.EducationPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataCourses()
		{
			string path = ClassicCatalogLoader.CoursesPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataQuizQuestions()
		{
			string path = ClassicCatalogLoader.QuizQuestionsPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string ReadGameDataTournaments()
		{
			string path = ClassicCatalogLoader.TournamentsPath.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8);
		}

		private static string EquipmentWithTierCount(int tierCount)
		{
			string[] slotIds = { "cpu", "gpu", "ram", "ssd", "monitor", "internet" };
			StringBuilder csv = new StringBuilder(EquipmentHeader);

			foreach (string slotId in slotIds)
			{
				for (int tier = 1; tier <= tierCount; tier++)
				{
					long priceMinor = tier == 1 ? 0L : tier * 1000L;
					csv.Append("classic.pc.").Append(slotId).Append('.').Append(tier)
						.Append(",classic.pc.").Append(slotId).Append('.').Append(tier).Append(".name,")
						.Append(slotId).Append(',').Append(tier).Append(',').Append(priceMinor).Append(',').Append(tier).Append('\n');
				}
			}

			return csv.ToString();
		}

		private static string PresetsForEquipmentTierCount(int tierCount)
		{
			PcEquipmentSlot[] slots =
			{
				PcEquipmentSlot.Cpu,
				PcEquipmentSlot.Gpu,
				PcEquipmentSlot.Ram,
				PcEquipmentSlot.Ssd,
				PcEquipmentSlot.Monitor,
				PcEquipmentSlot.Internet
			};
			List<PcPresetDefinition> presets = new List<PcPresetDefinition>();

			for (int tier = 1; tier <= tierCount; tier++)
			{
				List<ContentId> equipmentIds = new List<ContentId>();

				foreach (PcEquipmentSlot slot in slots)
				{
					string slotId = slot.ToString().ToLowerInvariant();
					equipmentIds.Add(ContentId.Create("classic.pc." + slotId + "." + tier));
				}

				long expectedPriceMinor = tier == 1 ? 0L : tier * 6000L;
				int expectedRating = tier * slots.Length;
				presets.Add(new PcPresetDefinition(
					ContentId.Create("classic.preset." + tier),
					"classic.preset." + tier + ".name",
					tier,
					expectedPriceMinor,
					expectedRating,
					equipmentIds));
			}

			return DefinitionJson.WritePcPresets(new ContentCatalog<PcPresetDefinition>(presets));
		}

		[TestCase(0, "actions")]
		[TestCase(1, "food")]
		[TestCase(2, "rest")]
		[TestCase(3, "housing")]
		[TestCase(4, "ranks")]
		[TestCase(5, "gigs")]
		[TestCase(6, "equipment")]
		[TestCase(7, "presets")]
		[TestCase(8, "software")]
		[TestCase(9, "education")]
		[TestCase(10, "courses")]
		[TestCase(11, "quizQuestions")]
		[TestCase(12, "tournaments")]
		[TestCase(13, "transports")]
		[TestCase(14, "businesses")]
		[TestCase(15, "corporationRequirements")]
		public void ClassicCatalog_NullConstructorArgument_ThrowsArgumentNullException(int nullArgumentIndex, string expectedParameterName)
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => CreateCatalogWithNullArgument(nullArgumentIndex));

			Assert.AreEqual(expectedParameterName, exception.ParamName);
		}

		[Test]
		public void ClassicCatalogLoader_NullReadText_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => new ClassicCatalogLoader(null));

			Assert.AreEqual("readText", exception.ParamName);
		}

		[Test]
		public void Load_RealGameData_BuildsAllCatalogsWithManifestCounts()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));

			ClassicCatalog catalog = loader.Load();

			Assert.AreEqual(36, catalog.Actions.Count);
			Assert.AreEqual(14, catalog.Food.Count);
			Assert.AreEqual(12, catalog.Rest.Count);
			Assert.AreEqual(10, catalog.Ranks.Count);
			Assert.AreEqual(30, catalog.Gigs.Count);
			Assert.AreEqual(30, catalog.Equipment.Count);
			Assert.AreEqual(5, catalog.Presets.Count);
			Assert.AreEqual(15, catalog.Courses.Count);
			Assert.AreEqual(8, catalog.Software.Count);
			Assert.AreEqual(48, catalog.Goods.Count);
			Assert.AreEqual(30, catalog.QuizQuestions.Count);
			Assert.AreEqual(3, catalog.Tournaments.Count);
		}

		[Test]
		public void Load_CorporationRequirements_ReadsConfiguredBalanceThresholds()
		{
			ClassicCatalog catalog = Loader().Load();

			Assert.AreEqual(3, catalog.CorporationRequirements.MinimumBusinessCount);
			Assert.AreEqual(100000000, catalog.CorporationRequirements.MinimumCapitalMinor);
		}

		[Test]
		public void Load_InvalidCorporationRequirements_ReportsBalanceRow()
		{
			string balance = ReadGameDataBalance().Replace(
				"corporationMinBusinesses,3,count",
				"corporationMinBusinesses,0,count");
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Loader(balance: balance).Load());

			Assert.AreEqual(StartingConfigLoader.BalancePath, exception.Table);
			Assert.AreEqual(19, exception.Line);
			StringAssert.Contains("minimumBusinessCount", exception.Message);
		}

		[Test]
		public void Load_RealGameData_FoodCatalogMatchesInitialBalance()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] foodIds = { "classic.food.1", "classic.food.2", "classic.food.3", "classic.food.4", "classic.food.5", "classic.food.6", "classic.food.7", "classic.food.8" };
			long[] expectedPrices = { 500, 200, 400, 300, 600, 700, 1200, 2500 };
			int[] expectedDurations = { 30, 15, 30, 20, 20, 30, 45, 60 };
			int[] expectedSatietyGains = { 35, 18, 30, 25, 40, 42, 65, 90 };
			long minimumPriceMinor = long.MaxValue;

			Assert.AreEqual(14, catalog.Food.Count);

			for (int index = 0; index < foodIds.Length; index++)
			{
				FoodDefinition food = catalog.Food.Get(ContentId.Create(foodIds[index]));

				Assert.AreEqual(expectedPrices[index], food.PriceMinor, foodIds[index] + " price");
				Assert.AreEqual(expectedDurations[index], food.DurationMinutes, foodIds[index] + " duration");
				Assert.AreEqual(expectedSatietyGains[index], food.SatietyGain, foodIds[index] + " satiety");
				Assert.Greater(food.PriceMinor, 0L, foodIds[index] + " price must be positive");
				Assert.Greater(food.DurationMinutes, 0, foodIds[index] + " duration must be positive");
				Assert.Greater(food.SatietyGain, 0, foodIds[index] + " satiety must be positive");

				if (food.PriceMinor < minimumPriceMinor)
				{
					minimumPriceMinor = food.PriceMinor;
				}
			}

			Assert.AreEqual(200L, minimumPriceMinor);
			Assert.LessOrEqual(minimumPriceMinor, 2000L);
		}

		[Test]
		public void Load_RealGameData_RestCatalogMatchesInitialBalance()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] restIds = { "classic.rest.1", "classic.rest.2", "classic.rest.3", "classic.rest.4", "classic.rest.5", "classic.rest.6" };
			long[] expectedPricesMinor = { 0, 0, 300, 0, 1000, 0 };
			int[] expectedDurations = { 120, 480, 60, 60, 120, 60 };
			int[] expectedEnergyGains = { 25, 85, 12, 15, 35, 10 };

			Assert.AreEqual(12, catalog.Rest.Count);

			for (int index = 0; index < restIds.Length; index++)
			{
				RestDefinition rest = catalog.Rest.Get(ContentId.Create(restIds[index]));
				ActionDefinition action = catalog.Actions.Get(rest.Id);

				Assert.AreEqual(expectedPricesMinor[index], rest.PriceMinor, restIds[index] + " price");
				Assert.AreEqual(expectedDurations[index], rest.DurationMinutes, restIds[index] + " duration");
				Assert.AreEqual(expectedEnergyGains[index], rest.EnergyGain, restIds[index] + " energy gain");
				Assert.AreEqual(rest.PriceMinor, action.CostMinor, restIds[index] + " action cost");
				Assert.AreEqual(rest.DurationMinutes, action.DurationMinutes, restIds[index] + " action duration");
				Assert.AreEqual(rest.EnergyGain, action.EnergyDelta, restIds[index] + " action energy gain");
				Assert.AreEqual(0, action.Requirements.MinimumEnergy, restIds[index] + " minimum energy");
				Assert.AreEqual(0, action.Requirements.MinimumSatiety, restIds[index] + " minimum satiety");
				Assert.AreEqual("always", action.HandlerId, restIds[index] + " handler");
				Assert.GreaterOrEqual(rest.PriceMinor, 0L, restIds[index] + " price must not be negative");
				Assert.Greater(rest.DurationMinutes, 0, restIds[index] + " duration must be positive");
				Assert.Greater(rest.EnergyGain, 0, restIds[index] + " energy gain must be positive");
			}
		}

		[Test]
		public void Load_RealGameData_HousingCatalogSeparatesRentAndPurchaseCosts()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] housingIds = { "classic.housing.01", "classic.housing.02", "classic.housing.03", "classic.housing.04", "classic.housing.05", "classic.housing.06", "classic.housing.07", "classic.housing.08", "classic.housing.09", "classic.housing.10" };
			HousingOwnershipType[] expectedOwnershipTypes =
			{
				HousingOwnershipType.Free,
				HousingOwnershipType.Rental,
				HousingOwnershipType.Rental,
				HousingOwnershipType.Rental,
				HousingOwnershipType.Rental,
				HousingOwnershipType.Purchase,
				HousingOwnershipType.Purchase,
				HousingOwnershipType.Purchase,
				HousingOwnershipType.Purchase,
				HousingOwnershipType.Purchase
			};
			long[] expectedPurchaseMinor = { 0, 0, 0, 0, 0, 3500000, 7500000, 15000000, 40000000, 100000000 };
			long[] expectedRentMinorMonthly = { 0, 10000, 25000, 45000, 85000, 0, 0, 0, 0, 0 };
			int[] expectedComfort = { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };
			int[] expectedResaleBps = { 0, 0, 0, 0, 0, 4000, 4000, 4000, 4000, 4000 };
			long[] expectedMaintenanceMinorMonthly = { 0, 0, 0, 0, 0, 17500, 37500, 75000, 200000, 500000 };

			Assert.AreEqual(10, catalog.Housing.Count);

			for (int index = 0; index < housingIds.Length; index++)
			{
				HousingDefinition housing = catalog.Housing.Get(ContentId.Create(housingIds[index]));

				Assert.AreEqual(housingIds[index] + ".name", housing.NameKey, housingIds[index] + " name key");
				Assert.AreEqual(expectedOwnershipTypes[index], housing.OwnershipType, housingIds[index] + " ownership type");
				Assert.AreEqual(expectedPurchaseMinor[index], housing.PurchaseMinor, housingIds[index] + " purchase cost");
				Assert.AreEqual(expectedRentMinorMonthly[index], housing.RentMinorMonthly, housingIds[index] + " monthly rent");
				Assert.AreEqual(expectedComfort[index], housing.Comfort, housingIds[index] + " comfort");
				Assert.AreEqual(expectedResaleBps[index], housing.ResaleBps, housingIds[index] + " resale coefficient");
				Assert.AreEqual(expectedMaintenanceMinorMonthly[index], housing.MaintenanceMinorMonthly, housingIds[index] + " monthly maintenance");
			}
		}

		[Test]
		public void Load_HousingWithUnknownOwnershipType_IsRefusedWithPathAndLine()
		{
			string housing = ReadGameDataHousing();
			string validRow = "classic.housing.02,classic.housing.02.name,rental,0,10000,20,0,0";
			string invalidRow = "classic.housing.02,classic.housing.02.name,lease,0,10000,20,0,0";
			ClassicCatalogLoader loader = Loader(housing: housing.Replace(validRow, invalidRow));

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			Assert.AreEqual(ClassicCatalogLoader.HousingPath, exception.Table);
			Assert.AreEqual(3, exception.Line);
			StringAssert.Contains("Unknown housing ownership type", exception.Message);
		}

		[Test]
		public void Load_HousingWithConflictingRentalCosts_IsRefused()
		{
			string housing = ReadGameDataHousing();
			string validRow = "classic.housing.02,classic.housing.02.name,rental,0,10000,20,0,0";
			string invalidRow = "classic.housing.02,classic.housing.02.name,rental,1,10000,20,0,0";
			ClassicCatalogLoader loader = Loader(housing: housing.Replace(validRow, invalidRow));

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			Assert.AreEqual(3, exception.Line);
			StringAssert.Contains("must be zero for rental housing", exception.Message);
		}

		[Test]
		public void Load_HousingCatalogWithNineOffers_IsRefused()
		{
			string housing = ReadGameDataHousing();
			string removedRow = "classic.housing.10,classic.housing.10.name,purchase,100000000,0,100,4000,500000";
			ClassicCatalogLoader loader = Loader(housing: housing.Replace(removedRow, string.Empty));

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			Assert.AreEqual("Classic catalog", exception.Table);
			StringAssert.Contains("exactly 10 offers", exception.Message);
		}

		[Test]
		public void Load_HousingCatalogWithoutFreeOption_IsRefused()
		{
			string housing = ReadGameDataHousing();
			string freeRow = "classic.housing.01,classic.housing.01.name,free,0,0,10,0,0";
			string rentalRow = "classic.housing.01,classic.housing.01.name,rental,0,100,10,0,0";
			ClassicCatalogLoader loader = Loader(housing: housing.Replace(freeRow, rentalRow));

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("must include exactly one free option", exception.Message);
		}

		[Test]
		public void HousingDefinition_ComfortBoundsAndOwnershipCosts_AreValidated()
		{
			HousingDefinition freeAtLowerBoundary = new HousingDefinition(ContentId.Create("classic.housing.lower"), "housing.lower.name", HousingOwnershipType.Free, 0, 0, 0);
			HousingDefinition purchaseAtUpperBoundary = new HousingDefinition(ContentId.Create("classic.housing.upper"), "housing.upper.name", HousingOwnershipType.Purchase, 1, 0, 100, 4000, 1);

			Assert.AreEqual(0, freeAtLowerBoundary.Comfort);
			Assert.AreEqual(100, purchaseAtUpperBoundary.Comfort);
			Assert.Throws<ArgumentException>(() => new HousingDefinition(ContentId.Create("classic.housing.low"), "housing.low.name", HousingOwnershipType.Free, 0, 0, -1));
			Assert.Throws<ArgumentException>(() => new HousingDefinition(ContentId.Create("classic.housing.high"), "housing.high.name", HousingOwnershipType.Free, 0, 0, 101));
			Assert.Throws<ArgumentException>(() => new HousingDefinition(ContentId.Create("classic.housing.rent"), "housing.rent.name", HousingOwnershipType.Rental, 0, 0, 50));
			Assert.Throws<ArgumentException>(() => new HousingDefinition(ContentId.Create("classic.housing.purchase"), "housing.purchase.name", HousingOwnershipType.Purchase, 0, 0, 50));
			Assert.Throws<ArgumentException>(() => new HousingDefinition(ContentId.Create("classic.housing.free"), "housing.free.name", HousingOwnershipType.Free, 1, 0, 50));
		}

		[Test]
		public void Load_RealGameData_EntertainmentActionsAreLocalizedAndOnlyAffectEnergy()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			CsvLocalizationProvider localization = new CsvLocalizationProvider(
				File.ReadAllText(Path.Combine(GameDataRoot, "Localization", "Strings.csv"), Encoding.UTF8));
			string[] actionIds = { "classic.rest.3", "classic.rest.4", "classic.rest.5", "classic.action.humor" };
			long[] expectedCosts = { 300, 0, 1000, 0 };
			int[] expectedDurations = { 60, 60, 120, 15 };
			int[] expectedEnergyDeltas = { 12, 15, 35, 5 };
			string[] locales = { "en", "uk", "ru" };

			for (int index = 0; index < actionIds.Length; index++)
			{
				ActionDefinition action = catalog.Actions.Get(ContentId.Create(actionIds[index]));

				Assert.AreEqual(actionIds[index] + ".name", action.NameKey, actionIds[index] + " name key");
				Assert.AreEqual(expectedCosts[index], action.CostMinor, actionIds[index] + " cost");
				Assert.AreEqual(expectedDurations[index], action.DurationMinutes, actionIds[index] + " duration");
				Assert.AreEqual(expectedEnergyDeltas[index], action.Effects.EnergyDelta, actionIds[index] + " energy");
				Assert.AreEqual(0, action.Effects.RewardXp, actionIds[index] + " XP reward");
				Assert.AreEqual(0, action.Effects.SatietyDelta, actionIds[index] + " satiety effect");
				Assert.AreEqual(0L, action.Effects.RewardMinor, actionIds[index] + " money reward");
				Assert.IsFalse(action.Effects.TargetPcRating.HasValue, actionIds[index] + " PC effect");
				Assert.AreEqual(0, action.Requirements.MinimumEnergy, actionIds[index] + " minimum energy");
				Assert.AreEqual(0, action.Requirements.MinimumSatiety, actionIds[index] + " minimum satiety");
				Assert.AreEqual("always", action.HandlerId, actionIds[index] + " handler");

				foreach (string locale in locales)
				{
					localization.SetLocaleAsync(locale);

					Assert.IsTrue(localization.TryGet(action.NameKey, null, out string text), action.NameKey + " missing " + locale);
					Assert.IsFalse(string.IsNullOrWhiteSpace(text), action.NameKey + " empty in " + locale);
				}
			}
		}

		[Test]
		public void Load_RealGameData_EquipmentTiersMatchPresetTargets()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] slotIds = { "cpu", "gpu", "ram", "ssd", "monitor", "internet" };
			PcEquipmentSlot[] slots =
			{
				PcEquipmentSlot.Cpu,
				PcEquipmentSlot.Gpu,
				PcEquipmentSlot.Ram,
				PcEquipmentSlot.Ssd,
				PcEquipmentSlot.Monitor,
				PcEquipmentSlot.Internet
			};
			long[] expectedPrices = { 0, 25000, 80000, 250000, 600000 };
			decimal[] expectedRatings = { 10m, 25m, 50m, 85m, 120m };
			long[,] expectedComponentPrices =
			{
				{ 0, 6250, 20000, 62500, 150000 },
				{ 0, 3750, 12000, 37500, 90000 },
				{ 0, 5000, 16000, 50000, 120000 },
				{ 0, 3750, 12000, 37500, 90000 },
				{ 0, 2500, 8000, 25000, 60000 },
				{ 0, 3750, 12000, 37500, 90000 }
			};
			decimal[,] expectedComponentRatings =
			{
				{ 2.5m, 6.25m, 12.5m, 21.25m, 30m },
				{ 1.5m, 3.75m, 7.5m, 12.75m, 18m },
				{ 2m, 5m, 10m, 17m, 24m },
				{ 1.5m, 3.75m, 7.5m, 12.75m, 18m },
				{ 1m, 2.5m, 5m, 8.5m, 12m },
				{ 1.5m, 3.75m, 7.5m, 12.75m, 18m }
			};

			for (int tier = 1; tier <= 5; tier++)
			{
				long totalPrice = 0;
				decimal totalRating = 0m;
				List<ContentId> expectedPresetEquipmentIds = new List<ContentId>();

				for (int slotIndex = 0; slotIndex < slots.Length; slotIndex++)
				{
					string itemId = "classic.pc." + slotIds[slotIndex] + "." + tier;
					expectedPresetEquipmentIds.Add(ContentId.Create(itemId));
					PcEquipmentDefinition item = catalog.Equipment.Get(ContentId.Create(itemId));
					Assert.AreEqual(slots[slotIndex], item.Slot, itemId);
					Assert.AreEqual(tier, item.Tier, itemId);
					Assert.AreEqual(expectedComponentPrices[slotIndex, tier - 1], item.PriceMinor, itemId + " price");
					Assert.AreEqual(expectedComponentRatings[slotIndex, tier - 1], item.RatingPoints, itemId + " rating");
					totalPrice += item.PriceMinor;
					totalRating += item.RatingPoints;

					if (tier == 1)
					{
						Assert.AreEqual(0L, item.PriceMinor, itemId);
					}
					else
					{
						string previousId = "classic.pc." + slotIds[slotIndex] + "." + (tier - 1);
						PcEquipmentDefinition previous = catalog.Equipment.Get(ContentId.Create(previousId));
						Assert.Greater(item.PriceMinor, previous.PriceMinor, itemId);
						Assert.Greater(item.RatingPoints, previous.RatingPoints, itemId);
					}
				}

				Assert.AreEqual(expectedPrices[tier - 1], totalPrice, "tier " + tier + " price");
				Assert.AreEqual(expectedRatings[tier - 1], totalRating, "tier " + tier + " rating");

				PcPresetDefinition preset = catalog.Presets.Get(ContentId.Create("classic.preset." + tier));
				Assert.AreEqual(tier, preset.Tier);
				Assert.AreEqual(expectedPrices[tier - 1], preset.ExpectedPriceMinor);
				Assert.AreEqual((int)expectedRatings[tier - 1], preset.ExpectedRating);
				CollectionAssert.AreEquivalent(expectedPresetEquipmentIds, preset.EquipmentIds);
			}
		}

		[Test]
		public void Load_PresetWithMismatchedExpectedRating_IsRefused()
		{
			string presets = ReadGameDataPresets();
			string invalidPresets = presets.Replace("\"expectedRating\": 25", "\"expectedRating\": 24");
			ClassicCatalogLoader loader = Loader(presets: invalidPresets);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.preset.2.expectedRating", exception.Message);
		}

		[Test]
		public void ApplyPreset_RealGameData_EquipsEveryComponentAndMatchesTargetRating()
		{
			ClassicCatalog catalog = Loader().Load();
			PcEquipmentState state = new PcEquipmentState();

			foreach (PcEquipmentDefinition item in catalog.Equipment.All)
			{
				state.TryAddOwnedItem(item);
			}

			foreach (PcPresetDefinition preset in catalog.Presets.All)
			{
				Assert.AreEqual(PcEquipmentPresetResult.Applied, state.ApplyPreset(preset), preset.Id.Value);
				Assert.AreEqual(6, state.EquippedItemCount, preset.Id.Value);
				Assert.AreEqual(preset.ExpectedRating, state.Rating, preset.Id.Value);

				decimal expectedRatingPoints = 0m;

				foreach (ContentId equipmentId in preset.EquipmentIds)
				{
					PcEquipmentDefinition item = catalog.Equipment.Get(equipmentId);
					Assert.IsTrue(state.TryGetEquippedItem(item.Slot, out ContentId equippedItemId), preset.Id.Value);
					Assert.AreEqual(equipmentId, equippedItemId, preset.Id.Value);
					expectedRatingPoints += item.RatingPoints;
				}

				Assert.AreEqual(expectedRatingPoints, state.RatingPoints, preset.Id.Value);
			}
		}

		[Test]
		public void Load_EquipmentWithUnknownSlot_IsRefusedWithPathAndLine()
		{
			string equipment = ReadGameDataEquipment();
			string invalidRow = "classic.pc.cpu.1.name,cpu,1,0,2.5";
			string changedRow = "classic.pc.cpu.1.name,motherboard,1,0,2.5";
			string invalidEquipment = equipment.Replace(invalidRow, changedRow);
			ClassicCatalogLoader loader = Loader(equipment: invalidEquipment);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.EquipmentPath, exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_EquipmentWithMissingTier_IsRefused()
		{
			string equipment = ReadGameDataEquipment();
			string tierFiveRow = "classic.pc.cpu.5.name,cpu,5,150000,30.0";
			string tierSixRow = "classic.pc.cpu.5.name,cpu,6,150000,30.0";
			string invalidEquipment = equipment.Replace(tierFiveRow, tierSixRow);
			ClassicCatalogLoader loader = Loader(equipment: invalidEquipment);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("missing tier 5", exception.Message);
		}

		[TestCase(4)]
		[TestCase(6)]
		public void Load_EquipmentTierCountAtBounds_IsAccepted(int tierCount)
		{
			ClassicCatalogLoader loader = Loader(
				equipment: EquipmentWithTierCount(tierCount),
				presets: PresetsForEquipmentTierCount(tierCount));

			ClassicCatalog catalog = loader.Load();

			Assert.AreEqual(6 * tierCount, catalog.Equipment.Count);
		}

		[TestCase(3)]
		[TestCase(7)]
		public void Load_EquipmentTierCountOutsideBounds_IsRefused(int tierCount)
		{
			ClassicCatalogLoader loader = Loader(equipment: EquipmentWithTierCount(tierCount));

			Assert.Throws<CatalogImportException>(() => loader.Load());
		}

		[Test]
		public void Load_EquipmentWithNonIncreasingPrice_IsRefused()
		{
			string equipment = ReadGameDataEquipment();
			string tierThreeRow = "classic.pc.cpu.3.name,cpu,3,20000,12.5";
			string cheaperTierThreeRow = "classic.pc.cpu.3.name,cpu,3,5000,12.5";
			string invalidEquipment = equipment.Replace(tierThreeRow, cheaperTierThreeRow);
			ClassicCatalogLoader loader = Loader(equipment: invalidEquipment);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("priceMinor", exception.Message);
		}

		[Test]
		public void Load_EquipmentWithNonIncreasingRating_IsRefused()
		{
			string equipment = ReadGameDataEquipment();
			string tierThreeRow = "classic.pc.cpu.3.name,cpu,3,20000,12.5";
			string lowerTierThreeRating = "classic.pc.cpu.3.name,cpu,3,20000,5.0";
			string invalidEquipment = equipment.Replace(tierThreeRow, lowerTierThreeRating);
			ClassicCatalogLoader loader = Loader(equipment: invalidEquipment);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("ratingPoints", exception.Message);
		}

		[Test]
		public void Load_EquipmentWithPaidFirstTier_IsRefused()
		{
			string equipment = ReadGameDataEquipment();
			string freeFirstTier = "classic.pc.cpu.1.name,cpu,1,0,2.5";
			string paidFirstTier = "classic.pc.cpu.1.name,cpu,1,1,2.5";
			string invalidEquipment = equipment.Replace(freeFirstTier, paidFirstTier);
			ClassicCatalogLoader loader = Loader(equipment: invalidEquipment);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("tier 1 must be free", exception.Message);
		}

		[Test]
		public void Load_RealGameData_RanksMatchClassicProgression()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] rankIds = { "classic.rank.01", "classic.rank.02", "classic.rank.03", "classic.rank.04", "classic.rank.05", "classic.rank.06", "classic.rank.07", "classic.rank.08", "classic.rank.09", "classic.rank.10" };
			int[] expectedXp = { 0, 80, 300, 800, 1600, 2800, 4500, 7000, 10500, 15000 };
			long[] expectedPayMinorPerHour = { 800, 1200, 1800, 2500, 3500, 5000, 7500, 10000, 14000, 20000 };
			int[] expectedMinPcRating = { 10, 10, 10, 25, 25, 50, 50, 50, 50, 85 };
			string[] expectedCourseIds = { null, "classic.course.basics", "classic.course.python", null, "classic.course.csharp", "classic.course.sql", "classic.course.cpp", "classic.course.management", "classic.course.algorithms", null };
			int[] expectedMinKarma = { -100, -100, -100, -100, -100, -100, 0, 0, 0, 0 };
			int[] expectedTournamentWins = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 };

			Assert.AreEqual(10, catalog.Ranks.Count);

			for (int index = 0; index < rankIds.Length; index++)
			{
				CareerRankDefinition rank = catalog.Ranks.Get(ContentId.Create(rankIds[index]));

				Assert.AreEqual(index + 1, rank.Rank, rankIds[index]);
				Assert.AreEqual(expectedXp[index], rank.XpRequired, rankIds[index]);
				Assert.AreEqual(expectedPayMinorPerHour[index], rank.PayMinorPerHour, rankIds[index]);
				Assert.AreEqual(expectedMinPcRating[index], rank.MinPcRating, rankIds[index]);
				Assert.AreEqual(expectedMinKarma[index], rank.MinKarma, rankIds[index]);
				Assert.AreEqual(expectedTournamentWins[index], rank.TournamentWinsRequired, rankIds[index]);

				if (expectedCourseIds[index] == null)
				{
					Assert.IsFalse(rank.RequiredCourseId.HasValue, rankIds[index]);
				}
				else
				{
					Assert.IsTrue(rank.RequiredCourseId.HasValue, rankIds[index]);
					Assert.AreEqual(ContentId.Create(expectedCourseIds[index]), rank.RequiredCourseId.Value, rankIds[index]);
				}
			}
		}

		[Test]
		public void Load_RealGameData_QuizQuestionsAreMapped()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			QuizQuestionDefinition question = catalog.QuizQuestions.Get(ContentId.Create("classic.quiz.02"));

			Assert.AreEqual(30, catalog.QuizQuestions.Count);
			Assert.AreEqual(1, question.Difficulty);
			Assert.AreEqual(ContentId.Create("classic.quiz.02.question"), question.QuestionKey);
			Assert.AreEqual(ContentId.Create("classic.quiz.02.b"), question.OptionAKey);
			Assert.AreEqual(ContentId.Create("classic.quiz.02.a"), question.OptionBKey);
			Assert.AreEqual(ContentId.Create("classic.quiz.02.c"), question.OptionCKey);
			Assert.AreEqual(1, question.CorrectIndex);
			Assert.AreEqual(ContentId.Create("classic.quiz.02.explanation"), question.ExplanationKey);

			IReadOnlyList<QuizQuestionDefinition> selected = TournamentQuestionGenerator.Generate(catalog.QuizQuestions, 1, 2026);
			HashSet<ContentId> selectedIds = new HashSet<ContentId>();

			Assert.AreEqual(TournamentQuestionGenerator.QuestionCount, selected.Count);

			foreach (QuizQuestionDefinition selectedQuestion in selected)
			{
				Assert.AreEqual(1, selectedQuestion.Difficulty);
				Assert.IsTrue(selectedIds.Add(selectedQuestion.Id));
			}
		}

		[Test]
		public void Load_RealGameData_TournamentRewardsMatchConfiguredBalance()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] tournamentIds = { "classic.tournament.1", "classic.tournament.2", "classic.tournament.3" };
			long[] requiredXp = { 0, 800, 2800 };
			long[] rewardMinor = { 4000, 12000, 35000 };
			int[] rewardXp = { 40, 100, 250 };

			Assert.AreEqual(tournamentIds.Length, catalog.Tournaments.Count);

			for (int index = 0; index < tournamentIds.Length; index++)
			{
				TournamentDefinition tournament = catalog.Tournaments.Get(ContentId.Create(tournamentIds[index]));

				Assert.AreEqual(index + 1, tournament.Difficulty);
				Assert.AreEqual(requiredXp[index], tournament.RequiredXp);
				Assert.AreEqual(rewardMinor[index], tournament.RewardMinor);
				Assert.AreEqual(rewardXp[index], tournament.RewardXp);
				Assert.AreEqual(5, tournament.QuestionCount);
				Assert.AreEqual(4, tournament.PassCount);
				Assert.AreEqual(7, tournament.CooldownDays);
			}
		}

		[Test]
		public void TournamentDefinition_InvalidPassCount_Throws()
		{
			Assert.Throws<ArgumentException>(() => new TournamentDefinition(
				ContentId.Create("classic.tournament.invalid"),
				"classic.tournament.invalid.name",
				1,
				0,
				100,
				10,
				5,
				6,
				7));
		}

		[Test]
		public void Load_RealGameData_EarlyGigsMatchGddBalance()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			string[] gigIds = { "classic.gig.01", "classic.gig.02", "classic.gig.03", "classic.gig.04", "classic.gig.05", "classic.gig.06", "classic.gig.07" };
			string[] rankIds = { "classic.rank.01", "classic.rank.01", "classic.rank.01", "classic.rank.02", "classic.rank.02", "classic.rank.02", "classic.rank.03" };
			long[] expectedRewards = { 1200, 1500, 1600, 1800, 2000, 3000, 5000 };
			int[] expectedXp = { 10, 12, 13, 14, 16, 22, 35 };
			int[] expectedDurations = { 60, 60, 60, 60, 60, 90, 120 };
			int[] expectedEnergyCosts = { 8, 8, 8, 8, 8, 10, 14 };

			for (int index = 0; index < gigIds.Length; index++)
			{
				GigDefinition gig = catalog.Gigs.Get(ContentId.Create(gigIds[index]));

				Assert.AreEqual(gigIds[index] + ".name", gig.NameKey, gigIds[index]);
				Assert.AreEqual(expectedRewards[index], gig.RewardMinor, gigIds[index]);
				Assert.AreEqual(expectedXp[index], gig.RewardXp, gigIds[index]);
				Assert.AreEqual(expectedDurations[index], gig.DurationMinutes, gigIds[index]);
				Assert.AreEqual(expectedEnergyCosts[index], gig.EnergyCost, gigIds[index]);
				Assert.AreEqual(ContentId.Create(rankIds[index]), gig.RequiredRankId, gigIds[index]);
				Assert.AreEqual(10, gig.MinPcRating, gigIds[index]);

				if (index == gigIds.Length - 1)
				{
					Assert.AreEqual(ContentId.Create("classic.software.editor"), gig.RequiredSoftwareId.Value, gigIds[index]);
				}
				else
				{
					Assert.IsFalse(gig.RequiredSoftwareId.HasValue, gigIds[index]);
				}
			}
		}

		[Test]
		public void Load_RealGameData_TravelFlagsDistinguishOnSiteGigsFromRemoteWork()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();

			for (int index = 1; index <= catalog.Gigs.Count; index++)
			{
				GigDefinition gig = catalog.Gigs.Get(ContentId.Create("classic.gig." + index.ToString("D2")));
				bool expectedRequiresTravel = index == 2 || index == 3;

				Assert.AreEqual(expectedRequiresTravel, gig.RequiresTravel, gig.Id.Value);
			}

			Assert.IsFalse(catalog.Actions.Get(ContentId.Create("classic.action.work_1")).RequiresTravel);
			Assert.IsFalse(catalog.Actions.Get(ContentId.Create("classic.action.study")).RequiresTravel);
		}

		[Test]
		public void Load_RealGameData_AllTwentyOneGigsHaveUniqueIdsAndLocalizedNames()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			CsvLocalizationProvider localization = new CsvLocalizationProvider(
				File.ReadAllText(Path.Combine(GameDataRoot, "Localization", "Strings.csv"), Encoding.UTF8));
			HashSet<ContentId> ids = new HashSet<ContentId>();
			string[] locales = { "en", "uk", "ru" };
			int index = 1;

			foreach (GigDefinition gig in catalog.Gigs.All)
			{
				string expectedId = "classic.gig." + index.ToString("D2");

				Assert.IsTrue(ids.Add(gig.Id), gig.Id.Value);
				Assert.AreEqual(expectedId, gig.Id.Value);
				Assert.AreEqual(expectedId + ".name", gig.NameKey);

				foreach (string locale in locales)
				{
					localization.SetLocaleAsync(locale);

					Assert.IsTrue(localization.TryGet(gig.NameKey, null, out string text), gig.NameKey + " missing " + locale);
					Assert.IsFalse(string.IsNullOrWhiteSpace(text), gig.NameKey + " empty in " + locale);
				}

				index++;
			}

			Assert.AreEqual(31, index);
			Assert.AreEqual(30, ids.Count);
			Assert.AreEqual(30, catalog.Gigs.Count);

			string[] lateGigIds = { "classic.gig.15", "classic.gig.16", "classic.gig.17", "classic.gig.18", "classic.gig.19", "classic.gig.20", "classic.gig.21" };

			foreach (string gigId in lateGigIds)
			{
				GigDefinition gig = catalog.Gigs.Get(ContentId.Create(gigId));

				Assert.Greater(gig.DurationMinutes, 0, gigId);
				Assert.Greater(gig.RewardMinor, 0, gigId);
				Assert.Greater(gig.RewardXp, 0, gigId);
				Assert.Greater(gig.EnergyCost, 0, gigId);
				Assert.Greater(gig.MinPcRating, 0, gigId);
				Assert.IsTrue(gig.RequiredSoftwareId.HasValue, gigId);
			}
		}

		[Test]
		public void Load_RealGameData_RankPrerequisiteIsOptional()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));

			ClassicCatalog catalog = loader.Load();

			Assert.IsFalse(catalog.Ranks.Get(ContentId.Create("classic.rank.01")).RequiredCourseId.HasValue);
			Assert.AreEqual(ContentId.Create("classic.course.basics"), catalog.Ranks.Get(ContentId.Create("classic.rank.02")).RequiredCourseId.Value);
		}

		[Test]
		public void Load_RankWithNegativeXp_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(ranks: RanksHeader + "classic.rank.01,k,1,-1,800,10,,-100,0\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.RanksPath, exception.Message);
			StringAssert.Contains("classic.rank.01.xpRequired", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_RealGameData_ActionRequirementsAndEffects_AreTyped()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			ActionDefinition study = catalog.Actions.Get(ContentId.Create("classic.action.study"));
			ActionDefinition simpleOrder = catalog.Actions.Get(ContentId.Create("classic.action.simple_order"));
			ActionDefinition foodAid = catalog.Actions.Get(ContentId.Create("classic.action.food_aid"));
			ActionDefinition work = catalog.Actions.Get(ContentId.Create("classic.action.work_1"));

			Assert.AreEqual(12, study.Effects.RewardXp);
			Assert.AreEqual(-5, study.Effects.EnergyDelta);
			Assert.AreEqual(0, study.CooldownMinutes);
			Assert.AreEqual(1200, simpleOrder.Effects.RewardMinor);
			Assert.AreEqual(10, simpleOrder.Effects.RewardXp);
			Assert.AreEqual(0, simpleOrder.Effects.KarmaDelta);
			Assert.AreEqual(99, foodAid.Requirements.MaximumSatiety.Value);
			Assert.AreEqual(15, work.Requirements.MinimumEnergy);
			Assert.AreEqual(20, work.Requirements.MinimumSatiety);
			Assert.AreEqual(5, catalog.Actions.Get(ContentId.Create("classic.action.report_project_risk")).Effects.KarmaDelta);
			Assert.AreEqual(-5, catalog.Actions.Get(ContentId.Create("classic.action.mark_project_risk_resolved")).Effects.KarmaDelta);
		}

		[Test]
		public void Load_OfficePcUpgrade_HasExpectedPriceAndTargetRating()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ActionDefinition upgrade = loader.Load().Actions.Get(ContentId.Create("classic.action.pc_upgrade_office"));

			Assert.AreEqual(25000, upgrade.CostMinor);
			Assert.AreEqual(5, upgrade.DurationMinutes);
			Assert.AreEqual(25, upgrade.Effects.TargetPcRating.Value);
		}

		[Test]
		public void Load_ActionRequirementBoundaryValues_AreAccepted()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "classic.action.boundary,k,60,0,0,0,100,100,0,0,0,0,always,,0,false\n");

			ActionRequirement requirements = loader.Load().Actions.Get(ContentId.Create("classic.action.boundary")).Requirements;

			Assert.AreEqual(0, requirements.MinimumEnergy);
			Assert.AreEqual(100, requirements.MinimumSatiety);
			Assert.AreEqual(100, requirements.MaximumSatiety.Value);
		}

		[Test]
		public void Load_ActionRequirementAboveBoundary_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "classic.action.work_1,k,60,0,0,101,20,,0,-8,0,0,rank_work,,0,false\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.ActionsPath, exception.Message);
			StringAssert.Contains("classic.action.work_1.minimumEnergy", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_ActionMaximumBelowMinimum_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "classic.action.food_aid,k,60,0,0,0,20,19,0,0,15,0,food_aid_if_needed,,0,false\n");

			Assert.Throws<CatalogImportException>(() => loader.Load());
		}

		[Test]
		public void Load_GigWithUnknownRank_IsRefusedWithIdAndField()
		{
			ClassicCatalogLoader loader = Loader(gigs: GigsHeader + "classic.gig.01,k,60,1200,10,8,classic.rank.99,10,,false\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.gig.01", exception.Message);
			StringAssert.Contains("requiredRankId", exception.Message);
		}

		[Test]
		public void Load_GigWithZeroDuration_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(gigs: GigsHeader + "classic.gig.01,k,0,1200,10,8,classic.rank.01,10,,false\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.GigsPath, exception.Message);
			StringAssert.Contains("classic.gig.01.durationMinutes", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_NegativePrice_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(food: FoodHeader + "classic.food.1,k,-5,30,35\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.FoodPath, exception.Message);
			StringAssert.Contains("classic.food.1.priceMinor", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_FoodWithZeroDuration_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(food: FoodHeader + "classic.food.1,k,500,0,35\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.FoodPath, exception.Message);
			StringAssert.Contains("classic.food.1.durationMinutes", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_RestWithZeroDuration_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(rest: RestHeader + "classic.rest.1,k,0,0,25\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.RestPath, exception.Message);
			StringAssert.Contains("classic.rest.1.durationMinutes", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_DuplicateId_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(food: FoodHeader + "classic.food.1,k,500,30,35\nclassic.food.1,k,200,15,18\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.food.1", exception.Message);
		}

		[Test]
		public void Load_MalformedId_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "Bad Id,k,60,0,0,0,0,,0,0,0,0,always,,0,false\n");

			Assert.Throws<CatalogImportException>(() => loader.Load());
		}

		[Test]
		public void Load_DuplicateGigId_IsRefusedWithPathAndId()
		{
			string row = "classic.gig.01,k,60,1200,10,8,classic.rank.01,10,,false\n";
			ClassicCatalogLoader loader = Loader(gigs: GigsHeader + row + row);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.GigsPath, exception.Message);
			StringAssert.Contains("Duplicate id classic.gig.01", exception.Message);
		}

		[Test]
		public void Load_NonNumericField_IsRefusedWithLine()
		{
			ClassicCatalogLoader loader = Loader(ranks: RanksHeader + "classic.rank.01,k,1,abc,800,10,,-100,0\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Catalog_InvalidDefinitionId_IsRefused()
		{
			Assert.Throws<ArgumentException>(() => new ContentCatalog<InvalidDefinition>(new[] { new InvalidDefinition() }));
		}

		[Test]
		public void Catalog_All_CannotBeModifiedThroughCollectionInterface()
		{
			ContentCatalog<ActionDefinition> catalog = Loader().Load().Actions;
			IList<ActionDefinition> items = catalog.All as IList<ActionDefinition>;

			Assert.IsNotNull(items);
			Assert.Throws<NotSupportedException>(() => items.Clear());
			Assert.AreEqual(3, catalog.Count);
		}

		[Test]
		public void Get_UnknownId_Throws()
		{
			ClassicCatalog catalog = Loader().Load();

			Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => catalog.Food.Get(ContentId.Create("classic.food.9")));
			Assert.IsFalse(catalog.Food.TryGet(ContentId.Create("classic.food.9"), out FoodDefinition _));
		}

		[Test]
		public void Load_EducationCatalog_UsesExplicitStartingLevelAndSequentialRequirements()
		{
			ClassicCatalog catalog = Loader().Load();

			Assert.AreEqual(4, catalog.Education.Count);
			Assert.AreEqual(ContentId.Create("classic.education.1"), catalog.StartingEducation.Id);
			Assert.IsTrue(catalog.StartingEducation.IsStarting);
			Assert.AreEqual(0L, catalog.StartingEducation.CostMinor);
			Assert.AreEqual(0, catalog.StartingEducation.DurationMinutes);

			EducationDefinition technicalCollege = catalog.Education.Get(ContentId.Create("classic.education.2"));
			EducationDefinition bachelor = catalog.Education.Get(ContentId.Create("classic.education.3"));
			EducationDefinition master = catalog.Education.Get(ContentId.Create("classic.education.4"));

			Assert.AreEqual(30000L, technicalCollege.CostMinor);
			Assert.AreEqual(2400, technicalCollege.DurationMinutes);
			Assert.AreEqual(ContentId.Create("classic.education.1"), technicalCollege.PrerequisiteId.Value);
			Assert.AreEqual(120000L, bachelor.CostMinor);
			Assert.AreEqual(7200, bachelor.DurationMinutes);
			Assert.AreEqual(ContentId.Create("classic.education.2"), bachelor.PrerequisiteId.Value);
			Assert.AreEqual(300000L, master.CostMinor);
			Assert.AreEqual(9600, master.DurationMinutes);
			Assert.AreEqual(ContentId.Create("classic.education.3"), master.PrerequisiteId.Value);
		}

		[Test]
		public void Load_EducationLevelSkippingPrerequisite_IsRefused()
		{
			string invalidEducation = EducationData.Replace(
				"classic.education.3,classic.education.3.name,3,120000,7200,1600,classic.education.2,false",
				"classic.education.3,classic.education.3.name,3,120000,7200,1600,classic.education.1,false");
			ClassicCatalogLoader loader = Loader(education: invalidEducation);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.education.3.prerequisiteId", exception.Message);
		}

		[Test]
		public void Load_EducationWithoutStartingLevel_IsRefused()
		{
			string invalidEducation = EducationData.Replace(
				"classic.education.1,classic.education.1.name,1,0,0,0,,true",
				"classic.education.1,classic.education.1.name,1,0,0,0,,false");
			ClassicCatalogLoader loader = Loader(education: invalidEducation);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("starting level", exception.Message);
		}

		[Test]
		public void Load_EducationWithNegativeCost_IsRefusedAtSourceRow()
		{
			string invalidEducation = EducationData.Replace(
				"classic.education.2,classic.education.2.name,2,30000,2400",
				"classic.education.2,classic.education.2.name,2,-1,2400");
			ClassicCatalogLoader loader = Loader(education: invalidEducation);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.EducationPath, exception.Message);
			StringAssert.Contains("classic.education.2.costMinor", exception.Message);
			Assert.AreEqual(3, exception.Line);
		}

		[Test]
		public void Load_EducationWithZeroDurationForNonStartingLevel_IsRefused()
		{
			string invalidEducation = EducationData.Replace(
				"classic.education.2,classic.education.2.name,2,30000,2400",
				"classic.education.2,classic.education.2.name,2,30000,0");
			ClassicCatalogLoader loader = Loader(education: invalidEducation);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.education.2.durationMinutes", exception.Message);
		}

		[Test]
		public void Load_RealGameData_BusinessCatalogMatchesPricesAndRankUnlocks()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(GameDataRoot, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			long[] expectedSetupCostsMinor = { 100000, 300000, 800000, 1500000, 3000000, 6000000, 12000000, 25000000, 50000000 };
			long[] expectedGrossPerMinuteMinor = { 8000, 24000, 64000, 120000, 240000, 480000, 960000, 2000000, 4000000 };
			long[] expectedUpkeepPerMinuteMinor = { 3000, 9000, 24000, 45000, 90000, 180000, 360000, 750000, 1500000 };
			long[] expectedUpgradeBaseCostsMinor = { 10000, 30000, 80000, 150000, 300000, 600000, 1200000, 2500000, 5000000 };
			int[] expectedRequiredRanks = { 7, 7, 8, 8, 8, 8, 8, 9, 10 };

			Assert.AreEqual(9, catalog.Businesses.Count);

			for (int index = 0; index < catalog.Businesses.Count; index++)
			{
				BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business." + (index + 1).ToString("00")));

				Assert.AreEqual(expectedSetupCostsMinor[index], business.SetupCostMinor);
				Assert.AreEqual(expectedGrossPerMinuteMinor[index], business.GrossPerMinuteMinor);
				Assert.AreEqual(expectedUpkeepPerMinuteMinor[index], business.UpkeepPerMinuteMinor);
				Assert.AreEqual(expectedUpgradeBaseCostsMinor[index], business.UpgradeBaseCostMinor);
				Assert.AreEqual(1000, business.IncomeGrowthBpsPerLevel);
				Assert.AreEqual(700, business.MaxNetReturnBps);
				Assert.AreEqual(ContentId.Create("classic.rank." + expectedRequiredRanks[index].ToString("00")), business.RequiredRankId);
				Assert.AreEqual(5, business.MaxLevel);
			}
		}

		[Test]
		public void Load_BusinessCatalogWithoutNineEntries_IsRefused()
		{
			string businesses = BusinessData.Replace(
				"classic.business.09,classic.business.09.name,50000000,4000000,1500000,classic.rank.01,5,5000000,1000,700\n",
				string.Empty);
			ClassicCatalogLoader loader = Loader(businesses: businesses);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("Business catalog must define exactly 9 businesses", exception.Message);
		}

		[Test]
		public void Load_BusinessWithUnknownUnlockRank_IsRefused()
		{
			string businesses = BusinessData.Replace(
				"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.01,5,10000,1000,700",
				"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.99,5,10000,1000,700");
			ClassicCatalogLoader loader = Loader(businesses: businesses);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.business.01.requiredRankId", exception.Message);
			StringAssert.Contains("classic.rank.99", exception.Message);
		}

		[Test]
		public void Load_BusinessWithSetupCostOutsideBalanceRange_IsRefusedAtSourceRow()
		{
			string businesses = BusinessData.Replace(
				"classic.business.01,classic.business.01.name,100000,8000,3000,classic.rank.01,5,10000,1000,700",
				"classic.business.01,classic.business.01.name,99999,8000,3000,classic.rank.01,5,10000,1000,700");
			ClassicCatalogLoader loader = Loader(businesses: businesses);

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.business.01.setupCostMinor", exception.Message);
		}
	}
}
