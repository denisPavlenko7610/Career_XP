using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Localization;
using CareerXP.Infrastructure.Persistence;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class RewardedOfferViewTests
	{
		private sealed class FakeAdvertising : IAdvertisingPort
		{
			private Action<RewardedAdResult> _callback;

			public bool CanShowRewardedValue { get; set; }

			public PortStatus Status
			{
				get { return PortStatus.Available; }
			}

			public bool CanShowRewarded
			{
				get { return CanShowRewardedValue; }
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
				Action<RewardedAdResult> callback = _callback;
				_callback = null;
				callback(result);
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

		private FakeAdvertising _advertising;
		private GameSession _session;
		private ILocalizationService _localization;
		private VisualElement _parent;
		private Button _normalButton;
		private RewardedAdService _ads;
		private RewardedOfferView _view;

		[SetUp]
		public void SetUp()
		{
			ClassicCatalog catalog = new ClassicCatalogLoader(Read).Load();
			SoftwareState software = new SoftwareState(catalog.Software);
			GameState state = GameState.StartNew(
				new StartingConfig(1000, 0, 0, 100, 10, 480, 50),
				new NeedsConfig(3),
				new GameCalendar(30),
				1,
				null,
				software,
				new CourseState(catalog.Courses));
			state.Software.Restore(new SoftwareSnapshot(new[] { catalog.Software.All[0].Id }));
			_session = new GameSession();
			_session.ReplaceState(new GameSessionState(state, 1, 1));
			_advertising = new FakeAdvertising();
			AdRewardCommandHandler handler = new AdRewardCommandHandler(state, catalog.Gigs, catalog.Ranks);
			_ads = new RewardedAdService(
				_session,
				_advertising,
				new Provider(handler),
				new AutoSaveCommandService(new GameSessionSavePortAdapter(new InMemorySavePort())));
			_localization = CreateLocalization();
			_parent = new VisualElement();
			_normalButton = new Button();
			_parent.Add(_normalButton);
			_view = new RewardedOfferView(_parent, _ads, _localization);
		}

		[TearDown]
		public void TearDown()
		{
			_view.Dispose();
			_parent.RemoveFromHierarchy();
			_localization.Dispose();
			_session.Dispose();
		}

		[Test]
		public void RewardedOfferView_BackgroundLoading_HidesOfferStrip()
		{
			Assert.AreEqual(DisplayStyle.None, _view.Root.style.display.value);
			Assert.AreEqual(
				DisplayStyle.None,
				_view.Root.Q<Button>(RewardedOfferView.EnergyButtonName).style.display.value);
			Assert.IsTrue(_normalButton.enabledSelf);
		}

		[Test]
		public void RewardedOfferView_ActiveRequest_ShowsLocalizedLoadingStatus()
		{
			_advertising.CanShowRewardedValue = true;
			_view.Refresh();
			_ads.ShowForEnergyAsync();
			_view.Refresh();
			Button energyButton = _view.Root.Q<Button>(RewardedOfferView.EnergyButtonName);

			Assert.AreEqual(DisplayStyle.Flex, _view.Root.style.display.value);
			Assert.AreEqual(_localization.Get("ads.loading"), energyButton.text);
			Assert.IsFalse(energyButton.enabledSelf);
		}

		[TestCase(RewardedAdResult.Dismissed)]
		[TestCase(RewardedAdResult.Unavailable)]
		public void RewardedOfferView_RequestDeclinedOrUnavailable_HidesOffersAndKeepsNormalActionsEnabled(RewardedAdResult result)
		{
			_advertising.CanShowRewardedValue = true;
			_view.Refresh();
			_ads.ShowForEnergyAsync();
			_advertising.CanShowRewardedValue = false;
			_advertising.Complete(result);
			_view.Refresh();

			Assert.AreEqual(DisplayStyle.None, _view.Root.style.display.value);
			Assert.IsTrue(_normalButton.enabledSelf);
		}

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static ILocalizationService CreateLocalization()
		{
			string path = Path.Combine(Application.dataPath, "_Project", "Localization", "UIStrings.csv");
			string csv = File.ReadAllText(path, Encoding.UTF8);

			return new LocalizationService(new CsvLocalizationProvider(csv));
		}
	}
}