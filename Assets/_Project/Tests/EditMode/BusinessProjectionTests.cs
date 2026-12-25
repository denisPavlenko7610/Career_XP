using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessProjectionTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor, string rankId = "classic.rank.02")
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
		public void GetProjection_ProjectsCatalogForecastAndExactPurchaseBoundary()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(business.SetupCostMinor);
			long moneyBefore = state.Character.MoneyMinor;
			BusinessProjection projection = new BusinessProjectionQueryService(state, catalog.Businesses, catalog.Ranks).GetProjection();
			BusinessOptionProjection option = FindBusiness(projection, business.Id.Value);

			Assert.AreEqual(9, projection.Businesses.Count);
			Assert.AreEqual(2, projection.CurrentRank);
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