using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CoursePurchaseTests
	{
		private sealed class GameDataSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));
			}
		}

		private static ClassicCatalog LoadCatalog()
		{
			GameDataSource source = new GameDataSource();
			ClassicCatalogProvider provider = new ClassicCatalogProvider(source);
			provider.LoadAsync().GetAwaiter().GetResult();

			return provider.Catalog;
		}

		private static GameState CreateState(ClassicCatalog catalog, long moneyMinor)
		{
			CourseState courses = new CourseState(catalog.Courses);
			SoftwareState software = new SoftwareState(catalog.Software);
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 73, software: software, courses: courses);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception =
				Assert.Throws<ArgumentNullException>(() => _ = new CoursePurchaseCommandHandler(null, catalog.Courses));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullCourses_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 0);

			ArgumentNullException exception =
				Assert.Throws<ArgumentNullException>(() => _ = new CoursePurchaseCommandHandler(state, null));

			Assert.AreEqual("courses", exception.ParamName);
		}

		[Test]
		public void Catalog_LoadsAllCourseDefinitionsAndTheirPrices()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition csharp = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));

			Assert.AreEqual(15, catalog.Courses.Count);
			Assert.AreEqual(4000, csharp.CostMinor);
			Assert.AreEqual(60, csharp.BlockMinutes);
		}

		[Test]
		public void Handle_ExactFundsAndRepeatedTap_ChargeOnlyOnceAndKeepCompletionSeparate()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(state, catalog.Courses);
			Guid operationId = Guid.NewGuid();
			CoursePurchaseCommand command = new CoursePurchaseCommand(course.Id, operationId);

			CommandResult result = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(-course.CostMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.IsTrue(state.Courses.HasCourse(course.Id));
			Assert.AreEqual(1, state.Courses.OwnedCount);
			FinancialTransactionSnapshot entry = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(operationId.ToString("N"), entry.OperationId);
			Assert.AreEqual(FinancialTransactionType.Expense, entry.Type);
			Assert.AreEqual(-course.CostMinor, entry.WalletDeltaCents);
			CollectionAssert.IsEmpty(state.Career.Capture().CompletedCourseIds);
			Assert.AreEqual(480, state.Clock.TotalMinutes);

			CommandResult replay = handler.Handle(command);
			CommandResult secondPurchase = handler.Handle(new CoursePurchaseCommand(course.Id, Guid.NewGuid()));

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(CommandStatus.CourseAlreadyOwned, secondPurchase.Status);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(1, state.Courses.OwnedCount);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_OneCentShort_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor - 1);
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(state, catalog.Courses);

			CommandResult result = handler.Handle(new CoursePurchaseCommand(course.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(course.CostMinor - 1, state.Character.MoneyMinor);
			Assert.IsFalse(state.Courses.HasCourse(course.Id));
			Assert.AreEqual(0, state.Courses.OwnedCount);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_UnknownCourse_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 5000);
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(state, catalog.Courses);
			long startingMoney = state.Character.MoneyMinor;

			CommandResult result = handler.Handle(new CoursePurchaseCommand(ContentId.Create("classic.course.unknown"), Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.UnknownCourse, result.Status);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Courses.OwnedCount);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Handle_ZeroCostCourse_PurchasesWithoutChangingBalance()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.basics"));
			GameState state = CreateState(catalog, 0);
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(state, catalog.Courses);

			CommandResult result = handler.Handle(new CoursePurchaseCommand(course.Id, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(0, result.MoneyDeltaMinor);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.IsTrue(state.Courses.HasCourse(course.Id));
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public async Task Purchase_AutosavesAndReloadPreventsSecondCharge()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor + 300);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 73, 1));
			InMemorySavePort rawSavePort = new InMemorySavePort();
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(rawSavePort);
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(state, catalog.Courses);
			Guid operationId = Guid.NewGuid();
			AutoSaveCommandResult purchase = await autoSave.HandleAsync(
				session,
				handler,
				new CoursePurchaseCommand(course.Id, operationId));
			SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

			Assert.IsTrue(purchase.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, purchase.SaveStatus);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			CollectionAssert.AreEqual(new[] { course.Id }, loaded.Data.Courses.OwnedCourseIds);
			CollectionAssert.IsEmpty(loaded.Data.Career.CompletedCourseIds);

			GameState restoredState = CreateState(catalog, loaded.Data.Character.Money.Cents);
			restoredState.Restore(new GameStateSnapshot(
				loaded.Data.Character,
				loaded.Data.TotalMinutes,
				loaded.Data.RandomState,
				loaded.Data.PcRating,
				loaded.Data.Career,
				loaded.Data.Equipment,
				loaded.Data.Software,
				loaded.Data.Courses,
				financialJournal: loaded.Data.FinancialJournal,
				processedOperationIds: loaded.Data.ProcessedOperationIds));
			CoursePurchaseCommandHandler restoredHandler = new CoursePurchaseCommandHandler(restoredState, catalog.Courses);
			long restoredMoney = restoredState.Character.MoneyMinor;
			CommandResult repeatedPurchase = restoredHandler.Handle(new CoursePurchaseCommand(course.Id, operationId));

			Assert.IsTrue(repeatedPurchase.IsReplay);
			Assert.AreEqual(restoredMoney, restoredState.Character.MoneyMinor);
			Assert.IsTrue(restoredState.Courses.HasCourse(course.Id));
		}
	}
}