using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessProjectionTests
	{
		private static BusinessProjection CreateProjection(
			string currentRankNameKey,
			int currentRank,
			int ownedCount,
			long ownedGrossPerMinuteMinor,
			long ownedUpkeepPerMinuteMinor,
			IEnumerable<BusinessOptionProjection> businesses)
		{
			ConstructorInfo constructor = typeof(BusinessProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(string),
					typeof(int),
					typeof(int),
					typeof(long),
					typeof(long),
					typeof(IEnumerable<BusinessOptionProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "BusinessProjection constructor was not found");

			return (BusinessProjection)constructor.Invoke(new object[]
			{
				currentRankNameKey,
				currentRank,
				ownedCount,
				ownedGrossPerMinuteMinor,
				ownedUpkeepPerMinuteMinor,
				businesses
			});
		}

		private static TException AssertConstructorThrows<TException>(
			string currentRankNameKey,
			int currentRank,
			int ownedCount,
			long ownedGrossPerMinuteMinor,
			long ownedUpkeepPerMinuteMinor,
			IEnumerable<BusinessOptionProjection> businesses)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(
					currentRankNameKey,
					currentRank,
					ownedCount,
					ownedGrossPerMinuteMinor,
					ownedUpkeepPerMinuteMinor,
					businesses));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static BusinessOptionProjection CreateBusinessOptionProjection(
			BusinessDefinition definition,
			bool isOwnedByPlayer = false,
			bool isUnavailable = false,
			int currentLevel = 0,
			int forecastLevel = 1,
			string requiredRankNameKey = "career.rank.02",
			int requiredRank = 2,
			bool rankRequirementMet = true,
			bool canPurchase = true,
			bool canUpgrade = false,
			long grossPerMinuteMinor = 0,
			long upkeepPerMinuteMinor = 0,
			long investmentMinor = 0,
			long nextUpgradeCostMinor = 0,
			long paybackMinutes = 0)
		{
			ConstructorInfo constructor = typeof(BusinessOptionProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(BusinessDefinition),
					typeof(bool),
					typeof(bool),
					typeof(int),
					typeof(int),
					typeof(string),
					typeof(int),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(long),
					typeof(long),
					typeof(long),
					typeof(long),
					typeof(long),
					typeof(string)
				},
				null);
			Assert.IsNotNull(constructor, "BusinessOptionProjection constructor was not found");

			return (BusinessOptionProjection)constructor.Invoke(new object[]
			{
				definition,
				isOwnedByPlayer,
				isUnavailable,
				currentLevel,
				forecastLevel,
				requiredRankNameKey,
				requiredRank,
				rankRequirementMet,
				canPurchase,
				canUpgrade,
				grossPerMinuteMinor,
				upkeepPerMinuteMinor,
				investmentMinor,
				nextUpgradeCostMinor,
				paybackMinutes,
				null
			});
		}

		private static TException AssertBusinessOptionConstructorThrows<TException>(
			BusinessDefinition definition,
			bool isOwnedByPlayer = false,
			bool isUnavailable = false,
			int currentLevel = 0,
			int forecastLevel = 1,
			string requiredRankNameKey = "career.rank.02",
			int requiredRank = 2,
			bool rankRequirementMet = true,
			bool canPurchase = true,
			bool canUpgrade = false,
			long grossPerMinuteMinor = 0,
			long upkeepPerMinuteMinor = 0,
			long investmentMinor = 0,
			long nextUpgradeCostMinor = 0,
			long paybackMinutes = 0)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateBusinessOptionProjection(
					definition,
					isOwnedByPlayer,
					isUnavailable,
					currentLevel,
					forecastLevel,
					requiredRankNameKey,
					requiredRank,
					rankRequirementMet,
					canPurchase,
					canUpgrade,
					grossPerMinuteMinor,
					upkeepPerMinuteMinor,
					investmentMinor,
					nextUpgradeCostMinor,
					paybackMinutes));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static BusinessDefinition LoadBusinessDefinition()
		{
			return LoadCatalog().Businesses.Get(ContentId.Create("classic.business.01"));
		}

		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor, string rankId = "classic.rank.07")
		{
			GameState state = GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 100, 100, 480),
				new NeedsConfig(0),
				new GameCalendar(30),
				73);
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create(rankId), new ContentId[0], 0));

			return state;
		}

		private static BusinessOptionProjection FindBusiness(BusinessProjection projection, string businessId)
		{
			ContentId id = ContentId.Create(businessId);

			foreach (BusinessOptionProjection option in projection.Businesses)
			{
				if (option.Definition.Id == id)
				{
					return option;
				}
			}

			Assert.Fail("Business was not projected: " + businessId);

			return null;
		}

		[Test]
		public void Constructor_ValidBoundaryValues_StoresProjectionValues()
		{
			List<BusinessOptionProjection> businesses = new List<BusinessOptionProjection>();

			BusinessProjection projection = CreateProjection("career.rank.01", 1, 0, 0, 0, businesses);

			Assert.AreEqual("career.rank.01", projection.CurrentRankNameKey);
			Assert.AreEqual(1, projection.CurrentRank);
			Assert.AreEqual(0, projection.OwnedCount);
			Assert.AreEqual(0, projection.OwnedGrossPerMinuteMinor);
			Assert.AreEqual(0, projection.OwnedUpkeepPerMinuteMinor);
			Assert.AreEqual(0, projection.OwnedNetPerMinuteMinor);
			Assert.IsEmpty(projection.Businesses);
		}

		[Test]
		public void Constructor_WhitespaceRankName_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				" ",
				1,
				0,
				0,
				0,
				new List<BusinessOptionProjection>());

			Assert.AreEqual("currentRankNameKey", exception.ParamName);
		}

		[Test]
		public void Constructor_NonPositiveCurrentRank_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				"career.rank.01",
				0,
				0,
				0,
				0,
				new List<BusinessOptionProjection>());

			Assert.AreEqual("currentRank", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeOwnedCount_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				"career.rank.01",
				1,
				-1,
				0,
				0,
				new List<BusinessOptionProjection>());

			Assert.AreEqual("ownedCount", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeOwnedGross_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				"career.rank.01",
				1,
				0,
				-1,
				0,
				new List<BusinessOptionProjection>());

			Assert.AreEqual("ownedGrossPerMinuteMinor", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeOwnedUpkeep_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				"career.rank.01",
				1,
				0,
				0,
				-1,
				new List<BusinessOptionProjection>());

			Assert.AreEqual("ownedUpkeepPerMinuteMinor", exception.ParamName);
		}

		[Test]
		public void Constructor_NullBusinesses_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				"career.rank.01",
				1,
				0,
				0,
				0,
				null);

			Assert.AreEqual("businesses", exception.ParamName);
		}

		[Test]
		public void BusinessOptionConstructor_ValidBoundaryValues_StoresProjectionValues()
		{
			BusinessDefinition definition = LoadBusinessDefinition();
			BusinessOptionProjection projection = CreateBusinessOptionProjection(
				definition,
				isOwnedByPlayer: true,
				isUnavailable: true,
				currentLevel: 0,
				forecastLevel: 1,
				rankRequirementMet: false,
				canPurchase: false,
				canUpgrade: true,
				grossPerMinuteMinor: 100,
				upkeepPerMinuteMinor: 20,
				investmentMinor: 300,
				nextUpgradeCostMinor: 200,
				paybackMinutes: 30);
			BusinessOptionProjection maximumLevelsProjection = CreateBusinessOptionProjection(
				definition,
				currentLevel: definition.MaxLevel,
				forecastLevel: definition.MaxLevel);

			Assert.AreSame(definition, projection.Definition);
			Assert.IsTrue(projection.IsOwnedByPlayer);
			Assert.IsTrue(projection.IsUnavailable);
			Assert.AreEqual(0, projection.CurrentLevel);
			Assert.AreEqual(1, projection.ForecastLevel);
			Assert.AreEqual("career.rank.02", projection.RequiredRankNameKey);
			Assert.AreEqual(2, projection.RequiredRank);
			Assert.IsFalse(projection.RankRequirementMet);
			Assert.IsFalse(projection.CanPurchase);
			Assert.IsTrue(projection.CanUpgrade);
			Assert.AreEqual(100, projection.GrossPerMinuteMinor);
			Assert.AreEqual(20, projection.UpkeepPerMinuteMinor);
			Assert.AreEqual(80, projection.NetPerMinuteMinor);
			Assert.AreEqual(300, projection.InvestmentMinor);
			Assert.AreEqual(200, projection.NextUpgradeCostMinor);
			Assert.AreEqual(30, projection.PaybackMinutes);
			Assert.AreEqual(definition.MaxLevel, maximumLevelsProjection.CurrentLevel);
			Assert.AreEqual(definition.MaxLevel, maximumLevelsProjection.ForecastLevel);
		}

		[Test]
		public void BusinessOptionConstructor_NullDefinition_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertBusinessOptionConstructorThrows<ArgumentNullException>(null);

			Assert.AreEqual("definition", exception.ParamName);
		}

		[Test]
		public void BusinessOptionConstructor_CurrentLevelOutsideRange_ThrowsArgumentOutOfRangeException()
		{
			BusinessDefinition definition = LoadBusinessDefinition();
			ArgumentOutOfRangeException belowMinimumException = AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(
				definition,
				currentLevel: -1);
			ArgumentOutOfRangeException aboveMaximumException = AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(
				definition,
				currentLevel: definition.MaxLevel + 1);

			Assert.AreEqual("currentLevel", belowMinimumException.ParamName);
			Assert.AreEqual("currentLevel", aboveMaximumException.ParamName);
		}

		[Test]
		public void BusinessOptionConstructor_ForecastLevelOutsideRange_ThrowsArgumentOutOfRangeException()
		{
			BusinessDefinition definition = LoadBusinessDefinition();
			ArgumentOutOfRangeException belowMinimumException = AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(
				definition,
				forecastLevel: 0);
			ArgumentOutOfRangeException aboveMaximumException = AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(
				definition,
				forecastLevel: definition.MaxLevel + 1);

			Assert.AreEqual("forecastLevel", belowMinimumException.ParamName);
			Assert.AreEqual("forecastLevel", aboveMaximumException.ParamName);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void BusinessOptionConstructor_InvalidRankName_ThrowsArgumentException(string requiredRankNameKey)
		{
			ArgumentException exception = AssertBusinessOptionConstructorThrows<ArgumentException>(
				LoadBusinessDefinition(),
				requiredRankNameKey: requiredRankNameKey);

			Assert.AreEqual("requiredRankNameKey", exception.ParamName);
			StringAssert.Contains("requiredRankNameKey is required", exception.Message);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void BusinessOptionConstructor_NonPositiveRequiredRank_ThrowsArgumentOutOfRangeException(int requiredRank)
		{
			ArgumentOutOfRangeException exception = AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(
				LoadBusinessDefinition(),
				requiredRank: requiredRank);

			Assert.AreEqual("requiredRank", exception.ParamName);
		}

		[Test]
		public void BusinessOptionConstructor_NegativeFinancialValues_ThrowsArgumentOutOfRangeException()
		{
			BusinessDefinition definition = LoadBusinessDefinition();

			AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(definition, grossPerMinuteMinor: -1);
			AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(definition, upkeepPerMinuteMinor: -1);
			AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(definition, investmentMinor: -1);
			AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(definition, nextUpgradeCostMinor: -1);
			AssertBusinessOptionConstructorThrows<ArgumentOutOfRangeException>(definition, paybackMinutes: -1);
		}

		[Test]
		public void BusinessProjectionQueryServiceConstructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessProjectionQueryService(null, catalog.Businesses, catalog.Ranks));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void BusinessProjectionQueryServiceConstructor_NullBusinesses_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(0);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessProjectionQueryService(state, null, catalog.Ranks));

			Assert.AreEqual("businesses", exception.ParamName);
		}

		[Test]
		public void BusinessProjectionQueryServiceConstructor_NullRanks_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(0);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessProjectionQueryService(state, catalog.Businesses, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void GetProjection_MissingRequiredRank_ThrowsInvalidOperationException()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			CareerRankDefinition availableRank = null;

			foreach (CareerRankDefinition rank in catalog.Ranks.All)
			{
				if (rank.Id != business.RequiredRankId)
				{
					availableRank = rank;
					break;
				}
			}

			Assert.IsNotNull(availableRank);

			GameState state = CreateState(0, availableRank.Id.Value);
			ContentCatalog<BusinessDefinition> businesses = new ContentCatalog<BusinessDefinition>(new[] { business });
			ContentCatalog<CareerRankDefinition> ranks = new ContentCatalog<CareerRankDefinition>(new[] { availableRank });
			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => new BusinessProjectionQueryService(state, businesses, ranks).GetProjection());

			StringAssert.Contains("Business " + business.Id.Value, exception.Message);
			StringAssert.Contains("references a missing career rank", exception.Message);
		}

		[Test]
		public void GetProjection_ProjectsCatalogForecastAndExactPurchaseBoundary()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(business.SetupCostMinor);
			long moneyBefore = state.Character.MoneyMinor;
			BusinessProjection projection = new BusinessProjectionQueryService(state, catalog.Businesses, catalog.Ranks).GetProjection();
			BusinessOptionProjection option = FindBusiness(projection, business.Id.Value);

			Assert.AreEqual(9, projection.Businesses.Count);
			Assert.AreEqual(7, projection.CurrentRank);
			Assert.IsTrue(option.CanPurchase);
			Assert.IsFalse(option.IsOwnedByPlayer);
			Assert.AreEqual(0, projection.OwnedCount);
			Assert.AreEqual(0, projection.OwnedGrossPerMinuteMinor);
			Assert.AreEqual(0, projection.OwnedUpkeepPerMinuteMinor);
			Assert.AreEqual(0, projection.OwnedNetPerMinuteMinor);
			Assert.AreEqual(business.SetupCostMinor, option.InvestmentMinor);
			Assert.AreEqual(0, option.CurrentLevel);
			Assert.AreEqual(1, option.ForecastLevel);
			Assert.AreEqual(business.GrossPerMinuteMinor, option.GrossPerMinuteMinor);
			Assert.AreEqual(business.UpkeepPerMinuteMinor, option.UpkeepPerMinuteMinor);
			Assert.AreEqual(business.GrossPerMinuteMinor - business.UpkeepPerMinuteMinor, option.NetPerMinuteMinor);
			Assert.AreEqual(20, option.PaybackMinutes);
			Assert.AreEqual(moneyBefore, state.Character.MoneyMinor);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void GetProjection_InsufficientFundsAndRequiredRankBlockPurchaseWithoutPartialChanges()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState lowFundsState = CreateState(business.SetupCostMinor - 1);
			BusinessOptionProjection lowFundsOption = FindBusiness(
				new BusinessProjectionQueryService(lowFundsState, catalog.Businesses, catalog.Ranks).GetProjection(),
				business.Id.Value);
			CommandResult lowFundsResult = new BusinessPurchaseCommandHandler(lowFundsState, catalog.Businesses, catalog.Ranks).Handle(
				new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.IsFalse(lowFundsOption.CanPurchase);
			Assert.AreEqual(CommandStatus.InsufficientFunds, lowFundsResult.Status);
			Assert.AreEqual(business.SetupCostMinor - 1, lowFundsState.Character.MoneyMinor);
			Assert.IsFalse(lowFundsState.Businesses.Owns(business.Id));
			Assert.IsEmpty(lowFundsState.FinancialJournal.Capture().Entries);

			GameState lowRankState = CreateState(business.SetupCostMinor, "classic.rank.01");
			BusinessOptionProjection lowRankOption = FindBusiness(
				new BusinessProjectionQueryService(lowRankState, catalog.Businesses, catalog.Ranks).GetProjection(),
				business.Id.Value);
			CommandResult lowRankResult = new BusinessPurchaseCommandHandler(lowRankState, catalog.Businesses, catalog.Ranks).Handle(
				new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.IsFalse(lowRankOption.RankRequirementMet);
			Assert.IsFalse(lowRankOption.CanPurchase);
			Assert.AreEqual(CommandStatus.BusinessRankNotMet, lowRankResult.Status);
			Assert.AreEqual(business.SetupCostMinor, lowRankState.Character.MoneyMinor);
			Assert.IsFalse(lowRankState.Businesses.Owns(business.Id));
			Assert.IsEmpty(lowRankState.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void GetProjection_OwnedBusinessIncludesMaintenanceUpgradeCostAndPayback()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(10000000);
			state.Businesses.Restore(new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(business.Id, 2, BusinessSnapshot.PlayerOwnerId, 120)
			}));
			long moneyBefore = state.Character.MoneyMinor;
			BusinessProjection projection = new BusinessProjectionQueryService(state, catalog.Businesses, catalog.Ranks).GetProjection();
			BusinessOptionProjection option = FindBusiness(projection, business.Id.Value);
			business.GetAmountsPerMinute(2, out long grossPerMinuteMinor, out long upkeepPerMinuteMinor);
			long investmentMinor = business.SetupCostMinor + business.GetUpgradeCostMinor(2);
			long netPerMinuteMinor = grossPerMinuteMinor - upkeepPerMinuteMinor;
			long expectedPaybackMinutes = investmentMinor / netPerMinuteMinor
				+ (investmentMinor % netPerMinuteMinor == 0 ? 0 : 1);

			Assert.AreEqual(1, projection.OwnedCount);
			Assert.AreEqual(grossPerMinuteMinor, projection.OwnedGrossPerMinuteMinor);
			Assert.AreEqual(upkeepPerMinuteMinor, projection.OwnedUpkeepPerMinuteMinor);
			Assert.AreEqual(netPerMinuteMinor, projection.OwnedNetPerMinuteMinor);
			Assert.IsTrue(option.IsOwnedByPlayer);
			Assert.AreEqual(2, option.CurrentLevel);
			Assert.AreEqual(grossPerMinuteMinor, option.GrossPerMinuteMinor);
			Assert.AreEqual(upkeepPerMinuteMinor, option.UpkeepPerMinuteMinor);
			Assert.AreEqual(investmentMinor, option.InvestmentMinor);
			Assert.AreEqual(business.GetUpgradeCostMinor(3), option.NextUpgradeCostMinor);
			Assert.AreEqual(expectedPaybackMinutes, option.PaybackMinutes);
			Assert.IsTrue(option.CanUpgrade);
			Assert.AreEqual(moneyBefore, state.Character.MoneyMinor);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void GetProjection_MaximumLevelHasNoUpgradeOffer()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(10000000);
			state.Businesses.Restore(new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(business.Id, business.MaxLevel, BusinessSnapshot.PlayerOwnerId, 120)
			}));
			BusinessOptionProjection option = FindBusiness(
				new BusinessProjectionQueryService(state, catalog.Businesses, catalog.Ranks).GetProjection(),
				business.Id.Value);

			Assert.AreEqual(business.MaxLevel, option.CurrentLevel);
			Assert.AreEqual(0, option.NextUpgradeCostMinor);
			Assert.IsFalse(option.CanUpgrade);
		}
	}
}