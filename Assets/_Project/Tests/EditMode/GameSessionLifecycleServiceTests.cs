using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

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
				state.Restore(new GameStateSnapshot(data.Character, data.TotalMinutes, data.RandomState));

				return Task.FromResult(new GameSessionState(state, data.GameSeed, data.ContentVersion));
			}
		}

		private sealed class FakeSessionSavePort : IGameSessionSavePort
		{
			public FakeSessionSavePort()
			{
				LoadResult = SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound);
				DeleteResult = SaveResult<GameSessionSaveData>.Success(null);
			}

			public SaveResult<GameSessionSaveData> LoadResult { get; set; }

			public SaveResult<GameSessionSaveData> DeleteResult { get; set; }

			public int DeleteCalls { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(LoadResult);
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				DeleteCalls++;

				return Task.FromResult(DeleteResult);
			}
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
		public async Task ContinueAsync_WhenSaveIsMissing_LeavesCurrentSessionActive()
		{
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			GameSessionLifecycleService service = CreateService(savePort);
			GameSession current = (await service.StartNewAsync(17)).Session;

			SessionTransitionResult result = await service.ContinueAsync();

			Assert.AreEqual(SessionTransitionStatus.NotFound, result.Status);
			Assert.AreSame(current, service.CurrentSession);
			Assert.IsFalse(current.IsDisposed);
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

		private static GameSessionLifecycleService CreateService(FakeSessionSavePort savePort)
		{
			StartingConfig starting = new StartingConfig(15000, 0, 0, 80, 85, 480);
			NeedsConfig needs = new NeedsConfig(3);
			GameCalendar calendar = new GameCalendar(30);
			GameState state = GameState.StartNew(starting, needs, calendar, 5);
			GameSession lifetime = new GameSession();
			lifetime.ReplaceState(new GameSessionState(state, 5, 2));

			return new GameSessionLifecycleService(lifetime, new FakeSessionFactory(), savePort);
		}
	}
}