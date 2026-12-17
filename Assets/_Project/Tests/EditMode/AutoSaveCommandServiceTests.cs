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
			return GameState.StartNew(
				new StartingConfig(money, 0, 0, 80, 85, 480),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				1);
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
	}
}