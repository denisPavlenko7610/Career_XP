using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class HousingSaleTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, 480);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 97);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new HousingSaleCommandHandler(null, catalog.Housing));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullHousing_ThrowsArgumentNullException()
		{
			GameState state = CreateState(0);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new HousingSaleCommandHandler(state, null));

			Assert.AreEqual("housing", exception.ParamName);
		}

		[Test]
		public void Handle_ConfirmedSaleAfterPurchase_ReturnsConfiguredValueWithoutProfit()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			long startingMoney = home.PurchaseMinor + 500;
			GameState state = CreateState(startingMoney);
			HousingPurchaseCommandHandler purchaseHandler = new HousingPurchaseCommandHandler(state, catalog.Housing);
			HousingSaleCommandHandler saleHandler = new HousingSaleCommandHandler(state, catalog.Housing);
			CommandResult purchase = purchaseHandler.Handle(new PurchaseHousingCommand(home.Id, true, Guid.NewGuid()));
			Guid saleOperationId = Guid.NewGuid();

			CommandResult sale = saleHandler.Handle(new SellHousingCommand(home.Id, true, saleOperationId));

			Assert.IsTrue(purchase.Succeeded);
			Assert.IsTrue(sale.Succeeded);
			Assert.AreEqual(home.GetResaleValueMinor(), sale.MoneyDeltaMinor);
			Assert.Less(state.Character.MoneyMinor, startingMoney);
			Assert.AreEqual(500 + home.GetResaleValueMinor(), state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsFalse(state.Housing.Owns(home.Id));
			Assert.IsFalse(state.Housing.HasRental);
			Assert.AreEqual(2, state.FinancialJournal.Capture().Entries.Count);
			Assert.AreEqual("finance.journal.source.housing_sale", state.FinancialJournal.Capture().Entries[1].SourceKey);

			CommandResult replay = new HousingSaleCommandHandler(state, catalog.Housing)
				.Handle(new SellHousingCommand(home.Id, true, saleOperationId));

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(2, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_UnconfirmedSale_LeavesStateUntouchedAndCanBeConfirmedWithSameId()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(home.PurchaseMinor);
			new HousingPurchaseCommandHandler(state, catalog.Housing)
				.Handle(new PurchaseHousingCommand(home.Id, true, Guid.NewGuid()));
			HousingSaleCommandHandler handler = new HousingSaleCommandHandler(state, catalog.Housing);
			Guid operationId = Guid.NewGuid();

			CommandResult cancelled = handler.Handle(new SellHousingCommand(home.Id, false, operationId));

			Assert.AreEqual(CommandStatus.HousingSaleCancelled, cancelled.Status);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(home.Id, state.Housing.ActiveHousingId);
			Assert.IsTrue(state.Housing.Owns(home.Id));
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);

			CommandResult confirmed = handler.Handle(new SellHousingCommand(home.Id, true, operationId));

			Assert.IsTrue(confirmed.Succeeded);
			Assert.AreEqual(home.GetResaleValueMinor(), state.Character.MoneyMinor);
			Assert.IsFalse(state.Housing.Owns(home.Id));
		}

		[Test]
		public void Handle_UnownedAndWalletOverflowSales_AreRefusedAtomically()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(home.PurchaseMinor);
			HousingSaleCommandHandler handler = new HousingSaleCommandHandler(state, catalog.Housing);

			CommandResult unowned = handler.Handle(new SellHousingCommand(home.Id, true, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.HousingNotOwned, unowned.Status);
			Assert.AreEqual(home.PurchaseMinor, state.Character.MoneyMinor);

			new HousingPurchaseCommandHandler(state, catalog.Housing)
				.Handle(new PurchaseHousingCommand(home.Id, true, Guid.NewGuid()));
			state.Character.Wallet.Restore(Money.FromCents(long.MaxValue));

			CommandResult overflow = handler.Handle(new SellHousingCommand(home.Id, true, Guid.NewGuid()));
			CommandResult rentalSale = handler.Handle(new SellHousingCommand(rental.Id, true, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.WalletLimitExceeded, overflow.Status);
			Assert.AreEqual(CommandStatus.HousingNotOwned, rentalSale.Status);
			Assert.AreEqual(long.MaxValue, state.Character.MoneyMinor);
			Assert.AreEqual(home.Id, state.Housing.ActiveHousingId);
			Assert.IsTrue(state.Housing.Owns(home.Id));
		}

		[Test]
		public void Definition_ResaleValueRoundsDownAndRejectsUnprofitableCoefficient()
		{
			HousingDefinition definition = new HousingDefinition(
				ContentId.Create("test.housing.resale"),
				"test.housing.resale.name",
				HousingOwnershipType.Purchase,
				3,
				0,
				50,
				3333,
				1);

			Assert.AreEqual(0, definition.GetResaleValueMinor());
			Assert.Throws<ArgumentException>(() => new HousingDefinition(
				ContentId.Create("test.housing.invalid-resale"),
				"test.housing.invalid-resale.name",
				HousingOwnershipType.Purchase,
				1,
				0,
				50,
				10000,
				1));
			Assert.Throws<ArgumentException>(() => new HousingDefinition(
				ContentId.Create("test.housing.negative-maintenance"),
				"test.housing.negative-maintenance.name",
				HousingOwnershipType.Purchase,
				1,
				0,
				50,
				4000,
				-1));
		}

		[Test]
		public async Task Sale_AutosavesAndReloadsOwnedAndActiveHousing()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(home.PurchaseMinor + 500);
			new HousingPurchaseCommandHandler(state, catalog.Housing)
				.Handle(new PurchaseHousingCommand(home.Id, true, Guid.NewGuid()));

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 97, 1));
				InMemorySavePort rawSavePort = new InMemorySavePort();
				GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(rawSavePort);
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				HousingSaleCommandHandler handler = new HousingSaleCommandHandler(state, catalog.Housing);
				Guid operationId = Guid.NewGuid();
				AutoSaveCommandResult commandResult = await autoSave.HandleAsync(
					session,
					handler,
					new SellHousingCommand(home.Id, true, operationId));
				SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

				Assert.IsTrue(commandResult.CommandResult.Succeeded);
				Assert.AreEqual(SaveStatus.Succeeded, commandResult.SaveStatus);
				Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
				Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, loaded.Data.Housing.ActiveHousingId.Value);
				Assert.IsEmpty(loaded.Data.Housing.OwnedHousingIds);
				Assert.AreEqual(500 + home.GetResaleValueMinor(), loaded.Data.Character.Money.Cents);

				GameState restoredState = CreateState(loaded.Data.Character.Money.Cents);
				restoredState.Restore(new GameStateSnapshot(
					loaded.Data.Character,
					loaded.Data.TotalMinutes,
					loaded.Data.RandomState,
					bank: loaded.Data.Bank,
					financialJournal: loaded.Data.FinancialJournal,
					housing: loaded.Data.Housing,
					transport: loaded.Data.Transport,
					businesses: loaded.Data.Businesses,
					corporation: loaded.Data.Corporation,
					processedOperationIds: loaded.Data.ProcessedOperationIds));
				CommandResult replay = new HousingSaleCommandHandler(restoredState, catalog.Housing)
					.Handle(new SellHousingCommand(home.Id, true, operationId));

				Assert.IsTrue(replay.IsReplay);
				Assert.AreEqual(500 + home.GetResaleValueMinor(), restoredState.Character.MoneyMinor);
				Assert.AreEqual(loaded.Data.FinancialJournal.Entries.Count, restoredState.FinancialJournal.Capture().Entries.Count);
			}
		}
	}
}