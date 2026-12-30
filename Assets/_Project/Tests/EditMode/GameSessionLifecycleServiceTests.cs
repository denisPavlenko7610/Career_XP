using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;
using UnityEngine;

namespace CareerXP.Tests
{
	public sealed class GameSessionLifecycleServiceTests
	{
		private sealed class Probe : IDisposable
		{
			public int DisposeCount { get; private set; }

			public void Dispose()
			{
				DisposeCount++;
			}
		}

		private sealed class FakeSessionFactory : IGameSessionFactory
		{
			private readonly StartingConfig _startingConfig = new StartingConfig(15000, 4, 2, 79, 84, 480);
			private readonly NeedsConfig _needs = new NeedsConfig(3);
			private readonly GameCalendar _calendar = new GameCalendar(30);

			public Task<GameSessionState> CreateNewAsync(long seed, CancellationToken cancellationToken = default)
			{
				GameSessionState session = new GameSessionState(GameState.StartNew(_startingConfig, _needs, _calendar, seed), seed, 2);

				return Task.FromResult(session);
			}

			public Task<GameSessionState> RestoreAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
			{
				GameState state = GameState.StartNew(_startingConfig, _needs, _calendar, data.GameSeed);
				state.Restore(new GameStateSnapshot(data.Character, data.TotalMinutes, data.RandomState, data.PcRating));

				return Task.FromResult(new GameSessionState(state, data.GameSeed, data.ContentVersion));
			}
		}

		private sealed class FakeSessionSavePort : IGameSessionSavePort
		{
			public FakeSessionSavePort()
			{
				LoadResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound);
				BackupResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound);
				SaveResponse = SaveResult<GameSessionSaveData>.Success(null);
				DeleteResult = SaveResult<GameSessionSaveData>.Success(null);
			}

			public SaveResult<GameSessionSaveData> LoadResult { get; set; }

			public SaveResult<GameSessionSaveData> BackupResult { get; set; }

			public SaveResult<GameSessionSaveData> DeleteResult { get; set; }

			public SaveResult<GameSessionSaveData> SaveResponse { get; set; }

			public TaskCompletionSource<bool> SaveCompletion { get; set; }

			public GameSessionSaveData BackupData { get; set; }

			public GameSessionSaveData SavedData { get; set; }

			public int SaveCalls { get; private set; }

			public int BackupLoadCalls { get; private set; }

			public int DeleteCalls { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(
					SavedData == null
						? LoadResult
						: SaveResult<GameSessionSaveData>.Success(SavedData));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
			{
				BackupLoadCalls++;

				return Task.FromResult(BackupData == null
					? BackupResult
					: SaveResult<GameSessionSaveData>.Success(BackupData));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
			{
				SaveCalls++;

				if (SaveCompletion != null)
				{
					return SaveAfterCompletionAsync(data, SaveCompletion.Task);
				}

				if (SaveResponse.Succeeded)
				{
					SavedData = data;
				}

				return Task.FromResult(SaveResponse);
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				DeleteCalls++;

				if (DeleteResult.Succeeded)
				{
					SavedData = null;
				}

				return Task.FromResult(DeleteResult);
			}

			private async Task<SaveResult<GameSessionSaveData>> SaveAfterCompletionAsync(
				GameSessionSaveData data,
				Task completionTask)
			{
				await completionTask;

				if (SaveResponse.Succeeded)
				{
					SavedData = data;
				}

				return SaveResponse;
			}
		}

		[Test]
		public void Constructor_ValidDependencies_CreatesServiceWithoutCurrentSession()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = new GameSessionLifecycleService(
				new GameSession(),
				new FakeSessionFactory(),
				savePort,
				new AutoSaveCommandService(savePort));

			Assert.IsNotNull(service);
			Assert.IsNull(service.CurrentSession);
		}

		[Test]
		public void Constructor_NullSession_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionLifecycleService(
					null,
					new FakeSessionFactory(),
					new FakeSessionSavePort(),
					new AutoSaveCommandService(new FakeSessionSavePort())));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void Constructor_NullFactory_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionLifecycleService(
					new GameSession(),
					null,
					new FakeSessionSavePort(),
					new AutoSaveCommandService(new FakeSessionSavePort())));

			Assert.AreEqual("factory", exception.ParamName);
		}

		[Test]
		public void Constructor_NullSavePort_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionLifecycleService(
					new GameSession(),
					new FakeSessionFactory(),
					null,
					new AutoSaveCommandService(new FakeSessionSavePort())));

			Assert.AreEqual("savePort", exception.ParamName);
		}

		[Test]
		public void Constructor_NullAutoSaveCommands_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionLifecycleService(
					new GameSession(),
					new FakeSessionFactory(),
					new FakeSessionSavePort(),
					null));

			Assert.AreEqual("autoSaveCommands", exception.ParamName);
		}

		[Test]
		public void SessionTransitionResult_Success_ReturnsSession()
		{
			GameSession session = new GameSession();
			SessionTransitionResult result = SessionTransitionResult.Success(session);

			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.AreSame(session, result.Session);
			Assert.IsTrue(result.Succeeded);
		}

		[Test]
		public void SessionTransitionResult_SuccessWithoutSession_ReturnsSuccessfulResultWithoutSession()
		{
			SessionTransitionResult result = SessionTransitionResult.SuccessWithoutSession();

			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.IsNull(result.Session);
			Assert.IsTrue(result.Succeeded);
		}

		[TestCase(SessionTransitionStatus.Cancelled)]
		[TestCase(SessionTransitionStatus.RecoveryUnavailable)]
		public void SessionTransitionResult_Failure_ValidStatusesReturnFailedResult(SessionTransitionStatus status)
		{
			SessionTransitionResult result = SessionTransitionResult.Failure(status);

			Assert.AreEqual(status, result.Status);
			Assert.IsNull(result.Session);
			Assert.IsFalse(result.Succeeded);
		}

		[Test]
		public void SessionTransitionResult_Failure_SucceededStatusThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => SessionTransitionResult.Failure(SessionTransitionStatus.Succeeded));

			Assert.AreEqual("status", exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void GameSessionSaveData_NonPositiveContentVersion_ThrowsArgumentOutOfRangeException(int contentVersion)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSaveData(contentVersion, 1234, 0));

			Assert.AreEqual("contentVersion", exception.ParamName);
		}

		[Test]
		public void GameSessionSaveData_NegativeTotalMinutes_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSaveData(2, -1, 0));

			Assert.AreEqual("totalMinutes", exception.ParamName);
		}

		[TestCase(-1)]
		[TestCase(StartingConfig.MaximumPcRating + 1)]
		public void GameSessionSaveData_PcRatingOutsideSupportedRange_ThrowsArgumentOutOfRangeException(int pcRating)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSaveData(2, 1234, pcRating));

			Assert.AreEqual("pcRating", exception.ParamName);
		}

		[Test]
		public void GameSessionSaveData_EmptyProcessedOperationId_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => CreateSaveData(2, 1234, 0, new Guid[] { Guid.Empty }));

			Assert.AreEqual("processedOperationIds", exception.ParamName);
			StringAssert.Contains("Processed operation ids must be unique and non-empty", exception.Message);
		}

		[Test]
		public void GameSessionSaveData_DuplicateProcessedOperationId_ThrowsArgumentException()
		{
			Guid operationId = Guid.NewGuid();
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => CreateSaveData(2, 1234, 0, new Guid[] { operationId, operationId }));

			Assert.AreEqual("processedOperationIds", exception.ParamName);
			StringAssert.Contains("Processed operation ids must be unique and non-empty", exception.Message);
		}

		[Test]
		public void GameSessionSaveData_ValidValues_PreservesSnapshotValues()
		{
			Guid[] operationIds = new Guid[] { Guid.NewGuid(), Guid.NewGuid() };
			GameSessionSaveData data = CreateSaveData(3, 1234, 27, operationIds);

			Assert.AreEqual(3, data.ContentVersion);
			Assert.AreEqual(-17, data.GameSeed);
			Assert.AreEqual(1234, data.TotalMinutes);
			Assert.AreEqual(7654321UL, data.RandomState);
			Assert.AreEqual(27, data.PcRating);
			Assert.IsNotNull(data.Character);
			CollectionAssert.AreEqual(operationIds, data.ProcessedOperationIds);
		}

		[TestCase(0)]
		[TestCase(StartingConfig.MaximumPcRating)]
		public void GameSessionSaveData_SupportedBoundaryValues_PreservesValues(int pcRating)
		{
			GameSessionSaveData data = CreateSaveData(1, 0, pcRating);

			Assert.AreEqual(1, data.ContentVersion);
			Assert.AreEqual(0, data.TotalMinutes);
			Assert.AreEqual(pcRating, data.PcRating);
		}

		[Test]
		public async Task StartNewAsync_UsesConfiguredStateAndDisposesPreviousSession()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = CreateService(savePort);
			SessionTransitionResult first = await service.StartNewAsync(111);
			Probe probe = new Probe();
			first.Session.Track(probe);

			SessionTransitionResult second = await service.StartNewAsync(222);

			Assert.AreEqual(SessionTransitionStatus.Succeeded, second.Status);
			Assert.AreEqual(222, second.Session.GameSeed);
			Assert.AreEqual(2, second.Session.ContentVersion);
			Assert.AreEqual(15000, second.Session.State.Character.MoneyMinor);
			Assert.AreEqual(4, second.Session.State.Character.Xp);
			Assert.AreEqual(79, second.Session.State.Character.Satiety);
			Assert.AreEqual(480, second.Session.State.Clock.TotalMinutes);
			Assert.AreSame(second.Session, service.CurrentSession);
			Assert.AreEqual(1, probe.DisposeCount, "Replacing a session must dispose its subscriptions");
		}

		[Test]
		public async Task ResetAsync_WaitsForPendingSaveBeforeDeletingData()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			GameSessionLifecycleService service = CreateService(savePort, autoSave);
			GameSession current = (await service.StartNewAsync(111)).Session;
			TaskCompletionSource<bool> saveCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			savePort.SaveCompletion = saveCompletion;
			Task<SaveStatus?> pendingSave = autoSave.SaveChangeAsync(current);

			Assert.AreEqual(2, savePort.SaveCalls);

			Task<SessionTransitionResult> resetTask = service.ResetAsync(true);
			bool waitedForSave = !resetTask.IsCompleted;
			saveCompletion.SetResult(true);
			await pendingSave;
			SessionTransitionResult result = await resetTask;

			Assert.IsTrue(waitedForSave, "Reset must wait until queued saves have completed");
			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.IsNull(savePort.SavedData, "Reset must delete data written by the pending save");
		}

		[Test]
		public async Task StartNewAsync_WaitsForPendingSaveBeforeSavingNewGame()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			GameSessionLifecycleService service = CreateService(savePort, autoSave);
			GameSession current = (await service.StartNewAsync(111)).Session;
			TaskCompletionSource<bool> saveCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			savePort.SaveCompletion = saveCompletion;
			Task<SaveStatus?> pendingSave = autoSave.SaveChangeAsync(current);

			Assert.AreEqual(2, savePort.SaveCalls);

			Task<SessionTransitionResult> startNewTask = service.StartNewAsync(222);
			bool waitedForSave = !startNewTask.IsCompleted;
			saveCompletion.SetResult(true);
			await pendingSave;
			SessionTransitionResult result = await startNewTask;

			Assert.IsTrue(waitedForSave, "Starting a game must wait until queued saves have completed");
			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.AreEqual(222, savePort.SavedData.GameSeed);
		}

		[Test]
		public async Task StartNewAsync_ContinueWithoutGameplay_RestoresNewGame()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			using GameSessionLifecycleService first = CreateService(savePort);
			await first.StartNewAsync(111);
			SessionTransitionResult started = await first.StartNewAsync(222);
			Assert.AreEqual(SessionTransitionStatus.Succeeded, started.Status);

			using GameSessionLifecycleService reopened = CreateService(savePort);
			SessionTransitionResult continued = await reopened.ContinueAsync();

			Assert.AreEqual(SessionTransitionStatus.Succeeded, continued.Status);
			Assert.AreEqual(222, continued.Session.GameSeed);
		}

		[Test]
		public async Task StartNewAsync_WhenWriteFails_PreservesActiveGameAndSave()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			using GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(111)).Session;
			GameSessionSaveData previous = savePort.SavedData;
			savePort.SaveResponse = SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed);

			SessionTransitionResult result = await service.StartNewAsync(222);

			Assert.AreEqual(SessionTransitionStatus.Failed, result.Status);
			Assert.AreSame(previous, savePort.SavedData);
			Assert.AreSame(current, service.CurrentSession);
			Assert.AreEqual(111, current.GameSeed);
		}

		[Test]
		public async Task ContinueAsync_LoadedSnapshot_DoesNotAdvanceTimeOrApplyMonthlyAccrual()
		{
			long minutesBeforeMonthBoundary = new GameCalendar(30).MinutesPerMonth - 1;
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(23456), 987, -3, 67, 22, 43);
			GameSessionSaveData data = new GameSessionSaveData(2, -17, character, minutesBeforeMonthBoundary, 7654321UL);
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.LoadResult = SaveResult<GameSessionSaveData>.Success(data);
			GameSessionLifecycleService service = CreateService(savePort);

			SessionTransitionResult result = await service.ContinueAsync();

			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.AreEqual(minutesBeforeMonthBoundary, result.Session.State.Clock.TotalMinutes);
			Assert.AreEqual(23456, result.Session.State.Character.MoneyMinor);
			Assert.AreEqual(987, result.Session.State.Character.Xp);
			Assert.AreEqual(7654321UL, result.Session.State.Random.State);
		}

		[Test]
		public async Task VerticalSlice_NewGameActionsUpgradeAndContinue_PreservesCommittedState()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(ReadGameData).Load();
			GameDataTextSource source = new GameDataTextSource();
			IGameSessionFactory factory = new ClassicGameSessionFactory(source, new ClassicCatalogProvider(source));
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSession session = new GameSession();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			GameSessionLifecycleService newGame = new GameSessionLifecycleService(session, factory, savePort, autoSave);
			GameSessionLifecycleService continueGame = null;

			try
			{
				SessionTransitionResult started = await newGame.StartNewAsync(417);

				Assert.AreEqual(SessionTransitionStatus.Succeeded, started.Status);
				Assert.AreSame(session, started.Session);

				ActionCommandHandler handler = new ActionCommandHandler(session.State, catalog.Actions, presets: catalog.Presets);
				GameSessionProjectionQueryService projectionQuery = new GameSessionProjectionQueryService(session, catalog.Actions);
				ActionDefinition work = catalog.Actions.Get(ContentId.Create("classic.action.simple_order"));
				ActionDefinition study = catalog.Actions.Get(ContentId.Create("classic.action.study"));
				ActionDefinition upgrade = catalog.Actions.Get(ContentId.Create("classic.action.pc_upgrade_office"));

				AssertProfileProjection(projectionQuery, 2000, 0, 80, 85, 480, 10);
				Assert.IsTrue(session.State.Character.Wallet.TryDeposit(Money.FromCents(13000)));
				AssertUpgradeAvailability(projectionQuery, false, RequirementFailure.NotEnoughMoney);

				for (int index = 0; index < 8; index++)
				{
					AutoSaveCommandResult workResult = await autoSave.HandleAsync(session, handler, Command(work));

					Assert.IsTrue(workResult.CommandResult.Succeeded, workResult.CommandResult.ToString());
				}

				AssertProfileProjection(projectionQuery, 24600, 80, 56, 21, 960, 10);
				AssertUpgradeAvailability(projectionQuery, false, RequirementFailure.NotEnoughMoney);

				AutoSaveCommandResult finalWork = await autoSave.HandleAsync(session, handler, Command(work));

				Assert.IsTrue(finalWork.CommandResult.Succeeded, finalWork.CommandResult.ToString());
				AssertProfileProjection(projectionQuery, 25800, 90, 53, 13, 1020, 10);
				AssertUpgradeAvailability(projectionQuery, true, RequirementFailure.None);

				AutoSaveCommandResult studyResult = await autoSave.HandleAsync(session, handler, Command(study));

				Assert.IsTrue(studyResult.CommandResult.Succeeded, studyResult.CommandResult.ToString());
				AssertProfileProjection(projectionQuery, 25800, 102, 50, 8, 1080, 10);

				AutoSaveCommandResult upgradeResult = await autoSave.HandleAsync(session, handler, Command(upgrade));

				Assert.IsTrue(upgradeResult.CommandResult.Succeeded, upgradeResult.CommandResult.ToString());
				Assert.AreEqual(-25000, upgradeResult.CommandResult.MoneyDeltaMinor);
				AssertProfileProjection(projectionQuery, 800, 102, 50, 8, 1085, 25);
				AssertUpgradeAvailability(projectionQuery, false, RequirementFailure.PcUpgradeAlreadyOwned);

				GameSessionSaveData beforeRefusal = session.CaptureSaveData();
				int saveCallsBeforeRefusal = savePort.SaveCalls;
				AutoSaveCommandResult repeatedUpgrade = await autoSave.HandleAsync(session, handler, Command(upgrade));

				Assert.AreEqual(CommandStatus.RequirementNotMet, repeatedUpgrade.CommandResult.Status);
				Assert.AreEqual(RequirementFailure.PcUpgradeAlreadyOwned, repeatedUpgrade.CommandResult.Failure);
				Assert.IsNull(repeatedUpgrade.SaveStatus);
				Assert.AreEqual(saveCallsBeforeRefusal, savePort.SaveCalls);
				AssertSaveDataEqual(beforeRefusal, session.CaptureSaveData());

				ActionDefinition food = catalog.Actions.Get(ContentId.Create("classic.food.1"));
				ActionDefinition snack = catalog.Actions.Get(ContentId.Create("classic.food.2"));
				ActionDefinition sleep = catalog.Actions.Get(ContentId.Create("classic.rest.2"));
				AutoSaveCommandResult foodResult = await autoSave.HandleAsync(session, handler, Command(food));
				AutoSaveCommandResult snackResult = await autoSave.HandleAsync(session, handler, Command(snack));
				AutoSaveCommandResult sleepResult = await autoSave.HandleAsync(session, handler, Command(sleep));

				Assert.IsTrue(foodResult.CommandResult.Succeeded, foodResult.CommandResult.ToString());
				Assert.IsTrue(snackResult.CommandResult.Succeeded, snackResult.CommandResult.ToString());
				Assert.IsTrue(sleepResult.CommandResult.Succeeded, sleepResult.CommandResult.ToString());
				AssertProfileProjection(projectionQuery, 100, 102, 76, 93, 1610, 25);
				Assert.AreEqual(15, savePort.SaveCalls);

				GameSessionSaveData savedData = savePort.SavedData;

				Assert.IsNotNull(savedData);
				newGame.Dispose();

				GameSession resumedSession = new GameSession();
				continueGame = new GameSessionLifecycleService(resumedSession, factory, savePort, autoSave);
				SessionTransitionResult continued = await continueGame.ContinueAsync();

				Assert.AreEqual(SessionTransitionStatus.Succeeded, continued.Status);
				Assert.AreSame(resumedSession, continued.Session);
				AssertSaveDataEqual(savedData, resumedSession.CaptureSaveData());
				AssertProfileProjection(
					new GameSessionProjectionQueryService(resumedSession, catalog.Actions),
					100,
					102,
					76,
					93,
					1610,
					25);
				AssertUpgradeAvailability(
					new GameSessionProjectionQueryService(resumedSession, catalog.Actions),
					false,
					RequirementFailure.PcUpgradeAlreadyOwned);
			}
			finally
			{
				newGame.Dispose();

				if (continueGame != null)
				{
					continueGame.Dispose();
				}
			}
		}

		[Test]
		public async Task ContinueAsync_WhenSaveIsMissing_LeavesCurrentSessionActive()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			savePort.SavedData = null;

			SessionTransitionResult result = await service.ContinueAsync();

			Assert.AreEqual(SessionTransitionStatus.NotFound, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			Assert.IsFalse(current.IsDisposed);
		}

		[Test]
		public async Task ContinueFromBackupAsync_WithoutConfirmation_DoesNotReadOrReplaceSaves()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.LoadResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			savePort.BackupData = CreateRecoverySaveData(12345, 99);
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			savePort.SavedData = null;
			GameSessionSaveData before = current.CaptureSaveData();

			SessionTransitionResult result = await service.ContinueFromBackupAsync(false);

			Assert.AreEqual(SessionTransitionStatus.Cancelled, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			Assert.AreEqual(0, savePort.BackupLoadCalls);
			Assert.AreEqual(1, savePort.SaveCalls);
			AssertSaveDataEqual(before, current.CaptureSaveData());
			Assert.AreEqual(SaveStatus.InvalidData, savePort.LoadResult.Status);
		}

		[Test]
		public async Task ContinueFromBackupAsync_WhenPrimaryIsCorruptAndBackupIsValid_RestoresAndPersistsBackup()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.LoadResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			GameSessionSaveData backup = CreateRecoverySaveData(23456, 99);
			savePort.BackupData = backup;
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			savePort.SavedData = null;

			SessionTransitionResult result = await service.ContinueFromBackupAsync(true);

			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.AreSame(current, result.Session);
			Assert.AreSame(current, service.CurrentSession);
			Assert.AreEqual(99, current.GameSeed);
			Assert.AreEqual(23456, current.State.Character.MoneyMinor);
			Assert.AreEqual(987, current.State.Character.Xp);
			Assert.AreEqual(1234, current.State.Clock.TotalMinutes);
			Assert.AreEqual(1, savePort.BackupLoadCalls);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreSame(backup, savePort.SavedData);
		}

		[Test]
		public async Task ContinueFromBackupAsync_WhenBackupIsInvalid_LeavesCurrentSessionAndPrimaryUntouched()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.LoadResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			savePort.BackupResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			savePort.SavedData = null;
			GameSessionSaveData before = current.CaptureSaveData();

			SessionTransitionResult result = await service.ContinueFromBackupAsync(true);

			Assert.AreEqual(SessionTransitionStatus.InvalidData, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			AssertSaveDataEqual(before, current.CaptureSaveData());
			Assert.AreEqual(SaveStatus.InvalidData, savePort.LoadResult.Status);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task ContinueFromBackupAsync_WhenRestoringPrimaryFails_LeavesCurrentSessionAndFilesUntouched()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.LoadResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			savePort.BackupData = CreateRecoverySaveData(23456, 99);
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			savePort.SavedData = null;
			savePort.SaveResponse = SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed);
			GameSessionSaveData before = current.CaptureSaveData();

			SessionTransitionResult result = await service.ContinueFromBackupAsync(true);

			Assert.AreEqual(SessionTransitionStatus.Failed, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			AssertSaveDataEqual(before, current.CaptureSaveData());
			Assert.AreEqual(SaveStatus.InvalidData, savePort.LoadResult.Status);
			Assert.IsNull(savePort.SavedData);
			Assert.AreEqual(2, savePort.SaveCalls);
		}

		[Test]
		public async Task ContinueFromBackupAsync_WhenPrimaryIsValid_RefusesToOverwriteIt()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.LoadResult = SaveResult<GameSessionSaveData>.Success(CreateRecoverySaveData(5000, 3));
			savePort.BackupData = CreateRecoverySaveData(6000, 4);
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			savePort.SavedData = null;
			GameSessionSaveData before = current.CaptureSaveData();

			SessionTransitionResult result = await service.ContinueFromBackupAsync(true);

			Assert.AreEqual(SessionTransitionStatus.RecoveryUnavailable, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			AssertSaveDataEqual(before, current.CaptureSaveData());
			Assert.AreEqual(0, savePort.BackupLoadCalls);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task ResetAsync_WithoutConfirmation_DoesNotDeleteOrDisposeCurrentSession()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			Probe probe = new Probe();
			current.Track(probe);

			SessionTransitionResult result = await service.ResetAsync(false);

			Assert.AreEqual(SessionTransitionStatus.Cancelled, result.Status);
			Assert.AreEqual(0, savePort.DeleteCalls);
			Assert.AreSame(current, service.CurrentSession);
			Assert.AreEqual(0, probe.DisposeCount);
		}

		[Test]
		public async Task ResetAsync_WhenConfirmed_DeletesSavesAndDisposesCurrentSession()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			Probe probe = new Probe();
			current.Track(probe);

			SessionTransitionResult result = await service.ResetAsync(true);

			Assert.AreEqual(SessionTransitionStatus.Succeeded, result.Status);
			Assert.AreEqual(1, savePort.DeleteCalls);
			Assert.IsNull(service.CurrentSession);
			Assert.AreEqual(1, probe.DisposeCount);
		}

		[Test]
		public async Task ResetAsync_WhenDeleteFails_LeavesCurrentSessionActive()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			savePort.DeleteResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed);
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;

			SessionTransitionResult result = await service.ResetAsync(true);

			Assert.AreEqual(SessionTransitionStatus.Failed, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			Assert.IsFalse(current.IsDisposed);
		}

		[Test]
		public async Task Dispose_ReleasesCurrentSessionSubscriptionsOnce()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;
			Probe probe = new Probe();
			current.Track(probe);

			service.Dispose();
			service.Dispose();

			Assert.AreEqual(1, probe.DisposeCount);
			Assert.IsTrue(current.IsDisposed);
			Assert.IsNull(service.CurrentSession);
		}

		[Test]
		public void StartNewAsync_AfterDispose_ThrowsObjectDisposedException()
		{
			GameSessionLifecycleService service = CreateService(new FakeSessionSavePort());
			service.Dispose();

			Assert.ThrowsAsync<ObjectDisposedException>(async () => await service.StartNewAsync(17));
		}

		private sealed class GameDataTextSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				return Task.FromResult(ReadGameData(path));
			}
		}

		private static string ReadGameData(string path)
		{
			string root = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project", "Content", "GameData"));
			string normalizedPath = path.Replace('/', Path.DirectorySeparatorChar);

			return File.ReadAllText(Path.Combine(root, normalizedPath), Encoding.UTF8);
		}

		private static PerformActionCommand Command(ActionDefinition action)
		{
			return new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
		}

		private static void AssertProfileProjection(
			GameSessionProjectionQueryService query,
			long moneyMinor,
			long xp,
			int satiety,
			int energy,
			long totalMinutes,
			int pcRating
		)
		{
			Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
			Assert.AreEqual(moneyMinor, projection.Snapshot.MoneyMinor);
			Assert.AreEqual(xp, projection.Snapshot.Xp);
			Assert.AreEqual(satiety, projection.Snapshot.Satiety);
			Assert.AreEqual(energy, projection.Snapshot.Energy);
			Assert.AreEqual(totalMinutes, projection.Snapshot.TotalMinutes);
			Assert.AreEqual(pcRating, projection.Snapshot.PcRating);
		}

		private static void AssertUpgradeAvailability(
			GameSessionProjectionQueryService query,
			bool isAvailable,
			RequirementFailure failure
		)
		{
			Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));

			foreach (ActionQueryResult action in projection.Actions)
			{
				if (action.ActionId == ContentId.Create("classic.action.pc_upgrade_office"))
				{
					Assert.AreEqual(isAvailable, action.IsAvailable);
					Assert.AreEqual(failure, action.Failure);

					return;
				}
			}

			Assert.Fail("The office PC upgrade was not returned by the session projection");
		}

		private static void AssertSaveDataEqual(GameSessionSaveData expected, GameSessionSaveData actual)
		{
			Assert.AreEqual(expected.ContentVersion, actual.ContentVersion);
			Assert.AreEqual(expected.GameSeed, actual.GameSeed);
			Assert.AreEqual(expected.TotalMinutes, actual.TotalMinutes);
			Assert.AreEqual(expected.RandomState, actual.RandomState);
			Assert.AreEqual(expected.PcRating, actual.PcRating);
			Assert.AreEqual(expected.Character.Money.Cents, actual.Character.Money.Cents);
			Assert.AreEqual(expected.Character.Xp, actual.Character.Xp);
			Assert.AreEqual(expected.Character.Karma, actual.Character.Karma);
			Assert.AreEqual(expected.Character.Satiety, actual.Character.Satiety);
			Assert.AreEqual(expected.Character.SatietyRemainder, actual.Character.SatietyRemainder);
			Assert.AreEqual(expected.Character.Energy, actual.Character.Energy);
		}

		private static GameSessionLifecycleService CreateService(
			FakeSessionSavePort savePort,
			AutoSaveCommandService autoSaveCommands = null)
		{
			StartingConfig starting = new StartingConfig(15000, 0, 0, 80, 85, 480);
			NeedsConfig needs = new NeedsConfig(3);
			GameCalendar calendar = new GameCalendar(30);
			GameState state = GameState.StartNew(starting, needs, calendar, 5);
			GameSession lifetime = new GameSession();
			lifetime.ReplaceState(new GameSessionState(state, 5, 2));
			autoSaveCommands = autoSaveCommands ?? new AutoSaveCommandService(savePort);

			return new GameSessionLifecycleService(lifetime, new FakeSessionFactory(), savePort, autoSaveCommands);
		}

		private static GameSessionSaveData CreateRecoverySaveData(long moneyMinor, long gameSeed)
		{
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(moneyMinor), 987, -3, 70, 30, 2);

			return new GameSessionSaveData(2, gameSeed, character, 1234, 7654321UL);
		}

		private static GameSessionSaveData CreateSaveData(
			int contentVersion,
			long totalMinutes,
			int pcRating,
			Guid[] processedOperationIds = null
		)
		{
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(25000), 987, -3, 70, 30, 2);

			return new GameSessionSaveData(
				contentVersion,
				-17,
				character,
				totalMinutes,
				7654321UL,
				pcRating,
				processedOperationIds: processedOperationIds);
		}
	}
}