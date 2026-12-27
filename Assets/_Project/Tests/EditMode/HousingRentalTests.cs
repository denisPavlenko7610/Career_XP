using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class HousingRentalTests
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
				() => new HousingChangeCommandHandler(null, catalog.Housing));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullHousing_ThrowsArgumentNullException()
		{
			GameState state = CreateState(0);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new HousingChangeCommandHandler(state, null));

			Assert.AreEqual("housing", exception.ParamName);
		}

		[Test]
		public void Handle_RentWithExactFunds_ChargesFirstMonthAndSchedulesNextPayment()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(rental.RentMinorMonthly);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);
			ChangeHousingCommand command = new ChangeHousingCommand(rental.Id, Guid.NewGuid());

			CommandResult result = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(-rental.RentMinorMonthly, result.MoneyDeltaMinor);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(rental.Id, state.Housing.ActiveHousingId);
			Assert.AreEqual(rental.RentMinorMonthly, state.Housing.MonthlyRentMinor);
			Assert.AreEqual(480 + state.Clock.Calendar.MinutesPerMonth, state.Housing.NextRentPaymentMinute);
			FinancialTransactionSnapshot transaction = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(command.OperationId.ToString("N"), transaction.OperationId);
			Assert.AreEqual(FinancialTransactionType.Expense, transaction.Type);
			Assert.AreEqual("finance.journal.source.housing_rent", transaction.SourceKey);
			Assert.AreEqual(-rental.RentMinorMonthly, transaction.WalletDeltaCents);

			CommandResult replay = new HousingChangeCommandHandler(state, catalog.Housing).Handle(command);

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_OneCentShort_RefusesWithoutChangingHousingOrWallet()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(rental.RentMinorMonthly - 1);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);

			CommandResult result = handler.Handle(new ChangeHousingCommand(rental.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(rental.RentMinorMonthly - 1, state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsFalse(state.Housing.HasRental);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_ChangingToBasicHousing_CancelsFutureRentWithoutRefund()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			HousingDefinition basicHousing = catalog.Housing.Get(ContentId.Create(HousingSnapshot.BasicHousingIdValue));
			GameState state = CreateState(rental.RentMinorMonthly + 500);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);
			handler.Handle(new ChangeHousingCommand(rental.Id, Guid.NewGuid()));

			CommandResult result = handler.Handle(new ChangeHousingCommand(basicHousing.Id, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(500, state.Character.MoneyMinor);
			Assert.AreEqual(basicHousing.Id, state.Housing.ActiveHousingId);
			Assert.IsFalse(state.Housing.HasRental);
			Assert.AreEqual(0, state.Housing.NextRentPaymentMinute);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_PurchaseAddressIsNotAvailableUntilOwned()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition purchase = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			GameState state = CreateState(purchase.PurchaseMinor);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);

			CommandResult result = handler.Handle(new ChangeHousingCommand(purchase.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.HousingNotAvailable, result.Status);
			Assert.AreEqual(purchase.PurchaseMinor, state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_UnknownAddress_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(50000);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);
			long startingMoney = state.Character.MoneyMinor;

			CommandResult result = handler.Handle(new ChangeHousingCommand(ContentId.Create("classic.housing.unknown"), Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.UnknownHousing, result.Status);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_NextPaymentDateOverflow_RefusesBeforeCharging()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(rental.RentMinorMonthly + 500);
			state.Clock.Restore(long.MaxValue - state.Clock.Calendar.MinutesPerMonth + 1);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);

			CommandResult result = handler.Handle(new ChangeHousingCommand(rental.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.ClockLimitExceeded, result.Status);
			Assert.AreEqual(rental.RentMinorMonthly + 500, state.Character.MoneyMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public async Task Rent_AutosavesAndReloadsActiveAddressAndDueDate()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition rental = catalog.Housing.Get(ContentId.Create("classic.housing.02"));
			GameState state = CreateState(rental.RentMinorMonthly + 500);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 73, 1));
			InMemorySavePort rawSavePort = new InMemorySavePort();
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(rawSavePort);
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, catalog.Housing);
			AutoSaveCommandResult commandResult = await autoSave.HandleAsync(
				session,
				handler,
				new ChangeHousingCommand(rental.Id, Guid.NewGuid()));
			SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

			Assert.IsTrue(commandResult.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, commandResult.SaveStatus);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(rental.Id, loaded.Data.Housing.ActiveHousingId);
			Assert.AreEqual(rental.RentMinorMonthly, loaded.Data.Housing.MonthlyRentMinor);
			Assert.AreEqual(480 + state.Clock.Calendar.MinutesPerMonth, loaded.Data.Housing.NextRentPaymentMinute);
			Assert.AreEqual(500, loaded.Data.Character.Money.Cents);
		}
	}
}