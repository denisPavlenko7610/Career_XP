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

		private sealed class Provider : IGameSessionCommandHandlerProvider<AdRewardCommandHandler>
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

		private static void RecordShiftIncome(GameState state, Guid operationId, long payoutCents)
		{
			state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				operationId.ToString("N"),
				FinancialTransactionType.Income,
				"test.shift",
				state.Clock.TotalMinutes,
				payoutCents,
				payoutCents,
				0));
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new AdRewardCommandHandler(null, catalog.Gigs, catalog.Ranks));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullGigs_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new AdRewardCommandHandler(state, null, catalog.Ranks));

			Assert.AreEqual("gigs", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new AdRewardCommandHandler(state, catalog.Gigs, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[TestCase(29, true)]
		[TestCase(30, false)]
		public void CanOfferEnergy_EnergyNearThreshold_ReturnsExpected(int energy, bool expected)
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, energy);
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			bool canOffer = handler.CanOfferEnergy(1);

			Assert.AreEqual(expected, canOffer);
		}

		[TestCase(1200L, 600L)]
		[TestCase(10000L, 1600L)]
		[TestCase(1L, 0L)]
		public void GetShiftBonus_EligibleIncome_ReturnsHalfPayoutLimitedByBestHourlyRate(long payoutCents, long expectedBonusCents)
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);
			Guid shiftOperationId = Guid.NewGuid();
			RecordShiftIncome(state, shiftOperationId, payoutCents);
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			long bonusCents = handler.GetShiftBonus(shiftOperationId, 1);

			Assert.AreEqual(expectedBonusCents, bonusCents);
		}

		[Test]
		public void TryGrantEnergy_EligibleClaim_GrantsOnce()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);
			Guid claimId = Guid.NewGuid();
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			bool granted = handler.TryGrantEnergy(claimId, 1);

			Assert.IsTrue(granted);
			Assert.AreEqual(10 + AdRewardCommandHandler.EnergyReward, state.Character.Energy);
			Assert.IsTrue(state.AdRewards.HasClaimed(claimId));
			Assert.IsFalse(handler.TryGrantEnergy(claimId, 1));
			Assert.AreEqual(10 + AdRewardCommandHandler.EnergyReward, state.Character.Energy);
		}

		[Test]
		public void TryGrantEnergy_AtOfferThreshold_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, AdRewardCommandHandler.EnergyOfferThreshold);
			Guid claimId = Guid.NewGuid();
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			bool granted = handler.TryGrantEnergy(claimId, 1);

			Assert.IsFalse(granted);
			Assert.AreEqual(AdRewardCommandHandler.EnergyOfferThreshold, state.Character.Energy);
			Assert.IsFalse(state.AdRewards.HasClaimed(claimId));
		}

		[Test]
		public void TryGrantEnergy_EmptyClaimId_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			bool granted = handler.TryGrantEnergy(Guid.Empty, 1);

			Assert.IsFalse(granted);
			Assert.AreEqual(10, state.Character.Energy);
			Assert.AreEqual(0, state.AdRewards.Capture().Count);
		}

		[Test]
		public void TryGrantShiftBonus_EligibleShift_DepositsAndRecordsBonusOnce()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);
			Guid shiftOperationId = Guid.NewGuid();
			RecordShiftIncome(state, shiftOperationId, 1200);
			long balanceBefore = state.Character.Wallet.Balance.Cents;
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			bool granted = handler.TryGrantShiftBonus(shiftOperationId, 1);

			Assert.IsTrue(granted);
			Assert.AreEqual(balanceBefore + 600, state.Character.Wallet.Balance.Cents);
			Assert.IsTrue(state.AdRewards.HasClaimed(shiftOperationId));
			Assert.IsTrue(state.FinancialJournal.ContainsOperationId("ad-" + shiftOperationId.ToString("N")));
			Assert.IsFalse(handler.TryGrantShiftBonus(shiftOperationId, 1));
			Assert.AreEqual(balanceBefore + 600, state.Character.Wallet.Balance.Cents);
		}

		[Test]
		public void TryGrantShiftBonus_OneCentPayout_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			GameState state = CreateState(catalog, 10);
			Guid shiftOperationId = Guid.NewGuid();
			RecordShiftIncome(state, shiftOperationId, 1);
			long balanceBefore = state.Character.Wallet.Balance.Cents;
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);

			bool granted = handler.TryGrantShiftBonus(shiftOperationId, 1);

			Assert.IsFalse(granted);
			Assert.AreEqual(balanceBefore, state.Character.Wallet.Balance.Cents);
			Assert.IsFalse(state.AdRewards.HasClaimed(shiftOperationId));
			Assert.IsFalse(state.FinancialJournal.ContainsOperationId("ad-" + shiftOperationId.ToString("N")));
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
