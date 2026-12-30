using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class AutoSaveCommandServiceTests
	{
		private sealed class FakeSavePort : IGameSessionSavePort
		{
			public readonly Queue<SaveResult<GameSessionSaveData>> SaveResults = new Queue<SaveResult<GameSessionSaveData>>();
			public TaskCompletionSource<SaveResult<GameSessionSaveData>> PendingSave;
			public readonly List<GameSessionSaveData> SavedData = new List<GameSessionSaveData>();

			public int SaveCalls { get; private set; }

			public GameSessionSaveData LastData { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(System.Threading.CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(System.Threading.CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, System.Threading.CancellationToken cancellationToken = default)
			{
				SaveCalls++;
				LastData = data;
				SavedData.Add(data);

				if (PendingSave != null)
				{
					return PendingSave.Task;
				}

				SaveResult<GameSessionSaveData> result = SaveResults.Count == 0
					? SaveResult<GameSessionSaveData>.Success(null)
					: SaveResults.Dequeue();

				return Task.FromResult(result);
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(System.Threading.CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		private sealed class TestCommandHandler : ISessionCommandHandler<bool>
		{
			public TestCommandHandler(GameState state)
			{
				State = state;
			}

			public GameState State { get; }

			public CommandResult Handle(bool succeeds)
			{
				if (!succeeds)
				{
					return CommandResult.Refused(CommandStatus.RequirementNotMet, RequirementFailure.NotEnoughMoney, default, State.Clock.TotalMinutes);
				}

				return CommandResult.Success(State.Clock.TotalMinutes);
			}
		}

		private static ClassicCatalog _catalog;

		private static ClassicCatalog Catalog
		{
			get
			{
				if (_catalog == null)
				{
					_catalog = new ClassicCatalogLoader(Read).Load();
				}

				return _catalog;
			}
		}

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame(long money = 15000)
		{
			PcEquipmentState equipment = new PcEquipmentState(Catalog.Equipment.All);

			foreach (PcEquipmentDefinition item in Catalog.Equipment.All)
			{
				if (item.Tier == 1)
				{
					equipment.TryAddOwnedItem(item);
					equipment.Equip(item.Slot, item.Id);
				}
			}

			return GameState.StartNew(
				new StartingConfig(money, 0, 0, 80, 85, 480),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				1,
				equipment);
		}

		private static GameSession CreateSession(GameState state)
		{
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 1, 1));

			return session;
		}

		private static PerformActionCommand CreateCommand(string actionId, Guid operationId)
		{
			ActionDefinition action = Catalog.Actions.Get(ContentId.Create(actionId));

			return new PerformActionCommand(action.Id, action.DurationMinutes, operationId);
		}

		[TestCase(false, 0)]
		[TestCase(true, 1)]
		public async Task HandleAsync_CustomCommand_SavesOnlySuccess(bool succeeds, int expectedSaves)
		{
			GameState state = NewGame();
			using GameSession session = CreateSession(state);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(session, new TestCommandHandler(state), succeeds);

			Assert.AreEqual(succeeds, result.CommandResult.Succeeded);
			Assert.AreEqual(expectedSaves, savePort.SaveCalls);
			Assert.AreEqual(expectedSaves, session.Revision);
		}

		[Test]
		public void Constructor_NullSavePort_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new AutoSaveCommandService(null));

			Assert.AreEqual("savePort", exception.ParamName);
		}

		[Test]
		public void SaveChangeAsync_NullSession_ThrowsArgumentNullException()
		{
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.SaveChangeAsync(null));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public async Task SaveChangeAsync_ActiveSession_SavesSnapshotAndNotifiesStateChanged()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			int stateChangedCount = 0;
			session.StateChanged += () => stateChangedCount++;

			SaveStatus? saveStatus = await service.SaveChangeAsync(session);

			Assert.AreEqual(SaveStatus.Succeeded, saveStatus);
			Assert.AreEqual(1, session.Revision);
			Assert.AreEqual(1, stateChangedCount);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(15000, savePort.LastData.Character.Money.Cents);
		}

		[Test]
		public async Task SaveChangeAsync_FailedSave_ReturnsFailedStatus()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			FakeSavePort savePort = new FakeSavePort();
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed));
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			SaveStatus? saveStatus = await service.SaveChangeAsync(session);

			Assert.AreEqual(SaveStatus.Failed, saveStatus);
			Assert.AreEqual(1, session.Revision);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(15000, savePort.LastData.Character.Money.Cents);
		}

		[Test]
		public void Begin_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, CreateCommand("classic.action.simple_order", Guid.NewGuid())));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void Begin_NullHandler_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, CreateCommand("classic.action.simple_order", Guid.NewGuid())));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void Begin_SessionHasNoState_ThrowsInvalidOperationException()
		{
			GameState state = NewGame();
			GameSession session = new GameSession();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, CreateCommand("classic.action.simple_order", Guid.NewGuid())));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void Begin_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			ActionCommandHandler handler = new ActionCommandHandler(NewGame(), Catalog.Actions);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, CreateCommand("classic.action.simple_order", Guid.NewGuid())));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginPromotion_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			PromotionCommandHandler handler = new PromotionCommandHandler(state, Catalog.Ranks);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid())));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginPromotion_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid())));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginPromotion_SessionHasNoState_ThrowsInvalidOperationException()
		{
			GameState state = NewGame();
			GameSession session = new GameSession();
			PromotionCommandHandler handler = new PromotionCommandHandler(state, Catalog.Ranks);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid())));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginPromotion_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			PromotionCommandHandler handler = new PromotionCommandHandler(NewGame(), Catalog.Ranks);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid())));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginGigWork_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, Catalog.Gigs, Catalog.Ranks);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, new PerformGigCommand(ContentId.Create("classic.gig.01"), Guid.NewGuid())));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginGigWork_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, new PerformGigCommand(ContentId.Create("classic.gig.01"), Guid.NewGuid())));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginGigWork_SessionHasNoState_ThrowsInvalidOperationException()
		{
			GameState state = NewGame();
			GameSession session = new GameSession();
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, Catalog.Gigs, Catalog.Ranks);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, new PerformGigCommand(ContentId.Create("classic.gig.01"), Guid.NewGuid())));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginGigWork_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			GigWorkCommandHandler handler = new GigWorkCommandHandler(NewGame(), Catalog.Gigs, Catalog.Ranks);
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, new PerformGigCommand(ContentId.Create("classic.gig.01"), Guid.NewGuid())));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginPcEquipmentTrade_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(state, Catalog.Equipment);
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				ContentId.Create("classic.pc.cpu.2"),
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginPcEquipmentTrade_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				ContentId.Create("classic.pc.cpu.2"),
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginPcEquipmentTrade_SessionHasNoState_ThrowsInvalidOperationException()
		{
			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(NewGame(), Catalog.Equipment);
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				ContentId.Create("classic.pc.cpu.2"),
				Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginPcEquipmentTrade_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(NewGame(), Catalog.Equipment);
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				ContentId.Create("classic.pc.cpu.2"),
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginSoftwarePurchase_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, Catalog.Software);
			SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(
				ContentId.Create("classic.software.editor"),
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginSoftwarePurchase_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(
				ContentId.Create("classic.software.editor"),
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginSoftwarePurchase_SessionHasNoState_ThrowsInvalidOperationException()
		{
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(NewGame(), Catalog.Software);
			SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(
				ContentId.Create("classic.software.editor"),
				Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginSoftwarePurchase_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(NewGame(), Catalog.Software);
			SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(
				ContentId.Create("classic.software.editor"),
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginCoursePurchase_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(state, Catalog.Courses);
			CoursePurchaseCommand command = new CoursePurchaseCommand(ContentId.Create("classic.course.csharp"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginCoursePurchase_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			CoursePurchaseCommand command = new CoursePurchaseCommand(ContentId.Create("classic.course.csharp"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginCoursePurchase_SessionHasNoState_ThrowsInvalidOperationException()
		{
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(NewGame(), Catalog.Courses);
			CoursePurchaseCommand command = new CoursePurchaseCommand(ContentId.Create("classic.course.csharp"), Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginCoursePurchase_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			CoursePurchaseCommandHandler handler = new CoursePurchaseCommandHandler(NewGame(), Catalog.Courses);
			CoursePurchaseCommand command = new CoursePurchaseCommand(ContentId.Create("classic.course.csharp"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginHousingChange_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(state, Catalog.Housing);
			ChangeHousingCommand command = new ChangeHousingCommand(ContentId.Create("classic.housing.06"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginHousingChange_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			ChangeHousingCommand command = new ChangeHousingCommand(ContentId.Create("classic.housing.06"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginHousingChange_SessionHasNoState_ThrowsInvalidOperationException()
		{
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(NewGame(), Catalog.Housing);
			ChangeHousingCommand command = new ChangeHousingCommand(ContentId.Create("classic.housing.06"), Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginHousingChange_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			HousingChangeCommandHandler handler = new HousingChangeCommandHandler(NewGame(), Catalog.Housing);
			ChangeHousingCommand command = new ChangeHousingCommand(ContentId.Create("classic.housing.06"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginHousingPurchase_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(state, Catalog.Housing);
			PurchaseHousingCommand command = new PurchaseHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginHousingPurchase_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			PurchaseHousingCommand command = new PurchaseHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginHousingPurchase_SessionHasNoState_ThrowsInvalidOperationException()
		{
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(NewGame(), Catalog.Housing);
			PurchaseHousingCommand command = new PurchaseHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginHousingPurchase_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			HousingPurchaseCommandHandler handler = new HousingPurchaseCommandHandler(NewGame(), Catalog.Housing);
			PurchaseHousingCommand command = new PurchaseHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginBusinessPurchase_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			BusinessPurchaseCommandHandler handler = new BusinessPurchaseCommandHandler(state, Catalog.Businesses, Catalog.Ranks);
			PurchaseBusinessCommand command = new PurchaseBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginBusinessPurchase_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			PurchaseBusinessCommand command = new PurchaseBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginBusinessPurchase_SessionHasNoState_ThrowsInvalidOperationException()
		{
			BusinessPurchaseCommandHandler handler = new BusinessPurchaseCommandHandler(NewGame(), Catalog.Businesses, Catalog.Ranks);
			PurchaseBusinessCommand command = new PurchaseBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginBusinessPurchase_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			BusinessPurchaseCommandHandler handler = new BusinessPurchaseCommandHandler(NewGame(), Catalog.Businesses, Catalog.Ranks);
			PurchaseBusinessCommand command = new PurchaseBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginBusinessUpgrade_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, Catalog.Businesses);
			UpgradeBusinessCommand command = new UpgradeBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginBusinessUpgrade_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			UpgradeBusinessCommand command = new UpgradeBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginBusinessUpgrade_SessionHasNoState_ThrowsInvalidOperationException()
		{
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(NewGame(), Catalog.Businesses);
			UpgradeBusinessCommand command = new UpgradeBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginBusinessUpgrade_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(NewGame(), Catalog.Businesses);
			UpgradeBusinessCommand command = new UpgradeBusinessCommand(ContentId.Create("classic.business.01"), Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginOpenCorporation_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Catalog.CorporationRequirements);
			OpenCorporationCommand command = new OpenCorporationCommand(Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginOpenCorporation_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			OpenCorporationCommand command = new OpenCorporationCommand(Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginOpenCorporation_SessionHasNoState_ThrowsInvalidOperationException()
		{
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(NewGame(), Catalog.CorporationRequirements);
			OpenCorporationCommand command = new OpenCorporationCommand(Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginOpenCorporation_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(NewGame(), Catalog.CorporationRequirements);
			OpenCorporationCommand command = new OpenCorporationCommand(Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginHousingSale_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			HousingSaleCommandHandler handler = new HousingSaleCommandHandler(state, Catalog.Housing);
			SellHousingCommand command = new SellHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginHousingSale_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			SellHousingCommand command = new SellHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginHousingSale_SessionHasNoState_ThrowsInvalidOperationException()
		{
			HousingSaleCommandHandler handler = new HousingSaleCommandHandler(NewGame(), Catalog.Housing);
			SellHousingCommand command = new SellHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginHousingSale_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			HousingSaleCommandHandler handler = new HousingSaleCommandHandler(NewGame(), Catalog.Housing);
			SellHousingCommand command = new SellHousingCommand(ContentId.Create("classic.housing.06"), true, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginTransportTrade_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			TransportTradeCommandHandler handler = new TransportTradeCommandHandler(state, Catalog.Transports);
			TransportTradeCommand command = new TransportTradeCommand(
				ContentId.Create("classic.transport.01"),
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginTransportTrade_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			TransportTradeCommand command = new TransportTradeCommand(
				ContentId.Create("classic.transport.01"),
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginTransportTrade_SessionHasNoState_ThrowsInvalidOperationException()
		{
			TransportTradeCommandHandler handler = new TransportTradeCommandHandler(NewGame(), Catalog.Transports);
			TransportTradeCommand command = new TransportTradeCommand(
				ContentId.Create("classic.transport.01"),
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginTransportTrade_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			TransportTradeCommandHandler handler = new TransportTradeCommandHandler(NewGame(), Catalog.Transports);
			TransportTradeCommand command = new TransportTradeCommand(
				ContentId.Create("classic.transport.01"),
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginCourseStudy_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, Catalog.Courses);
			CourseStudyCommand command = new CourseStudyCommand(default, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginCourseStudy_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			CourseStudyCommand command = new CourseStudyCommand(default, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginCourseStudy_SessionHasNoState_ThrowsInvalidOperationException()
		{
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(NewGame(), Catalog.Courses);
			CourseStudyCommand command = new CourseStudyCommand(default, Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginCourseStudy_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(NewGame(), Catalog.Courses);
			CourseStudyCommand command = new CourseStudyCommand(default, Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginBankTransfer_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "100", Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginBankTransfer_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "100", Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginBankTransfer_SessionHasNoState_ThrowsInvalidOperationException()
		{
			BankTransferCommandHandler handler = new BankTransferCommandHandler(NewGame());
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "100", Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginBankTransfer_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			BankTransferCommandHandler handler = new BankTransferCommandHandler(NewGame());
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "100", Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginTournamentPlay_NullSession_ThrowsArgumentNullException()
		{
			GameState state = NewGame();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(
				state,
				Catalog.Tournaments,
				Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(
				ContentId.Create("classic.tournament.1"),
				new TournamentAnswer[0],
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(null, handler, command));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void BeginTournamentPlay_NullHandler_ThrowsArgumentNullException()
		{
			GameSession session = CreateSession(NewGame());
			TournamentPlayCommand command = new TournamentPlayCommand(
				ContentId.Create("classic.tournament.1"),
				new TournamentAnswer[0],
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => service.Begin(session, (TournamentPlayCommandHandler)null, command));

			Assert.AreEqual("handler", exception.ParamName);
		}

		[Test]
		public void BeginTournamentPlay_SessionHasNoState_ThrowsInvalidOperationException()
		{
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(
				NewGame(),
				Catalog.Tournaments,
				Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(
				ContentId.Create("classic.tournament.1"),
				new TournamentAnswer[0],
				Guid.NewGuid());
			GameSession session = new GameSession();
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public void BeginTournamentPlay_HandlerUsesDifferentState_ThrowsInvalidOperationException()
		{
			GameSession session = CreateSession(NewGame());
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(
				NewGame(),
				Catalog.Tournaments,
				Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(
				ContentId.Create("classic.tournament.1"),
				new TournamentAnswer[0],
				Guid.NewGuid());
			AutoSaveCommandService service = new AutoSaveCommandService(new FakeSavePort());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.Begin(session, handler, command));

			Assert.AreEqual("The command handler must use the active session state", exception.Message);
		}

		[Test]
		public async Task SuccessfulCommand_SavesCommittedState()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.IsFalse(result.HasSaveWarning);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(16200, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(10, savePort.LastData.Character.Xp);
			Assert.AreEqual(540, savePort.LastData.TotalMinutes);
		}

		[Test]
		public async Task SuccessfulBankTransfer_SavesBothAccountBalances()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "250", Guid.NewGuid());

			AutoSaveCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(14750, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(250, savePort.LastData.Bank.DepositBalance.Cents);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task RefusedBankTransfer_DoesNotSaveOrMutateAccounts()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "15001", Guid.NewGuid());

			AutoSaveCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.CommandResult.Status);
			Assert.IsFalse(result.SaveStatus.HasValue);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(15000, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(0, state.Bank.DepositBalance.Cents);
		}

		[Test]
		public async Task SuccessfulEquipmentPurchase_SavesBalanceAndLoadout()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			PcEquipmentDefinition cpuUpgrade = Catalog.Equipment.Get(ContentId.Create("classic.pc.cpu.2"));
			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(state, Catalog.Equipment);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				cpuUpgrade.Id,
				Guid.NewGuid());

			AutoSaveCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(8750, savePort.LastData.Character.Money.Cents);
			CollectionAssert.Contains(savePort.LastData.Equipment.OwnedItemIds, cpuUpgrade.Id);
			CollectionAssert.Contains(savePort.LastData.Equipment.EquippedItemIds, cpuUpgrade.Id);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulBusinessPurchase_SavesOwnershipAndPurchaseExpense()
		{
			BusinessDefinition business = Catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = NewGame(business.SetupCostMinor);
			state.Career.Restore(new CareerProgressionSnapshot(business.RequiredRankId, new ContentId[0], 0));
			GameSession session = CreateSession(state);
			BusinessPurchaseCommandHandler handler = new BusinessPurchaseCommandHandler(state, Catalog.Businesses, Catalog.Ranks);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(0, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(1, savePort.LastData.Businesses.OwnedBusinesses.Count);
			Assert.AreEqual(business.Id, savePort.LastData.Businesses.OwnedBusinesses[0].BusinessId);
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerId, savePort.LastData.Businesses.OwnedBusinesses[0].OwnerId);
			Assert.AreEqual(1, savePort.LastData.FinancialJournal.Entries.Count);
			Assert.AreEqual("finance.journal.source.business_purchase", savePort.LastData.FinancialJournal.Entries[0].SourceKey);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulBusinessUpgrade_SavesNewLevelAndUpgradeExpense()
		{
			BusinessDefinition business = Catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			long upgradeCostMinor = business.GetUpgradeCostMinor(2);
			GameState state = NewGame(upgradeCostMinor);
			state.Businesses.TryPurchase(business.Id, BusinessSnapshot.PlayerOwnerId, 0);
			GameSession session = CreateSession(state);
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, Catalog.Businesses);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new UpgradeBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(0, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(2, savePort.LastData.Businesses.OwnedBusinesses[0].Level);
			Assert.AreEqual(1, savePort.LastData.FinancialJournal.Entries.Count);
			Assert.AreEqual("finance.journal.source.business_upgrade", savePort.LastData.FinancialJournal.Entries[0].SourceKey);
			Assert.AreEqual(upgradeCostMinor, savePort.LastData.FinancialJournal.Entries[0].AmountCents);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulCorporationOpening_SavesCreatedMilestone()
		{
			GameState state = NewGame(Catalog.CorporationRequirements.MinimumCapitalMinor);
			state.Businesses.TryPurchase(ContentId.Create("classic.business.01"), BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			state.Businesses.TryPurchase(ContentId.Create("classic.business.02"), BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			state.Businesses.TryPurchase(ContentId.Create("classic.business.03"), BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			GameSession session = CreateSession(state);
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Catalog.CorporationRequirements);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new OpenCorporationCommand(Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.IsTrue(savePort.LastData.Corporation.IsCreated);
			Assert.AreEqual(state.Clock.TotalMinutes, savePort.LastData.Corporation.CreatedAtMinute);
			Assert.AreEqual(Catalog.CorporationRequirements.MinimumCapitalMinor, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulPromotion_SavesCommittedCareerRank()
		{
			GameState state = NewGame();
			state.Character.AddXp(80);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			GameSession session = CreateSession(state);
			PromotionCommandHandler handler = new PromotionCommandHandler(state, Catalog.Ranks);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual("classic.rank.02", savePort.LastData.Career.CurrentRankId.Value);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task RefusedCommand_DoesNotSaveOrMutateState()
		{
			GameState state = NewGame(299);
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.rest.3", Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.CommandResult.Status);
			Assert.IsFalse(result.SaveStatus.HasValue);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(299, state.Character.MoneyMinor);
		}

		[Test]
		public async Task FailedSave_RetrySameOperationId_DoesNotApplyRewardTwice()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed));
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Success(null));
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			List<SaveStatus?> statuses = new List<SaveStatus?>();
			service.SaveStatusChanged += statuses.Add;
			Guid operationId = Guid.NewGuid();
			PerformActionCommand command = CreateCommand("classic.action.simple_order", operationId);

			AutoSaveCommandResult first = await service.HandleAsync(session, handler, command);
			long moneyAfterFirst = state.Character.MoneyMinor;
			long xpAfterFirst = state.Character.Xp;
			long minuteAfterFirst = state.Clock.TotalMinutes;
			AutoSaveCommandResult retry = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(first.CommandResult.Succeeded);
			Assert.IsTrue(first.HasSaveWarning);
			Assert.AreEqual(SaveStatus.Failed, first.SaveStatus);
			Assert.IsTrue(retry.CommandResult.IsReplay);
			Assert.IsTrue(retry.CommandResult.Succeeded);
			Assert.IsFalse(retry.HasSaveWarning);
			Assert.AreEqual(1, session.Revision);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreEqual(moneyAfterFirst, state.Character.MoneyMinor);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(minuteAfterFirst, state.Clock.TotalMinutes);
			CollectionAssert.AreEqual(new SaveStatus?[] { SaveStatus.Failed, SaveStatus.Succeeded }, statuses);
		}

		[Test]
		public async Task CommandWhileSavePending_IsCommittedAndSavedAfterLatestSnapshot()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort
			{
				PendingSave = new TaskCompletionSource<SaveResult<GameSessionSaveData>>()
			};
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			Task<AutoSaveCommandResult> firstTask = service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.NewGuid()));

			Assert.IsTrue(service.IsBusy);

			Task<AutoSaveCommandResult> secondTask = service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.NewGuid()));

			Assert.IsFalse(secondTask.IsCompleted);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(20, state.Character.Xp);
			Assert.AreEqual(17400, state.Character.MoneyMinor);
			Assert.AreEqual(2, session.Revision);

			savePort.PendingSave.SetResult(SaveResult<GameSessionSaveData>.Success(null));
			AutoSaveCommandResult first = await firstTask;
			AutoSaveCommandResult second = await secondTask;

			Assert.IsTrue(first.CommandResult.Succeeded);
			Assert.IsTrue(second.CommandResult.Succeeded);
			Assert.IsFalse(service.IsBusy);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreEqual(2, savePort.SavedData.Count);
			Assert.AreEqual(16200, savePort.SavedData[0].Character.Money.Cents);
			Assert.AreEqual(10, savePort.SavedData[0].Character.Xp);
			Assert.AreEqual(17400, savePort.SavedData[1].Character.Money.Cents);
			Assert.AreEqual(20, savePort.SavedData[1].Character.Xp);
		}

		[Test]
		public async Task InvalidOperationId_DoesNotSave()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.Empty));

			Assert.AreEqual(CommandStatus.InvalidOperation, result.CommandResult.Status);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
		}

		[Test]
		public async Task TournamentWin_SavesCareerAndFinancialRewards()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (QuizQuestionDefinition question in Catalog.QuizQuestions.All)
			{
				if (question.Difficulty == tournament.Difficulty && answers.Count < tournament.QuestionCount)
				{
					answers.Add(new TournamentAnswer(question.Id, question.CorrectIndex));
				}
			}

			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid());

			AutoSaveTournamentCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(result.PlayResult.Succeeded);
			Assert.IsTrue(result.PlayResult.Won);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(1, savePort.LastData.Career.TournamentWins);
			Assert.AreEqual(tournament.RewardMinor, savePort.LastData.Character.Money.Cents - 15000);
			Assert.AreEqual(tournament.RewardXp, savePort.LastData.Character.Xp);
		}

		[Test]
		public async Task TournamentWin_RetryAfterFailedSaveDoesNotAwardTwice()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (QuizQuestionDefinition question in Catalog.QuizQuestions.All)
			{
				if (question.Difficulty == tournament.Difficulty && answers.Count < tournament.QuestionCount)
				{
					answers.Add(new TournamentAnswer(question.Id, question.CorrectIndex));
				}
			}

			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			FakeSavePort savePort = new FakeSavePort();
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed));
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Success(null));
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid());

			AutoSaveTournamentCommandResult first = await service.HandleAsync(session, handler, command);
			long moneyAfterFirst = state.Character.MoneyMinor;
			long xpAfterFirst = state.Character.Xp;
			AutoSaveTournamentCommandResult retry = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(first.HasSaveWarning);
			Assert.IsTrue(retry.PlayResult.IsReplay);
			Assert.AreEqual(SaveStatus.Succeeded, retry.SaveStatus);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreEqual(moneyAfterFirst, state.Character.MoneyMinor);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(1, state.Career.TournamentWins);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}
	}
}