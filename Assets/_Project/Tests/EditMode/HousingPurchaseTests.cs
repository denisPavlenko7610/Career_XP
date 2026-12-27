using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class HousingPurchaseTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor, int startMinute = 480)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, startMinute);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 73);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new HousingPurchaseCommandHandler(null, catalog.Housing));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullHousing_ThrowsArgumentNullException()
		{
			GameState state = CreateState(0);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new HousingPurchaseCommandHandler(state, null));

			Assert.AreEqual("housing", exception.ParamName);
		}

		[Test]
		public void Handle_ConfirmedExactFundsPurchase_ActivatesAndRecordsUniqueOwnership()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(purchase.PurchaseMinor);
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, catalog.Housing);
			Guid operationId = Guid.NewGuid();

			CommandResult result = handler.Handle(new PurchaseHousingCommand(purchase.Id, true, operationId));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(-purchase.PurchaseMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(purchase.Id, state.Housing.ActiveHousingId);
			Assert.IsFalse(state.Housing.HasRental);
			CollectionAssert.AreEqual(new[] { purchase.Id }, state.Housing.OwnedHousingIds);
			FinancialTransactionSnapshot transaction = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(operationId.ToString("N"), transaction.OperationId);
			Assert.AreEqual(FinancialTransactionType.Expense, transaction.Type);
			Assert.AreEqual("finance.journal.source.housing_purchase", transaction.SourceKey);
			Assert.AreEqual(purchase.PurchaseMinor, transaction.AmountCents);
			Assert.AreEqual(-purchase.PurchaseMinor, transaction.WalletDeltaCents);

			CommandResult replay = new HousingPurchaseCommandHandler(state, catalog.Housing)
				.Handle(new PurchaseHousingCommand(purchase.Id, true, operationId));

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(1, state.Housing.OwnedHousingIds.Count);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_UnconfirmedPurchase_LeavesStateUnchangedAndCanBeConfirmedWithSameOperationId()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(purchase.PurchaseMinor);
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, catalog.Housing);
			Guid operationId = Guid.NewGuid();

			CommandResult cancelled = handler.Handle(new PurchaseHousingCommand(purchase.Id, false, operationId));

			Assert.AreEqual(CommandStatus.HousingPurchaseCancelled, cancelled.Status);
			Assert.AreEqual(purchase.PurchaseMinor, state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsEmpty(state.Housing.OwnedHousingIds);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);

			CommandResult confirmed = handler.Handle(new PurchaseHousingCommand(purchase.Id, true, operationId));

			Assert.IsTrue(confirmed.Succeeded);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			CollectionAssert.AreEqual(new[] { purchase.Id }, state.Housing.OwnedHousingIds);
		}

		[Test]
		public void Handle_AlreadyOwnedProperty_RefusesWithoutChargingAgain()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(purchase.PurchaseMinor + 500);
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, catalog.Housing);
			handler.Handle(new PurchaseHousingCommand(purchase.Id, true, Guid.NewGuid()));

			CommandResult result = handler.Handle(new PurchaseHousingCommand(purchase.Id, true, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.HousingAlreadyOwned, result.Status);
			Assert.AreEqual(500, state.Character.MoneyMinor);
			Assert.AreEqual(purchase.Id, state.Housing.ActiveHousingId);
			Assert.AreEqual(1, state.Housing.OwnedHousingIds.Count);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_OneCentShortPurchase_RefusesWithoutPartialChanges()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(purchase.PurchaseMinor - 1);
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, catalog.Housing);

			CommandResult result = handler.Handle(new PurchaseHousingCommand(purchase.Id, true, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(purchase.PurchaseMinor - 1, state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsEmpty(state.Housing.OwnedHousingIds);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_RentalCannotBePurchased()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(rental.RentMinorMonthly + 100);
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, catalog.Housing);

			CommandResult result = handler.Handle(new PurchaseHousingCommand(rental.Id, true, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.HousingNotAvailable, result.Status);
			Assert.AreEqual(rental.RentMinorMonthly + 100, state.Character.MoneyMinor);
			Assert.IsEmpty(state.Housing.OwnedHousingIds);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_OwnershipSurvivesMovingBetweenOwnedAndRentedHousing()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(purchase.PurchaseMinor + rental.RentMinorMonthly + 100);
			HousingPurchaseCommandHandler purchaseHandler = new HousingPurchaseCommandHandler(state, catalog.Housing);
			HousingChangeCommandHandler changeHandler = new HousingChangeCommandHandler(state, catalog.Housing);
			purchaseHandler.Handle(new PurchaseHousingCommand(purchase.Id, true, Guid.NewGuid()));

			CommandResult movedToRental = changeHandler.Handle(new ChangeHousingCommand(rental.Id, Guid.NewGuid()));
			CommandResult returnedToOwned = changeHandler.Handle(new ChangeHousingCommand(purchase.Id, Guid.NewGuid()));

			Assert.IsTrue(movedToRental.Succeeded);
			Assert.IsTrue(returnedToOwned.Succeeded);
			Assert.AreEqual(purchase.Id, state.Housing.ActiveHousingId);
			Assert.IsFalse(state.Housing.HasRental);
			Assert.AreEqual(100, state.Character.MoneyMinor);
			CollectionAssert.AreEqual(new[] { purchase.Id }, state.Housing.OwnedHousingIds);
		}

		[Test]
		public void PeriodScheduler_RentPaymentAndEvictionPreserveOwnedHousing()
		{
			ContentId ownedHousingId = ContentId.Create("classic.housing.06");
			HousingSnapshot rental = new HousingSnapshot(
				ContentId.Create("classic.housing.02"),
				10000,
				600,
				new[] { ownedHousingId });
			GameCalendar calendar = new GameCalendar(30);

			PeriodScheduler.Process(
				calendar,
				480,
				600,
				null,
				rental,
				Money.FromCents(10000),
				null,
				null,
				out HousingSnapshot paidHousing,
				out Money walletAfterPayment);

			Assert.AreEqual(0, walletAfterPayment.Cents);
			Assert.IsTrue(paidHousing.HasRental);
			CollectionAssert.AreEqual(new[] { ownedHousingId }, paidHousing.OwnedHousingIds);

			PeriodScheduler.Process(
				calendar,
				480,
				600,
				null,
				rental,
				Money.Zero,
				null,
				null,
				out HousingSnapshot evictedHousing,
				out Money walletAfterEviction);

			Assert.AreEqual(0, walletAfterEviction.Cents);
			Assert.IsFalse(evictedHousing.HasRental);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, evictedHousing.ActiveHousingId.Value);
			CollectionAssert.AreEqual(new[] { ownedHousingId }, evictedHousing.OwnedHousingIds);
		}

		[Test]
		public async Task Purchase_AutosavesAndReloadsOwnedAndActiveHousing()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(purchase.PurchaseMinor + 500);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 73, 1));
			InMemorySavePort rawSavePort = new InMemorySavePort();
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(rawSavePort);
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, catalog.Housing);
			AutoSaveCommandResult commandResult = await autoSave.HandleAsync(
				session,
				handler,
				new PurchaseHousingCommand(purchase.Id, true, Guid.NewGuid()));
			SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

			Assert.IsTrue(commandResult.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, commandResult.SaveStatus);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(purchase.Id, loaded.Data.Housing.ActiveHousingId);
			CollectionAssert.AreEqual(new[] { purchase.Id }, loaded.Data.Housing.OwnedHousingIds);
			Assert.IsFalse(loaded.Data.Housing.HasRental);
			Assert.AreEqual(500, loaded.Data.Character.Money.Cents);
		}
	}
}