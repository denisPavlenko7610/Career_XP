using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessIncomeTickerTests
	{
		private static readonly ContentId FirstBusiness = ContentId.Create("classic.business.01");
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8);
		}

		private static GameState NewGame(long moneyMinor, int level = 1, ContentId ownerId = default)
		{
			GameState state = GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 100, 100, 480),
				new NeedsConfig(0),
				new GameCalendar(30),
				7);

			if (level > 0)
			{
				state.Businesses.Restore(new BusinessSnapshot(new[]
				{
					new BusinessOwnershipSnapshot(FirstBusiness, level, ownerId.IsValid ? ownerId : BusinessSnapshot.PlayerOwnerId, 0)
				}));
			}

			return state;
		}

		private sealed class SavePort : IGameSessionSavePort
		{
			public int SaveCalls { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
			{
				SaveCalls++;

				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		private sealed class Provider : IGameSessionCommandHandlerProvider<BusinessIncomeCommandHandler>
		{
			private readonly GameSession _session;

			public Provider(GameSession session)
			{
				_session = session;
			}

			public bool TryGetHandler(out BusinessIncomeCommandHandler handler)
			{
				handler = _session.HasState ? new BusinessIncomeCommandHandler(_session.State, Catalog.Businesses) : null;

				return handler != null;
			}
		}

		private static BusinessIncomeTicker Create(GameState state, out GameSession session, out SavePort savePort)
		{
			session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 7, 1));
			savePort = new SavePort();

			return new BusinessIncomeTicker(session, new Provider(session), new AutoSaveCommandService(savePort));
		}

		[Test]
		public void Tick_PaysOncePerSecond()
		{
			GameState state = NewGame(0);
			BusinessIncomeTicker ticker = Create(state, out _, out SavePort savePort);

			Assert.IsFalse(ticker.Tick(0.75d));
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.IsTrue(ticker.Tick(0.25d));
			Assert.AreEqual(83, state.Character.MoneyMinor);
			Assert.AreEqual(0, savePort.SaveCalls);
		}

		[Test]
		public void Tick_LongFrame_IsCappedSoSuspendedTimePaysNothingExtra()
		{
			GameState state = NewGame(0);
			BusinessIncomeTicker ticker = Create(state, out _, out _);

			ticker.Tick(3600d);

			Assert.AreEqual(83, state.Character.MoneyMinor);
		}

		[Test]
		public void Tick_SavesOncePerMinuteAndSaveFlushesOnlyNewIncome()
		{
			GameState state = NewGame(0);
			BusinessIncomeTicker ticker = Create(state, out _, out SavePort savePort);

			for (int second = 0; second < 60; second++)
			{
				ticker.Tick(1d);
			}

			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(5000, state.Character.MoneyMinor);
			ticker.Save();
			Assert.AreEqual(1, savePort.SaveCalls);
			ticker.Tick(1d);
			ticker.Save();
			Assert.AreEqual(2, savePort.SaveCalls);
		}

		[Test]
		public void Tick_WithoutBusinessOrState_DoesNothing()
		{
			GameState state = NewGame(100, 0);
			BusinessIncomeTicker ticker = Create(state, out GameSession session, out SavePort savePort);

			Assert.IsFalse(ticker.Tick(1d));
			session.ClearState();
			Assert.IsFalse(ticker.Tick(1d));
			ticker.Save();

			Assert.AreEqual(100, state.Character.MoneyMinor);
			Assert.AreEqual(0, savePort.SaveCalls);
		}

		[Test]
		public void Tick_NewSession_DropsThePendingFraction()
		{
			BusinessIncomeTicker ticker = Create(NewGame(0), out GameSession session, out _);
			ticker.Tick(0.9d);
			GameState next = NewGame(0);
			session.ReplaceState(new GameSessionState(next, 8, 1));

			Assert.IsFalse(ticker.Tick(0.2d));
			Assert.AreEqual(0, next.Character.MoneyMinor);
		}

		[TestCase(-1d)]
		[TestCase(double.NaN)]
		[TestCase(double.PositiveInfinity)]
		public void Tick_InvalidTime_Throws(double seconds)
		{
			BusinessIncomeTicker ticker = Create(NewGame(0), out _, out _);

			Assert.Throws<ArgumentOutOfRangeException>(() => ticker.Tick(seconds));
		}

		[Test]
		public void NextPrice_FindsTheCheapestUnaffordablePrice()
		{
			GameState state = NewGame(19999);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 7, 1));
			Assert.IsTrue(new GameSessionProjectionQueryService(session, Catalog).TryGetProjection(out GameSessionProjection projection));

			long nextMinor = NextPriceQuery.Find(projection);

			Assert.Greater(nextMinor, 19999);
			Assert.LessOrEqual(nextMinor, 20000);
			Assert.Throws<ArgumentNullException>(() => NextPriceQuery.Find(null));
		}
	}
}