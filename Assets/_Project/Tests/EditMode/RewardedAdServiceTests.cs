using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using CareerXP.Presentation;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RewardedAdServiceTests
	{
		private sealed class FakeAdvertising : IAdvertisingPort
		{
			private Action<RewardedAdResult> _callback;

			public PortStatus Status
			{
				get { return PortStatus.Available; }
			}

			public bool CanShowRewarded
			{
				get { return true; }
			}

			public bool IsPrivacyOptionsRequired
			{
				get { return false; }
			}

			public void Initialize()
			{
			}

			public void LoadRewarded()
			{
			}

			public void ShowRewarded(Action<RewardedAdResult> onCompleted)
			{
				_callback = onCompleted;
			}

			public void ShowPrivacyOptions()
			{
			}

			public void Complete(RewardedAdResult result)
			{
				_callback(result);
			}
		}

		private sealed class Provider : IGameSessionAdRewardCommandHandlerProvider
		{
			private readonly AdRewardCommandHandler _handler;

			public Provider(AdRewardCommandHandler handler)
			{
				_handler = handler;
			}

			public bool TryGetHandler(out AdRewardCommandHandler handler)
			{
				handler = _handler;

				return true;
			}
		}

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState CreateState(ClassicCatalog catalog, int energy)
		{
			SoftwareState software = new SoftwareState(catalog.Software);
			GameState state = GameState.StartNew(
				new StartingConfig(1000, 0, 0, 100, energy, 480, 50),
				new NeedsConfig(3),
				new GameCalendar(30),
				1,
				null,
				software,
				new CourseState(catalog.Courses));
			state.Software.Restore(new SoftwareSnapshot(new[] { catalog.Software.All[0].Id }));

			return state;
		}

		private static RewardedAdService CreateService(GameState state, ClassicCatalog catalog, FakeAdvertising advertising, GameSession session)
		{
			session.ReplaceState(new GameSessionState(state, 1, 1));
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			return new RewardedAdService(
				session,
				advertising,
				new Provider(handler),
				new AutoSaveCommandService(new GameSessionSavePortAdapter(new InMemorySavePort())));
		}

		[TestCase(RewardedAdResult.Dismissed)]
		[TestCase(RewardedAdResult.Failed)]
		[TestCase(RewardedAdResult.Unavailable)]
		public void ShowForEnergy_WithoutEarned_DoesNotPay(RewardedAdResult result)
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);
			FakeAdvertising advertising = new FakeAdvertising();
			RewardedAdService service = CreateService(state, catalog, advertising, new GameSession());

			System.Threading.Tasks.Task<bool> task = service.ShowForEnergyAsync();
			advertising.Complete(result);

			Assert.IsFalse(task.Result, "Only an earned ad pays.");
			Assert.AreEqual(10, state.Character.Energy, "Energy must not change.");
		}

		[Test]
		public void ShowForEnergy_RepeatedCallback_PaysOnce()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 0);
			FakeAdvertising advertising = new FakeAdvertising();
			RewardedAdService service = CreateService(state, catalog, advertising, new GameSession());

			service.ShowForEnergyAsync();
			advertising.Complete(RewardedAdResult.Earned);
			advertising.Complete(RewardedAdResult.Earned);

			Assert.AreEqual(AdRewardCommandHandler.EnergyReward, state.Character.Energy, "A repeated callback must not pay again.");
		}
	}
}
