using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessUpgradeTests
	{
		private static readonly GameCalendar Calendar = new GameCalendar(30);

		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState NewGame(long startingMoneyMinor)
		{
			return GameState.StartNew(
				new StartingConfig(startingMoneyMinor, 0, 0, 100, 100, 0),
				new NeedsConfig(0),
				Calendar,
				7);
		}

		private static void SetOwnedBusiness(GameState state, ContentId businessId, int level, ContentId ownerId = default)
		{
			state.Businesses.Restore(new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(
					businessId,
					level,
					ownerId.IsValid ? ownerId : BusinessSnapshot.PlayerOwnerId,
					123)
			}));
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessUpgradeCommandHandler(null, catalog.Businesses));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullBusinesses_ThrowsArgumentNullException()
		{
			GameState state = NewGame(50000);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessUpgradeCommandHandler(state, null));

			Assert.AreEqual("businesses", exception.ParamName);
		}

		[Test]
		public void Handle_PlayerOwnershipUpgradeChargesConfiguredCostAndIsIdempotent()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			long priceMinor = business.GetUpgradeCostMinor(2);
			GameState state = NewGame(priceMinor + 500);
			SetOwnedBusiness(state, business.Id, 1);
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, catalog.Businesses);
			UpgradeBusinessCommand command = new UpgradeBusinessCommand(business.Id, Guid.NewGuid());

			CommandResult result = handler.Handle(command);
			long balanceAfterUpgrade = state.Character.MoneyMinor;
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(500, balanceAfterUpgrade);
			Assert.AreEqual(balanceAfterUpgrade, state.Character.MoneyMinor);
			Assert.IsTrue(state.Businesses.TryGet(business.Id, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(2, ownership.Level);
			Assert.AreEqual(123, ownership.AcquiredAtMinute);
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerId, ownership.OwnerId);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
			Assert.AreEqual("finance.journal.source.business_upgrade", state.FinancialJournal.Capture().Entries[0].SourceKey);
			Assert.AreEqual(priceMinor, state.FinancialJournal.Capture().Entries[0].AmountCents);
		}

		[Test]
		public void Handle_UnownedBusinessRefusesWithoutSpendingOrChangingOwnership()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = NewGame(50000);
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, catalog.Businesses);

			CommandResult result = handler.Handle(new UpgradeBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.BusinessNotOwned, result.Status);
			Assert.AreEqual(50000, state.Character.MoneyMinor);
			Assert.IsFalse(state.Businesses.Owns(business.Id));
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_BusinessOwnedByAnotherPlayerRefusesWithoutSpending()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = NewGame(50000);
			SetOwnedBusiness(state, business.Id, 1, ContentId.Create("player.other"));
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, catalog.Businesses);

			CommandResult result = handler.Handle(new UpgradeBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.BusinessNotOwned, result.Status);
			Assert.AreEqual(50000, state.Character.MoneyMinor);
			Assert.IsTrue(state.Businesses.TryGet(business.Id, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(1, ownership.Level);
			Assert.AreEqual("player.other", ownership.OwnerId.Value);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_InsufficientFundsRefusesWithoutPartialUpgrade()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			long priceMinor = business.GetUpgradeCostMinor(2);
			GameState state = NewGame(priceMinor - 1);
			SetOwnedBusiness(state, business.Id, 1);
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, catalog.Businesses);

			CommandResult result = handler.Handle(new UpgradeBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(priceMinor - 1, state.Character.MoneyMinor);
			Assert.IsTrue(state.Businesses.TryGet(business.Id, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(1, ownership.Level);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_AtMaximumLevelRefusesWithoutSpending()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = NewGame(100000);
			SetOwnedBusiness(state, business.Id, business.MaxLevel);
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, catalog.Businesses);

			CommandResult result = handler.Handle(new UpgradeBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.BusinessAtMaximumLevel, result.Status);
			Assert.AreEqual(100000, state.Character.MoneyMinor);
			Assert.IsTrue(state.Businesses.TryGet(business.Id, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(business.MaxLevel, ownership.Level);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void BusinessDefinition_RejectsInvalidTargetLevels()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));

			Assert.Throws<ArgumentOutOfRangeException>(() => business.GetUpgradeCostMinor(1));
			Assert.Throws<ArgumentOutOfRangeException>(() => business.GetUpgradeCostMinor(business.MaxLevel + 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => business.GetAmountsPerMinute(0, out long gross, out long upkeep));
			Assert.Throws<ArgumentOutOfRangeException>(() => business.GetAmountsPerMinute(business.MaxLevel + 1, out long gross, out long upkeep));
		}
	}
}