using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessPurchaseTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor, int startMinute = 480, string rankId = "classic.rank.02")
		{
			GameState state = GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 80, 85, startMinute),
				new NeedsConfig(3),
				new GameCalendar(30),
				73);
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create(rankId), new ContentId[0], 0));

			return state;
		}

		private static BusinessPurchaseCommandHandler CreateHandler(GameState state, ClassicCatalog catalog)
		{
			return new BusinessPurchaseCommandHandler(state, catalog.Businesses, catalog.Ranks);
		}

		[Test]
		public void Handle_ExactFundsPurchase_RecordsOwnerLevelAndCurrentMinuteOnce()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(business.SetupCostMinor, 12345);
			Guid operationId = Guid.NewGuid();

			CommandResult result = CreateHandler(state, catalog).Handle(new PurchaseBusinessCommand(business.Id, operationId));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(-business.SetupCostMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(12345, state.Clock.TotalMinutes);
			Assert.IsTrue(state.Businesses.TryGet(business.Id, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(1, ownership.Level);
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerId, ownership.OwnerId);
			Assert.AreEqual(12345, ownership.AcquiredAtMinute);

			FinancialTransactionSnapshot transaction = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(operationId.ToString("N"), transaction.OperationId);
			Assert.AreEqual(FinancialTransactionType.Expense, transaction.Type);
			Assert.AreEqual("finance.journal.source.business_purchase", transaction.SourceKey);
			Assert.AreEqual(business.SetupCostMinor, transaction.AmountCents);
			Assert.AreEqual(-business.SetupCostMinor, transaction.WalletDeltaCents);

			CommandResult replay = CreateHandler(state, catalog).Handle(new PurchaseBusinessCommand(business.Id, operationId));

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(1, state.Businesses.OwnedBusinesses.Count);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_AlreadyOwnedBusiness_RefusesWithoutChargingAgain()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(business.SetupCostMinor + 500);
			BusinessPurchaseCommandHandler handler = CreateHandler(state, catalog);
			handler.Handle(new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			CommandResult result = handler.Handle(new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.BusinessAlreadyOwned, result.Status);
			Assert.AreEqual(500, state.Character.MoneyMinor);
			Assert.AreEqual(1, state.Businesses.OwnedBusinesses.Count);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_OneCentShortPurchase_RefusesWithoutPartialChanges()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(business.SetupCostMinor - 1);
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = CreateHandler(state, catalog).Handle(new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(business.SetupCostMinor - 1, state.Character.MoneyMinor);
			Assert.IsEmpty(state.Businesses.OwnedBusinesses);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
			Assert.AreEqual(minuteBefore, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_BelowRequiredRank_RefusesWithoutPartialChanges()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = CreateState(business.SetupCostMinor, rankId: "classic.rank.01");

			CommandResult result = CreateHandler(state, catalog).Handle(new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.BusinessRankNotMet, result.Status);
			Assert.AreEqual(business.SetupCostMinor, state.Character.MoneyMinor);
			Assert.IsEmpty(state.Businesses.OwnedBusinesses);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_UnknownBusinessAndEmptyOperationId_AreRefusedWithoutChanges()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(500000);
			BusinessPurchaseCommandHandler handler = CreateHandler(state, catalog);

			CommandResult unknown = handler.Handle(new PurchaseBusinessCommand(ContentId.Create("classic.business.unknown"), Guid.NewGuid()));
			CommandResult invalidOperation = handler.Handle(new PurchaseBusinessCommand(ContentId.Create("classic.business.01"), Guid.Empty));

			Assert.AreEqual(CommandStatus.UnknownBusiness, unknown.Status);
			Assert.AreEqual(CommandStatus.InvalidOperation, invalidOperation.Status);
			Assert.AreEqual(500000, state.Character.MoneyMinor);
			Assert.IsEmpty(state.Businesses.OwnedBusinesses);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void BusinessOwnershipSnapshot_RejectsInvalidBoundaryValuesAndDuplicateIds()
		{
			ContentId businessId = ContentId.Create("classic.business.01");
			ContentId ownerId = BusinessSnapshot.PlayerOwnerId;

			Assert.Throws<ArgumentOutOfRangeException>(() => new BusinessOwnershipSnapshot(businessId, 0, ownerId, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new BusinessOwnershipSnapshot(businessId, 1, ownerId, -1));
			Assert.Throws<ArgumentException>(() => new BusinessOwnershipSnapshot(businessId, 1, default, 0));
			BusinessOwnershipSnapshot ownership = new BusinessOwnershipSnapshot(businessId, 1, ownerId, 0);

			Assert.Throws<ArgumentException>(() => new BusinessSnapshot(new[] { ownership, ownership }));
		}
	}
}