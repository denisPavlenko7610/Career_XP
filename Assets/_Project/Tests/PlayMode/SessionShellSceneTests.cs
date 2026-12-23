using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Guid = System.Guid;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using RD.Notifications;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class SessionShellSceneTests
	{
		private const string MainScene = "Main";

		private sealed class FakeSessionSavePort : IGameSessionSavePort
		{
			public int SaveCalls { get; private set; }
			public TaskCompletionSource<SaveResult<GameSessionSaveData>> PendingSave { get; set; }
			public GameSessionSaveData LastData { get; private set; }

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
				LastData = data;

				if (PendingSave != null)
				{
					return PendingSave.Task;
				}

				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(data));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		private sealed class FixedActionHandlerProvider : IGameSessionActionCommandHandlerProvider
		{
			private readonly ActionCommandHandler _handler;

			public FixedActionHandlerProvider(ActionCommandHandler handler)
			{
				_handler = handler;
			}

			public bool TryGetHandler(out ActionCommandHandler handler)
			{
				handler = _handler;

				return handler != null;
			}
		}

		private static ContentCatalog<ActionDefinition> CreateProfileActionCatalog()
		{
			ContentId actionId = ContentId.Create("test.action.profile");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.profile.name",
				60,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 25, -10, 0, 500),
				0,
				"test.handler");

			return new ContentCatalog<ActionDefinition>(new ActionDefinition[] { action });
		}

		private static GameState CreateProfileState(
			int satiety,
			int energy,
			long moneyMinor = 15000,
			int pcRating = StartingConfig.DefaultPcRating
		)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, satiety, energy, 480, pcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		private static PcEquipmentState CreateEquipment(ClassicCatalog catalog, int tier)
		{
			ContentId presetId = ContentId.Create("classic.preset." + tier.ToString(CultureInfo.InvariantCulture));
			PcPresetDefinition preset = catalog.Presets.Get(presetId);
			PcEquipmentState equipment = new PcEquipmentState(catalog.Equipment.All);

			foreach (ContentId itemId in preset.EquipmentIds)
			{
				Assert.IsTrue(equipment.TryAddOwnedItem(catalog.Equipment.Get(itemId)));
			}

			Assert.AreEqual(PcEquipmentPresetResult.Applied, equipment.ApplyPreset(preset));

			return equipment;
		}

		private static PcEquipmentDefinition GetEquipmentItem(ClassicCatalog catalog, PcEquipmentSlot slot, int tier)
		{
			foreach (PcEquipmentDefinition item in catalog.Equipment.All)
			{
				if (item.Slot == slot && item.Tier == tier)
				{
					return item;
				}
			}

			Assert.Fail("The equipment catalog is missing the requested slot tier");

			return null;
		}

		private static int GetActionDuration(GameState state, ClassicCatalog catalog, string actionId)
		{
			ContentId targetId = ContentId.Create(actionId);
			ActionQueryService query = new ActionQueryService(state, catalog.Actions, catalog.Rest, catalog.Housing, catalog.Transports);

			foreach (ActionQueryResult action in query.GetActions())
			{
				if (action.ActionId == targetId)
				{
					return action.DurationMinutes;
				}
			}

			Assert.Fail("The action projection must contain " + actionId);

			return 0;
		}

		private static int GetGigDuration(GameState state, ClassicCatalog catalog, string gigId)
		{
			ContentId targetId = ContentId.Create(gigId);
			CareerWorkProjection projection = new CareerWorkProjectionQueryService(
				state,
				catalog.Ranks,
				catalog.Gigs,
				catalog.Transports).GetProjection();

			foreach (CareerGigProjection gig in projection.Gigs)
			{
				if (gig.Id == targetId)
				{
					return gig.DurationMinutes;
				}
			}

			Assert.Fail("The gig projection must contain " + gigId);

			return 0;
		}

		private static IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
			yield return null;
		}

		private static SessionShellScreen FindShell()
		{
			SessionShellScreen[] screens = Object.FindObjectsByType<SessionShellScreen>();

			Assert.AreEqual(1, screens.Length, "Main scene must hold exactly one session shell");

			return screens[0];
		}

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static void PressKey(VisualElement target, char character, KeyCode keyCode, EventModifiers modifiers = EventModifiers.None)
		{
			using (KeyDownEvent keyDown = KeyDownEvent.GetPooled(character, keyCode, modifiers))
			{
				keyDown.target = target;
				target.SendEvent(keyDown);
			}
		}

		private static void PressNavigationCancel(VisualElement target)
		{
			using (NavigationCancelEvent navigationCancel = NavigationCancelEvent.GetPooled())
			{
				navigationCancel.target = target;
				target.SendEvent(navigationCancel);
			}
		}

		private static void Tap(Button button)
		{
			Vector2 position = button.worldBound.center;
			Event mouseDown = new Event
			{
				type = EventType.MouseDown,
				mousePosition = position,
				button = 0,
				clickCount = 1
			};

			using (PointerDownEvent pointerDown = PointerDownEvent.GetPooled(mouseDown))
			{
				pointerDown.target = button;
				button.SendEvent(pointerDown);
			}

			Event mouseUp = new Event
			{
				type = EventType.MouseUp,
				mousePosition = position,
				button = 0,
				clickCount = 1
			};

			using (PointerUpEvent pointerUp = PointerUpEvent.GetPooled(mouseUp))
			{
				pointerUp.target = button;
				button.SendEvent(pointerUp);
			}
		}

		private static IEnumerator SetLayoutWidth(VisualElement layoutRoot, float width)
		{
			layoutRoot.style.width = width;
			yield return null;
			yield return null;
		}

		[UnityTest]
		public IEnumerator MainShell_Loaded_ShowsLocalizedHeaderAndSixTabs()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;

			Assert.AreEqual(6, shell.View.TabCount);
			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			Assert.AreEqual("Money: —", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Time: —", root.Q<Label>(SessionShellView.TimeName).text);
			Assert.AreEqual("Profile", root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").text);
			Assert.IsTrue(root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").ClassListContains(SessionShellView.SelectedTabClass));

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("uk");
			yield return null;

			Assert.AreEqual("Гроші: —", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Профіль", root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;

			Assert.AreEqual("Деньги: —", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Профиль", root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").text);
		}

		[UnityTest]
		public IEnumerator TabSelection_ChangesActiveScreenWithoutAdvancingGameClock()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(15000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			long startingMinute = session.State.Clock.TotalMinutes;
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			string[] tabIds = { "finance", "pc", "software", "career", "life", "profile" };

			for (int index = 0; index < tabIds.Length; index++)
			{
				string tabId = tabIds[index];
				Button tab = root.Q<Button>(SessionShellView.TabButtonPrefix + tabId);

				Submit(tab);
				yield return null;
				yield return null;
				yield return null;

				Assert.AreEqual("classic." + tabId, shell.View.CurrentTabId);
				Assert.IsTrue(tab.ClassListContains(SessionShellView.SelectedTabClass));
				Assert.AreEqual(DisplayStyle.Flex, root.Q<VisualElement>(SessionShellView.TabPagePrefix + tabId).resolvedStyle.display);
			}

			Assert.AreEqual(startingMinute, session.State.Clock.TotalMinutes);
		}

		[UnityTest]
		public IEnumerator SessionShell_RouteStatePersistsWithinSessionAndResetsForNewSession()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before route state is tested");
			GameSession session = scope.Container.Resolve<GameSession>();
			session.ReplaceState(new GameSessionState(CreateProfileState(80, 85), 17, 1));
			Guid firstSessionId = session.SessionId;
			shell.Menu.Hide();

			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement layoutRoot = root.Q<VisualElement>(className: "shell-root");
			layoutRoot.style.flexShrink = 0f;
			layoutRoot.style.width = 390f;
			layoutRoot.style.height = 844f;
			ScrollView financeScroll = root.Q<ScrollView>("shell-finance-scroll");
			ScrollView careerScroll = root.Q<ScrollView>("shell-career-scroll");
			VisualElement financeContent = new VisualElement();
			financeContent.style.height = 1600f;
			financeContent.style.flexShrink = 0f;
			financeScroll.Add(financeContent);
			VisualElement careerContent = new VisualElement();
			careerContent.style.height = 1600f;
			careerContent.style.flexShrink = 0f;
			careerScroll.Add(careerContent);
			yield return null;
			yield return null;

			Button careerTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "career");
			Submit(careerTab);
			yield return null;
			yield return null;

			Button careerFilter = root.Q<Button>(CareerWorkPanelView.FilterName);
			string defaultCareerFilterLabel = careerFilter.text;
			Submit(careerFilter);
			string selectedCareerFilterLabel = careerFilter.text;
			Assert.AreNotEqual(defaultCareerFilterLabel, selectedCareerFilterLabel);
			Button purchasedFilter = root.Q<Button>(LearningPanelView.PurchasedFilterName);
			Button availableFilter = root.Q<Button>(LearningPanelView.AvailableFilterName);
			Submit(purchasedFilter);
			Assert.IsTrue(purchasedFilter.ClassListContains("learning-filter--selected"));
			Assert.IsFalse(availableFilter.ClassListContains("learning-filter--selected"));
			Assert.Greater(careerScroll.verticalScroller.highValue, 120f);
			careerScroll.scrollOffset = new Vector2(0f, 120f);
			yield return null;

			float careerScrollOffset = careerScroll.scrollOffset.y;
			Assert.AreEqual(120f, careerScrollOffset, 1f);
			Button financeTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "finance");
			Submit(financeTab);
			yield return null;
			yield return null;
			Assert.Greater(financeScroll.verticalScroller.highValue, 160f);
			financeScroll.scrollOffset = new Vector2(0f, 160f);
			yield return null;

			float financeScrollOffset = financeScroll.scrollOffset.y;
			Assert.AreEqual(160f, financeScrollOffset, 1f);
			shell.View.RefreshProjection();
			yield return null;
			Assert.AreEqual(financeScrollOffset, financeScroll.scrollOffset.y, 1f);
			Assert.AreEqual(careerScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(selectedCareerFilterLabel, careerFilter.text);
			Assert.IsTrue(purchasedFilter.ClassListContains("learning-filter--selected"));
			Submit(careerTab);
			yield return null;
			yield return null;
			Assert.AreEqual(careerScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(selectedCareerFilterLabel, careerFilter.text);
			Assert.IsTrue(purchasedFilter.ClassListContains("learning-filter--selected"));
			Submit(financeTab);
			yield return null;
			yield return null;
			Assert.AreEqual(financeScrollOffset, financeScroll.scrollOffset.y, 1f);

			session.ReplaceState(new GameSessionState(CreateProfileState(70, 75), 17, 1));
			Assert.AreNotEqual(firstSessionId, session.SessionId);
			yield return null;
			yield return null;

			Assert.AreEqual(0f, financeScroll.scrollOffset.y, 1f);
			Assert.AreEqual(0f, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(defaultCareerFilterLabel, careerFilter.text);
			Assert.IsTrue(availableFilter.ClassListContains("learning-filter--selected"));
			Assert.IsFalse(purchasedFilter.ClassListContains("learning-filter--selected"));
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "profile"));
			yield return null;
			yield return null;
			Assert.IsTrue(shell.View.TryNavigateBack(), "Back from the profile returns to the room");
			Assert.IsTrue(shell.View.IsRoomVisible);
			Assert.IsFalse(shell.View.TryNavigateBack());
			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			Assert.AreEqual(session.SessionId, scope.Container.Resolve<GameSession>().SessionId);
		}

		[UnityTest]
		public IEnumerator SessionShell_BackReturnsToProfileThenMenuWithoutCyclingOrChangingState()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, 12345L);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.Menu.Hide();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			long startingMinute = state.Clock.TotalMinutes;
			long startingMoney = state.Character.MoneyMinor;
			PressNavigationCancel(root);
			yield return null;
			yield return null;

			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			Assert.IsFalse(shell.Menu.IsVisible);

			PressKey(root, '\0', KeyCode.Escape);
			yield return null;
			yield return null;

			Assert.IsTrue(shell.Menu.IsVisible);
			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			shell.Menu.ShowSettings();
			PressNavigationCancel(root);
			yield return null;

			Assert.IsTrue(shell.Menu.IsVisible);
			Assert.IsFalse(shell.Menu.IsSettingsVisible);
			PressNavigationCancel(root);
			yield return null;

			Assert.IsTrue(shell.Menu.IsVisible, "Back at the main-menu boundary must not cycle to the session shell");
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
		}

		[UnityTest]
		public IEnumerator Header_ShowsFullBalanceAndKeepsSnapshotValuesAcrossNavigation()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting the header values");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, moneyMinor: 123456789012345L);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(RoomView.GoalButtonName));
			VisualElement layoutRoot = root.Q<VisualElement>(className: "shell-root");
			VisualElement header = root.Q<VisualElement>(className: "shell-header");
			Label money = root.Q<Label>(SessionShellView.MoneyName);
			Label time = root.Q<Label>(SessionShellView.TimeName);
			Label profileMoney = root.Q<Label>(ProfilePanelView.MoneyName);
			layoutRoot.style.flexGrow = 0f;
			layoutRoot.style.width = 320f;
			layoutRoot.style.height = 844f;

			yield return null;
			yield return null;

			string fullAmount = "$1,234,567,890,123.45";
			string fullHeaderBalance = "Money: " + fullAmount;
			string fullProfileBalance = "Balance: " + fullAmount;
			Assert.AreEqual(320f, layoutRoot.resolvedStyle.width, 1f);
			Assert.AreEqual(fullHeaderBalance, money.text);
			Assert.AreEqual(fullProfileBalance, profileMoney.text);
			Assert.AreEqual(WhiteSpace.Normal, money.resolvedStyle.whiteSpace);
			Assert.Greater(money.resolvedStyle.height, time.resolvedStyle.height, "A long balance must wrap instead of being clipped");
			Assert.GreaterOrEqual(money.worldBound.xMin, header.worldBound.xMin - 1f);
			Assert.LessOrEqual(money.worldBound.xMax, header.worldBound.xMax + 1f);
			Assert.LessOrEqual(time.worldBound.xMax, header.worldBound.xMax + 1f);

			string expectedTime = time.text;
			long startingMinute = session.State.Clock.TotalMinutes;
			string[] tabIds = { "finance", "pc", "software", "career", "life", "profile" };

			for (int index = 0; index < tabIds.Length; index++)
			{
				Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + tabIds[index]));
				yield return null;
				yield return null;

				Assert.AreEqual(expectedTime, time.text);
				Assert.AreEqual(startingMinute, session.State.Clock.TotalMinutes);
				Assert.AreEqual(fullHeaderBalance, money.text);
				Assert.AreEqual(fullProfileBalance, profileMoney.text);
			}
		}

		[UnityTest]
		public IEnumerator PcTab_ActiveSession_ShowsLocalizedPurchaseForecast()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting PC equipment");
			ClassicCatalog catalog = catalogProvider.Catalog;
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(15000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 1));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "pc"));
			yield return null;
			yield return null;

			VisualElement presetList = root.Q<VisualElement>(PcEquipmentPanelView.PresetListName);
			string firstPreset = PcEquipmentPanelView.PresetPrefix + "classic.preset.1";
			string secondPreset = PcEquipmentPanelView.PresetPrefix + "classic.preset.2";
			Assert.IsNotNull(presetList);
			Assert.AreEqual(5, presetList.childCount);
			Assert.AreEqual(localization.Get("classic.preset.1.name"), root.Q<Label>(firstPreset + "-name").text);
			Assert.AreEqual("Tier 1; full build price: $0.00; target rating: 10", root.Q<Label>(firstPreset + "-details").text);
			Assert.AreEqual("Current configuration", root.Q<Label>(firstPreset + "-current").text);
			Assert.IsNull(root.Q<Label>(secondPreset + "-current"));
			Assert.AreEqual(6, root.Q<VisualElement>(PcEquipmentPanelView.SlotListName).childCount);
			StringAssert.Contains("1.5", root.Q<Label>(PcEquipmentPanelView.SlotPrefix + "internet-current").text);
			StringAssert.Contains("tier 1", root.Q<Label>(PcEquipmentPanelView.SlotPrefix + "internet-current").text);

			PcEquipmentDefinition candidate = GetEquipmentItem(catalog, PcEquipmentSlot.Cpu, 2);
			string itemName = PcEquipmentPanelView.ItemPrefix + candidate.Id.Value;
			Button purchase = root.Q<Button>(PcEquipmentPanelView.PurchaseButtonPrefix + candidate.Id.Value);

			Assert.AreEqual("classic.pc", shell.View.CurrentTabId);
			Assert.AreEqual("PC rating: 10", root.Q<Label>(PcEquipmentPanelView.RatingName).text);
			Assert.AreEqual("Part rating: 2.5 → 6.25; total PC rating: 10 → 14", root.Q<Label>(itemName + "-comparison").text);
			Assert.AreEqual("Price: $62.50", root.Q<Label>(itemName + "-price").text);
			Assert.AreEqual("Trade-in: $0.00", root.Q<Label>(itemName + "-refund").text);
			Assert.AreEqual("Net cost: $62.50", root.Q<Label>(itemName + "-net").text);
			Assert.IsTrue(purchase.enabledSelf);
			Assert.AreEqual("Purchase", purchase.text);

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			StringAssert.StartsWith("Чиста вартість:", root.Q<Label>(itemName + "-net").text);
			Assert.AreEqual("Пресети ПК", root.Q<Label>(PcEquipmentPanelView.PresetSectionName + "-title").text);
			Assert.AreEqual("Поточна конфігурація", root.Q<Label>(firstPreset + "-current").text);
			StringAssert.Contains("рівень 1", root.Q<Label>(PcEquipmentPanelView.SlotPrefix + "internet-current").text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			StringAssert.StartsWith("Чистая стоимость:", root.Q<Label>(itemName + "-net").text);
			Assert.AreEqual("Пресеты ПК", root.Q<Label>(PcEquipmentPanelView.PresetSectionName + "-title").text);
			Assert.AreEqual("Текущая конфигурация", root.Q<Label>(firstPreset + "-current").text);
			StringAssert.Contains("уровень 1", root.Q<Label>(PcEquipmentPanelView.SlotPrefix + "internet-current").text);
		}

		[UnityTest]
		public IEnumerator SoftwareTab_PurchaseRefreshesLicenseAndLinkedOrders()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting software licenses");
			ClassicCatalog catalog = catalogProvider.Catalog;
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(software.PriceMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 5),
				new SoftwareState(catalog.Software));
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create("classic.rank.10"), new ContentId[0], 0));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "software"));
			yield return null;
			yield return null;

			string licenseName = SoftwarePanelView.LicensePrefix + software.Id.Value;
			Button purchase = root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value);
			Label status = root.Q<Label>(licenseName + "-status");
			Label linkedOrder = root.Q<Label>(SoftwarePanelView.OrderPrefix + "classic.gig.07-status");

			Assert.AreEqual("classic.software", shell.View.CurrentTabId);
			Assert.AreEqual("Programs", root.Q<Label>(SoftwarePanelView.TitleName).text);
			Assert.AreEqual("Not purchased", status.text);
			Assert.AreEqual("Price: $15.00", root.Q<Label>(licenseName + "-price").text);
			Assert.IsTrue(purchase.enabledSelf);
			Assert.AreEqual("Purchase", purchase.text);
			Assert.AreEqual(localization.Get("action.card.locked.software"), linkedOrder.text);
			shell.View.SetSoftwarePurchasesBusy(true);
			purchase = root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value);
			Assert.AreEqual(localization.Get("software.panel.busy"), purchase.text);
			Assert.IsFalse(purchase.enabledSelf);
			shell.View.SetSoftwarePurchasesBusy(false);
			purchase = root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value);
			Assert.IsTrue(purchase.enabledSelf);

			FakeSessionSavePort savePort = new FakeSessionSavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			SoftwarePurchaseCommandHandler handler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
			Task<AutoSaveCommandResult> purchaseTask = autoSave.HandleAsync(
				session,
				handler,
				new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));

			while (!purchaseTask.IsCompleted)
			{
				yield return null;
			}

			Assert.IsTrue(purchaseTask.Result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, purchaseTask.Result.SaveStatus);
			Assert.AreEqual(1, savePort.SaveCalls);
			CollectionAssert.Contains(savePort.LastData.Software.OwnedSoftwareIds, software.Id);
			Assert.AreEqual("Purchased", root.Q<Label>(licenseName + "-status").text);
			Assert.IsFalse(root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value).enabledSelf);
			Assert.AreEqual("Purchased", root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value).text);
			Assert.AreEqual("Available", root.Q<Label>(SoftwarePanelView.OrderPrefix + "classic.gig.07-status").text);

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			Assert.AreEqual("Придбано", root.Q<Label>(licenseName + "-status").text);
			Assert.AreEqual("Доступне", root.Q<Label>(SoftwarePanelView.OrderPrefix + "classic.gig.07-status").text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			Assert.AreEqual("Приобретено", root.Q<Label>(licenseName + "-status").text);
			Assert.AreEqual("Доступен", root.Q<Label>(SoftwarePanelView.OrderPrefix + "classic.gig.07-status").text);
		}

		[UnityTest]
		public IEnumerator SoftwareTab_PurchaseFailureRetryOnlyRefreshesProjection()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting software licenses");
			ClassicCatalog catalog = catalogProvider.Catalog;
			SoftwareDefinition software = catalog.Software.Get(ContentId.Create("classic.software.editor"));
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(software.PriceMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 5),
				new SoftwareState(catalog.Software));
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create("classic.rank.10"), new ContentId[0], 0));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "software"));
			yield return null;
			yield return null;

			Button purchase = root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value);
			Assert.IsTrue(purchase.enabledSelf);
			Assert.IsTrue(state.Character.Wallet.TrySpend(Money.FromCents(software.PriceMinor)));
			long recordedCommands = state.Log.TotalRecorded;

			Submit(purchase);

			for (int attempt = 0; attempt < 120; attempt++)
			{
				Label purchaseStatus = root.Q<Label>("software-panel-purchase-status");

				if (purchaseStatus != null && !string.IsNullOrEmpty(purchaseStatus.text))
				{
					break;
				}

				yield return null;
			}

			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			Label status = root.Q<Label>("software-panel-purchase-status");
			Button retry = root.Q<Button>("software-panel-retry");
			Assert.IsNotNull(status, "A rejected purchase must show its result");
			Assert.AreEqual(localization.Get("software.panel.status.insufficient-funds"), status.text);
			Assert.IsNotNull(retry, "A rejected purchase must offer a safe projection refresh");
			Assert.AreEqual(recordedCommands + 1, state.Log.TotalRecorded);
			Assert.IsFalse(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(0, state.Character.MoneyMinor);

			Submit(retry);
			yield return null;
			yield return null;

			Assert.AreEqual(recordedCommands + 1, state.Log.TotalRecorded, "Refreshing the projection must not repeat the purchase command");
			Assert.IsFalse(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.IsFalse(root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value).enabledSelf);

			state.Character.Wallet.Restore(Money.FromCents(software.PriceMinor * 2));
			Submit(retry);
			yield return null;
			yield return null;

			long manualPurchaseDelta;
			SoftwarePurchaseResult setupPurchase = state.Software.Purchase(
				software.Id,
				state.Character.Wallet,
				out manualPurchaseDelta);
			Assert.AreEqual(SoftwarePurchaseResult.Purchased, setupPurchase);
			Assert.AreEqual(software.PriceMinor, state.Character.MoneyMinor);
			long staleCommandCount = recordedCommands + 1;
			FakeSessionSavePort staleSavePort = new FakeSessionSavePort();
			AutoSaveCommandService staleAutoSave = new AutoSaveCommandService(staleSavePort);
			SoftwarePurchaseCommandHandler staleHandler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
			Task<AutoSaveCommandResult> staleTask = staleAutoSave.HandleAsync(
				session,
				staleHandler,
				new SoftwarePurchaseCommand(software.Id, Guid.NewGuid()));

			while (!staleTask.IsCompleted)
			{
				yield return null;
			}

			Assert.AreEqual(CommandStatus.SoftwareAlreadyOwned, staleTask.Result.CommandResult.Status);
			shell.View.ShowSoftwarePurchaseResult(staleTask.Result);

			for (int attempt = 0; attempt < 120; attempt++)
			{
				Label purchaseStatus = root.Q<Label>(SoftwarePanelView.PurchaseStatusName);

				if (purchaseStatus != null && purchaseStatus.text == localization.Get("software.panel.status.stale"))
				{
					break;
				}

				yield return null;
			}

			Assert.AreEqual(localization.Get("software.panel.status.stale"), root.Q<Label>(SoftwarePanelView.PurchaseStatusName).text);
			Assert.IsTrue(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(software.PriceMinor, state.Character.MoneyMinor);
			Assert.AreEqual(staleCommandCount + 1, state.Log.TotalRecorded);
			Submit(root.Q<Button>(SoftwarePanelView.RetryButtonName));
			yield return null;
			yield return null;

			Assert.AreEqual(staleCommandCount + 1, state.Log.TotalRecorded, "Refreshing stale software data must not repeat the purchase command");
			Assert.IsTrue(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(software.PriceMinor, state.Character.MoneyMinor);
			Assert.IsFalse(root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value).enabledSelf);

			shell.View.ShowSoftwarePurchaseError();
			Assert.AreEqual(localization.Get("software.panel.status.failed"), root.Q<Label>(SoftwarePanelView.PurchaseStatusName).text);
			Submit(root.Q<Button>(SoftwarePanelView.RetryButtonName));
			yield return null;
			yield return null;

			Assert.AreEqual(staleCommandCount + 1, state.Log.TotalRecorded, "Retrying an error state must only refresh the projection");
			Assert.IsTrue(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(software.PriceMinor, state.Character.MoneyMinor);
		}

		[UnityTest]
		public IEnumerator CareerTab_NoProjectionDoesNotLookLikeAnEmptyCatalog()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Label ordersState = root.Q<Label>("career-work-orders-empty");

			Assert.IsNotNull(ordersState);
			Assert.AreEqual(localization.Get("profile.value.unavailable"), ordersState.text);
			Assert.AreNotEqual(localization.Get("career.work.orders.empty"), ordersState.text);

			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting empty career results");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(0, 0, moneyMinor: 0, pcRating: 0);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;
			yield return null;
			Submit(root.Q<Button>(CareerWorkPanelView.FilterName));
			yield return null;

			ordersState = root.Q<Label>("career-work-orders-empty");
			Assert.IsNotNull(ordersState);
			Assert.AreEqual(localization.Get("career.work.orders.empty"), ordersState.text);
			Assert.AreNotEqual(localization.Get("profile.value.unavailable"), ordersState.text);
		}

		[UnityTest]
		public IEnumerator SoftwareTab_EmptyCatalogIsDistinctFromUnavailableProjection()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting the empty software catalog");
			ClassicCatalog catalog = catalogProvider.Catalog;
			ContentCatalog<SoftwareDefinition> emptyCatalog = new ContentCatalog<SoftwareDefinition>(new SoftwareDefinition[0]);
			GameState state = GameState.StartNew(
				new StartingConfig(0, 0, 0, 80, 85, 480, StartingConfig.DefaultPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 5),
				new SoftwareState(emptyCatalog));
			CareerWorkProjection careerWork = new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs).GetProjection();
			SoftwareProjection projection = new SoftwareProjectionQueryService(state, emptyCatalog, careerWork).GetProjection();
			VisualElement host = new VisualElement();
			SoftwarePanelView view = new SoftwarePanelView(host, localization);
			view.Display(projection);

			Label emptyMessage = host.Q<Label>("software-panel-empty");
			Assert.AreEqual(localization.Get("software.panel.empty"), emptyMessage.text);

			view.Clear();
			Assert.AreEqual(localization.Get("software.panel.unavailable"), emptyMessage.text);
			view.Dispose();
		}

		[UnityTest]
		public IEnumerator CareerTab_ShowsRankPromotionAndFiltersOrdersFromProfile()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting career data");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(15000, 0, 0, 80, 85, 480, StartingConfig.DefaultPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				courses: new CourseState(catalogProvider.Catalog.Courses));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			Guid startingSessionId = session.SessionId;
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Button careerTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "career");

			Submit(careerTab);
			yield return null;
			yield return null;
			yield return null;

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual("Rank: Beginner", root.Q<Label>(ProfilePanelView.RankName).text);
			Assert.AreEqual("Current rank: Beginner", root.Q<Label>(CareerWorkPanelView.CurrentRankName).text);
			Assert.AreEqual("Next rank: Self-taught", root.Q<Label>(CareerWorkPanelView.NextRankName).text);
			VisualElement rankLadder = root.Q<VisualElement>("career-work-rank-ladder");
			Assert.IsNotNull(rankLadder);
			Assert.AreEqual(10, rankLadder.childCount);
			Assert.AreEqual("Rank 1: Beginner", root.Q<Label>("career-work-rank-classic.rank.01-title").text);
			Assert.AreEqual("Current", root.Q<Label>("career-work-rank-classic.rank.01-status").text);
			Assert.AreEqual("Next", root.Q<Label>("career-work-rank-classic.rank.02-status").text);
			Assert.AreEqual("XP: 0 / 80 (Not met)", root.Q<Label>("career-work-rank-classic.rank.02-xp").text);
			StringAssert.Contains("Not completed", root.Q<Label>("career-work-rank-classic.rank.02-course").text);
			Assert.AreEqual("Rank 10: IT Expert", root.Q<Label>("career-work-rank-classic.rank.10-title").text);
			Assert.AreEqual(7, root.Q<VisualElement>(CareerWorkPanelView.NextRequirementsName).childCount);
			Assert.AreEqual(
				"Course: Not completed / Completed",
				root.Q<Label>(CareerWorkPanelView.NextRequirementsName + "-course-progress").text);
			Button promotionButton = root.Q<Button>(CareerWorkPanelView.PromotionButtonName);
			Assert.IsNotNull(promotionButton);
			Assert.AreEqual("Promote", promotionButton.text);
			Assert.IsFalse(promotionButton.enabledSelf, "The button must be disabled until every requirement is met");
			Button courseSolution = root.Q<Button>(CareerWorkPanelView.NextRequirementsName + "-course-solution");
			Assert.AreEqual("Open required course", courseSolution.text);

			VisualElement gigs = root.Q<VisualElement>(CareerWorkPanelView.GigListName);
			Assert.AreEqual(21, gigs.childCount);
			Assert.AreEqual("Required software: Code editor", root.Q<Label>(CareerWorkPanelView.GigCardPrefix + "classic.gig.07-software").text);
			string firstGigName = CareerWorkPanelView.GigCardPrefix + "classic.gig.01";
			Assert.AreEqual("Reward: $12.00", root.Q<Label>(firstGigName + "-reward").text);
			Assert.AreEqual("XP: 10", root.Q<Label>(firstGigName + "-xp").text);
			Assert.AreEqual("Time: 60 min", root.Q<Label>(firstGigName + "-duration").text);
			Assert.AreEqual("Energy: 8", root.Q<Label>(firstGigName + "-energy").text);
			Assert.AreEqual("Required rank: Beginner", root.Q<Label>(firstGigName + "-rank").text);
			Assert.AreEqual("Minimum PC rating: 10", root.Q<Label>(firstGigName + "-pc").text);
			TextField search = root.Q<TextField>(CareerWorkPanelView.SearchName);
			Assert.IsNotNull(search);
			Assert.AreEqual("Search side jobs", search.label);
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			long startingMinutes = state.Clock.TotalMinutes;
			ContentId startingRank = state.Career.CurrentRankId;
			string simpleScriptTitle = root.Q<Label>(CareerWorkPanelView.GigCardPrefix + "classic.gig.07-title").text;
			search.value = simpleScriptTitle.ToLowerInvariant();
			yield return null;

			Assert.AreEqual(1, gigs.childCount);
			Assert.IsNotNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.07"));
			Assert.IsNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.01"));
			CareerWorkProjection catalogProjection = new CareerWorkProjectionQueryService(
				state,
				catalogProvider.Catalog.Ranks,
				catalogProvider.Catalog.Gigs).GetProjection();
			Assert.AreEqual(21, catalogProjection.Gigs.Count);
			search.value = "not-a-side-job";
			yield return null;
			Assert.AreEqual(1, gigs.childCount);
			Assert.AreEqual(localization.Get("career.work.orders.empty"), root.Q<Label>("career-work-orders-empty").text);
			search.value = string.Empty;
			yield return null;
			Assert.AreEqual(21, gigs.childCount);
			string lockedGigName = CareerWorkPanelView.GigCardPrefix + "classic.gig.04";
			Assert.AreEqual("Rank: Beginner / Self-taught", root.Q<Label>(lockedGigName + "-rank-progress").text);
			Button rankSolution = root.Q<Button>(lockedGigName + "-solution");
			Assert.AreEqual("Review rank requirements", rankSolution.text);
			Assert.IsNull(root.Q<Button>(CareerWorkPanelView.GigCardPrefix + "classic.gig.01-solution"));
			ScrollView careerScroll = root.Q<ScrollView>("shell-career-scroll");
			Submit(rankSolution);
			yield return null;
			yield return null;
			Assert.Greater(careerScroll.scrollOffset.y, 0f);
			float requirementsOffset = careerScroll.scrollOffset.y;
			Submit(courseSolution);
			yield return null;
			yield return null;

			Assert.AreEqual("classic.career.courses", shell.View.CurrentTabId);

			for (int attempt = 0; attempt < 10 && careerScroll.scrollOffset.y >= requirementsOffset; attempt++)
			{
				yield return null;
			}

			Assert.Less(careerScroll.scrollOffset.y, requirementsOffset);
			Assert.IsTrue(shell.View.TryNavigateBack());
			yield return null;
			yield return null;
			yield return null;

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(requirementsOffset, careerScroll.scrollOffset.y, 1f);
			Submit(courseSolution);

			for (int attempt = 0; attempt < 120 && shell.View.CurrentTabId != "classic.career.courses"; attempt++)
			{
				yield return null;
			}

			ContentId courseId = ContentId.Create("classic.course.basics");
			Button purchaseCourse = root.Q<Button>(LearningPanelView.PurchaseButtonPrefix + courseId.Value);
			Assert.IsNotNull(purchaseCourse);
			Submit(purchaseCourse);

			for (int attempt = 0; attempt < 120 && !state.Courses.HasCourse(courseId); attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(state.Courses.HasCourse(courseId));
			Assert.AreEqual(startingSessionId, session.SessionId);
			Submit(root.Q<Button>(LearningPanelView.PurchasedFilterName));
			yield return null;
			Assert.AreEqual(
				localization.Get("learning.course.status.in-progress"),
				root.Q<Label>(LearningPanelView.CourseCardPrefix + courseId.Value + "-status").text);

			int remainingMinutes = -1;
			Button studyCourse = null;

			for (int attempt = 0; attempt < 120; attempt++)
			{
				studyCourse = root.Q<Button>(LearningPanelView.StudyButtonPrefix + courseId.Value);

				if (studyCourse != null && studyCourse.enabledSelf)
				{
					break;
				}

				yield return null;
			}

			Assert.IsNotNull(studyCourse);
			Assert.IsTrue(studyCourse.enabledSelf);
			Submit(studyCourse);

			for (int attempt = 0; attempt < 120; attempt++)
			{
				state.Courses.TryGetRemainingMinutes(courseId, out remainingMinutes);

				if (remainingMinutes == 60)
				{
					break;
				}

				yield return null;
			}

			Assert.AreEqual(60, remainingMinutes);

			for (int attempt = 0; attempt < 120; attempt++)
			{
				studyCourse = root.Q<Button>(LearningPanelView.StudyButtonPrefix + courseId.Value);

				if (studyCourse != null && studyCourse.enabledSelf)
				{
					break;
				}

				yield return null;
			}

			Assert.IsNotNull(studyCourse);
			Assert.IsTrue(studyCourse.enabledSelf);
			Submit(studyCourse);

			for (int attempt = 0; attempt < 120; attempt++)
			{
				state.Courses.TryGetRemainingMinutes(courseId, out remainingMinutes);

				if (remainingMinutes == 0)
				{
					break;
				}

				yield return null;
			}

			Assert.AreEqual(0, remainingMinutes);
			Assert.AreEqual(
				"Course: Completed / Completed",
				root.Q<Label>(CareerWorkPanelView.NextRequirementsName + "-course-progress").text);
			Assert.AreEqual(
				localization.Get("learning.course.status.completed"),
				root.Q<Label>(LearningPanelView.CourseCardPrefix + courseId.Value + "-status").text);
			Assert.IsTrue(root.Q<Button>(CareerWorkPanelView.PromotionButtonName).enabledSelf);
			Assert.AreEqual(startingSessionId, session.SessionId);
			Assert.IsTrue(shell.View.TryNavigateBack());

			for (int attempt = 0; attempt < 120 && shell.View.CurrentTabId != "classic.career"; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			startingMoney = state.Character.MoneyMinor;
			startingXp = state.Character.Xp;
			startingMinutes = state.Clock.TotalMinutes;
			startingRank = state.Career.CurrentRankId;

			Button filter = root.Q<Button>(CareerWorkPanelView.FilterName);
			Submit(filter);
			yield return null;

			Assert.AreEqual(3, gigs.childCount);
			Assert.IsNotNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.01"));
			Assert.IsNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.04"));
			Assert.AreEqual("Show all orders", filter.text);
			search.value = "classic.gig.07";
			yield return null;
			Assert.AreEqual(1, gigs.childCount);
			Assert.AreEqual(localization.Get("career.work.orders.empty"), root.Q<Label>("career-work-orders-empty").text);
			search.value = string.Empty;
			yield return null;
			Assert.AreEqual(3, gigs.childCount);
			catalogProjection = new CareerWorkProjectionQueryService(
				state,
				catalogProvider.Catalog.Ranks,
				catalogProvider.Catalog.Gigs).GetProjection();
			Assert.AreEqual(21, catalogProjection.Gigs.Count);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(startingXp, state.Character.Xp);
			Assert.AreEqual(startingMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(startingRank, state.Career.CurrentRankId);
			Submit(filter);
			yield return null;
			Assert.AreEqual(21, gigs.childCount);

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			Assert.AreEqual("Поточний", root.Q<Label>("career-work-rank-classic.rank.01-status").text);
			Assert.AreEqual("Пошук підробітків", search.label);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			Assert.AreEqual("Текущий", root.Q<Label>("career-work-rank-classic.rank.01-status").text);
			Assert.AreEqual("Поиск подработок", search.label);
		}

		[UnityTest]
		public IEnumerator CareerWork_WorkBlocksShowQueryForecastAndCreditPaymentImmediately()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before testing career work blocks");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;

			string[] actionIds =
			{
				"classic.action.work_1",
				"classic.action.work_2",
				"classic.action.work_4"
			};
			string[] expectedTimes = { "Time: 60 min", "Time: 120 min", "Time: 240 min" };
			string[] expectedRewards = { "Reward: $8.00", "Reward: $16.00", "Reward: $32.00" };
			string[] expectedXp = { "XP: +10", "XP: +20", "XP: +40" };
			string[] expectedEnergy = { "Energy: \u22128", "Energy: \u221216", "Energy: \u221232" };

			for (int index = 0; index < actionIds.Length; index++)
			{
				VisualElement card = root.Q<VisualElement>("action-card-" + actionIds[index]);
				Assert.IsNotNull(card, "The career page must show each work block as an action choice");
				Assert.AreEqual(expectedTimes[index], card.Q<Label>(ActionCardView.TimeName).text);
				Assert.AreEqual(expectedRewards[index], card.Q<Label>(ActionCardView.RewardName).text);
				Assert.AreEqual(expectedXp[index], card.Q<Label>(ActionCardView.XpName).text);
				Assert.AreEqual(expectedEnergy[index], card.Q<Label>(ActionCardView.EnergyName).text);
				Assert.IsTrue(card.Q<Button>(ActionCardView.PerformButtonName).enabledSelf);
			}

			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			long startingMinute = state.Clock.TotalMinutes;
			long startingRevision = session.Revision;
			int startingEnergy = state.Character.Energy;
			int startingSatiety = state.Character.Satiety;
			VisualElement twoHourCard = root.Q<VisualElement>("action-card-classic.action.work_2");
			Submit(twoHourCard.Q<Button>(ActionCardView.PerformButtonName));

			for (int attempt = 0; attempt < 120 && session.Revision == startingRevision; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(startingMoney + 1600, state.Character.MoneyMinor);
			Assert.AreEqual(startingXp + 20, state.Character.Xp);
			Assert.AreEqual(startingMinute + 120, state.Clock.TotalMinutes);
			Assert.AreEqual(startingEnergy - 16, state.Character.Energy);
			Assert.AreEqual(startingSatiety - 6, state.Character.Satiety);
			Assert.AreEqual("Money: $166.00", root.Q<Label>(SessionShellView.MoneyName).text);
		}

		[UnityTest]
		public IEnumerator CareerPromotion_ClickExecutesCommandAndRefreshesAfterSuccess()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before testing career promotion");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			state.Character.AddXp(80);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;

			Button promotionButton = root.Q<Button>("career-work-promotion");
			Assert.IsNotNull(promotionButton, "The next-rank promotion button must be shown");
			Assert.IsTrue(promotionButton.enabledSelf, "The button must be enabled when all requirements are met");
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			long startingMinute = state.Clock.TotalMinutes;

			Submit(promotionButton);

			Label promotionFeedback = root.Q<Label>(CareerWorkPanelView.PromotionFeedbackName);
			for (int attempt = 0; attempt < 60 && string.IsNullOrEmpty(promotionFeedback.text); attempt++)
			{
				yield return null;
			}

			Assert.AreEqual("classic.rank.02", state.Career.CurrentRankId.Value);
			Assert.AreEqual("Current rank: Self-taught", root.Q<Label>(CareerWorkPanelView.CurrentRankName).text);
			Assert.AreEqual("Promoted to Self-taught", root.Q<Label>("career-work-promotion-feedback").text);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(startingXp, state.Character.Xp);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
		}

		[UnityTest]
		public IEnumerator CareerPromotion_RefusedStaleRequirementsDoNotChangeResources()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before testing a refused promotion");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			state.Character.AddXp(80);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;

			Button promotionButton = root.Q<Button>("career-work-promotion");
			Assert.IsNotNull(promotionButton, "The next-rank promotion button must be shown");
			Assert.IsTrue(promotionButton.enabledSelf, "The button must use the current eligible projection");
			state.Career.Restore(new CareerProgressionSnapshot(
				ContentId.Create("classic.rank.01"),
				new ContentId[0],
				0));
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			long startingMinute = state.Clock.TotalMinutes;
			int startingSatiety = state.Character.Satiety;
			int startingEnergy = state.Character.Energy;
			long startingRevision = session.Revision;

			Submit(promotionButton);

			for (int attempt = 0; attempt < 60 && string.IsNullOrEmpty(root.Q<Label>("career-work-promotion-feedback")?.text); attempt++)
			{
				yield return null;
			}

			Assert.AreEqual("classic.rank.01", state.Career.CurrentRankId.Value);
			Assert.AreEqual("Current rank: Beginner", root.Q<Label>(CareerWorkPanelView.CurrentRankName).text);
			StringAssert.StartsWith("Promotion refused:", root.Q<Label>("career-work-promotion-feedback").text);
			Assert.IsFalse(promotionButton.enabledSelf, "The stale button must be disabled after refusal refreshes the projection");
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(startingXp, state.Character.Xp);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(startingSatiety, state.Character.Satiety);
			Assert.AreEqual(startingEnergy, state.Character.Energy);
			Assert.AreEqual(startingRevision, session.Revision);
		}

		[UnityTest]
		public IEnumerator CareerTab_MaximumRankShowsCompletedLadderWithoutNextPromotion()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting the maximum rank");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, moneyMinor: 12000);
			state.Career.Restore(new CareerProgressionSnapshot(ContentId.Create("classic.rank.10"), new ContentId[0], 1));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;

			VisualElement rankLadder = root.Q<VisualElement>("career-work-rank-ladder");
			Assert.AreEqual(10, rankLadder.childCount);
			Assert.AreEqual("Highest rank reached", root.Q<Label>(CareerWorkPanelView.NextRankName).text);
			Assert.AreEqual("Current", root.Q<Label>("career-work-rank-classic.rank.10-status").text);
			Assert.AreEqual("Reached", root.Q<Label>("career-work-rank-classic.rank.01-status").text);
			Assert.AreEqual(string.Empty, root.Q<Label>(CareerWorkPanelView.PromotionStatusName).text);
			Assert.IsFalse(root.Q<Button>(CareerWorkPanelView.PromotionButtonName).enabledSelf);
		}

		[UnityTest]
		public IEnumerator CareerTab_PcLockedGigShowsProgressAndRoutesToComputer()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			shell.Menu.Hide();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting career data");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, pcRating: 9);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;
			yield return null;

			string gigName = CareerWorkPanelView.GigCardPrefix + "classic.gig.01";
			Label pcProgress = root.Q<Label>(gigName + "-pc-progress");
			Button solution = root.Q<Button>(gigName + "-solution");

			Assert.IsNotNull(pcProgress);
			Assert.AreEqual("PC rating: 9 / 10", pcProgress.text);
			Assert.IsNotEmpty(root.Q<Label>(gigName + "-status").text);
			Assert.IsNotNull(solution);
			Assert.AreEqual("Upgrade your computer", solution.text);
			ScrollView careerScroll = root.Q<ScrollView>("shell-career-scroll");
			VisualElement retainedContent = new VisualElement();
			retainedContent.style.height = 1200f;
			retainedContent.style.flexShrink = 0f;
			careerScroll.Add(retainedContent);
			yield return null;
			yield return null;

			careerScroll.scrollOffset = new Vector2(0f, careerScroll.verticalScroller.highValue / 2f);
			yield return null;

			float startingScrollOffset = careerScroll.scrollOffset.y;
			Assert.Greater(startingScrollOffset, 0f);
			long startingMinute = state.Clock.TotalMinutes;
			long startingMoney = state.Character.MoneyMinor;
			Submit(solution);
			yield return null;
			yield return null;

			Assert.AreEqual("classic.pc", shell.View.CurrentTabId);
			PressKey(root, '\0', KeyCode.Escape);

			for (int attempt = 0; attempt < 10 && shell.View.CurrentTabId != "classic.career"; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.IsNotNull(careerScroll.panel);
			Assert.AreEqual(startingScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
		}

		[UnityTest]
		public IEnumerator CareerTab_EnergyLockedGigShowsProgressAndRoutesToLife()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting career data");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 7);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;
			yield return null;

			string gigName = CareerWorkPanelView.GigCardPrefix + "classic.gig.01";
			Label energyProgress = root.Q<Label>(gigName + "-energy-progress");
			Button solution = root.Q<Button>(gigName + "-solution");

			Assert.IsNotNull(energyProgress);
			Assert.AreEqual("Energy: 7 / 8", energyProgress.text);
			Assert.IsNotEmpty(root.Q<Label>(gigName + "-status").text);
			Assert.IsNotNull(solution);
			Assert.AreEqual("Restore energy and satiety", solution.text);
			Submit(solution);
			yield return null;
			yield return null;

			Assert.AreEqual("classic.life", shell.View.CurrentTabId);
			Assert.IsTrue(shell.View.TryNavigateBack());

			for (int attempt = 0; attempt < 10 && shell.View.CurrentTabId != "classic.career"; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
		}

		[UnityTest]
		public IEnumerator CareerTab_SoftwareLockedGigShowsProgressAndRoutesToPrograms()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting career data");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			ClassicCatalog catalog = catalogProvider.Catalog;
			CareerRankDefinition rankOne = catalog.Ranks.Get(ContentId.Create("classic.rank.01"));
			CareerRankDefinition rankTwo = catalog.Ranks.Get(ContentId.Create("classic.rank.02"));
			CareerRankDefinition rankThree = catalog.Ranks.Get(ContentId.Create("classic.rank.03"));
			Assert.IsTrue(state.Career.TryPromote(rankOne, rankTwo));
			Assert.IsTrue(state.Career.TryPromote(rankTwo, rankThree));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;
			yield return null;

			string gigName = CareerWorkPanelView.GigCardPrefix + "classic.gig.07";
			Label softwareProgress = root.Q<Label>(gigName + "-software-progress");
			Button solution = root.Q<Button>(gigName + "-solution");

			Assert.IsNotNull(softwareProgress);
			Assert.AreEqual("Software: not owned / Code editor", softwareProgress.text);
			Assert.IsNotEmpty(root.Q<Label>(gigName + "-status").text);
			Assert.IsNotNull(solution);
			Assert.AreEqual("Browse programs", solution.text);
			Submit(solution);
			yield return null;
			yield return null;

			Assert.AreEqual("classic.software", shell.View.CurrentTabId);
			Assert.IsTrue(shell.View.TryNavigateBack());

			for (int attempt = 0; attempt < 10 && shell.View.CurrentTabId != "classic.career"; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
		}

		[UnityTest]
		public IEnumerator Profile_AfterSuccessfulCommand_RefreshesFromCommittedSnapshot()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			ContentCatalog<ActionDefinition> actions = CreateProfileActionCatalog();
			ActionDefinition action = actions.All[0];
			ActionCommandHandler handler = new ActionCommandHandler(state, actions);
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);

			Assert.AreEqual("Rank: Beginner", root.Q<Label>(ProfilePanelView.RankName).text);
			Assert.AreEqual("IT XP: 0", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual("Karma: 0 — Citizen", root.Q<Label>(ProfilePanelView.KarmaName).text);
			Assert.AreEqual("PC rating: 10", root.Q<Label>(ProfilePanelView.PcRatingName).text);
			Assert.AreEqual("Balance: $150.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("Time: Day 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);

			Task<AutoSaveCommandResult> commandTask = autoSave.HandleAsync(
				session,
				handler,
				new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid()));

			while (!commandTask.IsCompleted)
			{
				yield return null;
			}

			Assert.IsTrue(commandTask.Result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, commandTask.Result.SaveStatus);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual("Money: $155.00", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Time: Day 1, 09:00", root.Q<Label>(SessionShellView.TimeName).text);
			Assert.AreEqual("IT XP: 25", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual("PC rating: 10", root.Q<Label>(ProfilePanelView.PcRatingName).text);
			Assert.AreEqual("Balance: $155.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual(77f, root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).value);
			Assert.AreEqual(75f, root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).value);
			Assert.AreEqual("77/100", root.Q<Label>(ProfilePanelView.SatietyValueName).text);
			Assert.AreEqual("75/100", root.Q<Label>(ProfilePanelView.EnergyValueName).text);
		}

		[UnityTest]
		public IEnumerator Profile_RefusedCommand_DoesNotChangeDisplayedSnapshot()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			ContentCatalog<ActionDefinition> actions = CreateProfileActionCatalog();
			ActionCommandHandler handler = new ActionCommandHandler(state, actions);
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			ActionDefinition action = actions.All[0];

			Task<AutoSaveCommandResult> commandTask = autoSave.HandleAsync(
				session,
				handler,
				new PerformActionCommand(action.Id, action.DurationMinutes - 1, Guid.NewGuid()));

			while (!commandTask.IsCompleted)
			{
				yield return null;
			}

			Assert.AreEqual(CommandStatus.InvalidDuration, commandTask.Result.CommandResult.Status);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual("IT XP: 0", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual("Balance: $150.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("Career status", root.Q<Label>(ProfilePanelView.CareerSectionHeadingName).text);
			Assert.AreEqual("Money", root.Q<Label>(ProfilePanelView.MoneySectionHeadingName).text);
			Assert.AreEqual("Needs", root.Q<Label>(ProfilePanelView.NeedsSectionHeadingName).text);
			Assert.AreEqual(80f, root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).value);
			Assert.AreEqual(85f, root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).value);
			Assert.AreEqual("Time: Day 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);
		}

		[UnityTest]
		public IEnumerator SessionShell_AfterActionCommit_BindsCardsFromUpdatedProjection()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			if (!catalogProvider.IsLoaded)
			{
				Task catalogLoadTask = catalogProvider.LoadAsync();

				while (!catalogLoadTask.IsCompleted)
				{
					yield return null;
				}

				Assert.IsFalse(catalogLoadTask.IsFaulted, catalogLoadTask.Exception?.ToString());
			}

			GameState state = CreateProfileState(100, 15, 25000);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalogProvider.Catalog.Actions);

			Assert.IsTrue(query.TryGetProjection(out GameSessionProjection before));
			Assert.IsNotEmpty(before.Actions);

			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement careerPage = root.Q<VisualElement>(SessionShellView.TabPagePrefix + "career");
			VisualElement[] boundCards = new VisualElement[before.Actions.Count];

			for (int index = 0; index < before.Actions.Count; index++)
			{
				ActionQueryResult action = before.Actions[index];
				VisualElement card = careerPage.Q<VisualElement>("action-card-" + action.ActionId.Value);

				Assert.IsNotNull(card, "Every query action must have a bound card: " + action.ActionId.Value);
				Assert.AreEqual(action.IsAvailable, card.Q<Button>(ActionCardView.PerformButtonName).enabledSelf);
				boundCards[index] = card;
			}

			ActionQueryResult availableAction = default(ActionQueryResult);
			bool hasAvailableAction = false;

			foreach (ActionQueryResult action in before.Actions)
			{
				if (action.ActionId.Value == "classic.action.pc_upgrade_office")
				{
					availableAction = action;
					hasAvailableAction = action.IsAvailable;

					break;
				}
			}

			Assert.IsTrue(hasAvailableAction, "The office PC upgrade must be available at the exact price");

			ActionCommandHandler handler = new ActionCommandHandler(state, catalogProvider.Catalog.Actions);
			FakeSessionSavePort savePort = new FakeSessionSavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			PerformActionCommand command = new PerformActionCommand(
				availableAction.ActionId,
				availableAction.DurationMinutes,
				Guid.NewGuid());

			Task<AutoSaveCommandResult> commandTask = autoSave.HandleAsync(
				session,
				handler,
				command);

			while (!commandTask.IsCompleted)
			{
				yield return null;
			}

			Assert.IsTrue(commandTask.Result.CommandResult.Succeeded);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(25, state.PcRating);
			Assert.AreEqual("PC rating: 25", root.Q<Label>(ProfilePanelView.PcRatingName).text);
			Assert.AreEqual("Balance: $0.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("Time: Day 1, 08:05", root.Q<Label>(SessionShellView.TimeName).text);
			Assert.IsTrue(query.TryGetProjection(out GameSessionProjection after));
			Assert.AreEqual(before.Revision + 1, after.Revision);
			bool actionIsUnavailable = false;

			for (int index = 0; index < after.Actions.Count; index++)
			{
				ActionQueryResult action = after.Actions[index];
				VisualElement card = careerPage.Q<VisualElement>("action-card-" + action.ActionId.Value);

				Assert.AreSame(boundCards[index], card);
				Assert.AreEqual(action.IsAvailable, card.Q<Button>(ActionCardView.PerformButtonName).enabledSelf);

				if (action.ActionId.Value == availableAction.ActionId.Value)
				{
					actionIsUnavailable = !action.IsAvailable;
					Assert.AreEqual(
						"PC rating after action: 25",
						card.Q<Label>(ActionCardView.PcRatingName).text);
					Assert.AreEqual(
						"Unavailable: this PC level is already owned.",
						card.Q<Label>(ActionCardView.FailureMessageName).text);
				}
			}

			Assert.IsTrue(actionIsUnavailable, "The action must be disabled after committed energy loss");
		}

		[UnityTest]
		public IEnumerator ActionCard_DelayedSaveBlocksRepeatedTapUntilReady()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before testing action busy state");
			ClassicCatalog catalog = catalogProvider.Catalog;
			ActionDefinition action = catalog.Actions.Get(ContentId.Create("classic.action.simple_order"));
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			NotificationCenter notifications = scope.Container.Resolve<NotificationCenter>();
			GameState state = CreateProfileState(100, 100);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 17, 1));
				ActionCommandHandler handler = new ActionCommandHandler(state, catalog.Actions);
				FixedActionHandlerProvider handlerProvider = new FixedActionHandlerProvider(handler);
				FakeSessionSavePort savePort = new FakeSessionSavePort();
				savePort.PendingSave = new TaskCompletionSource<SaveResult<GameSessionSaveData>>();
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				ActionCommandFeedbackService feedback = new ActionCommandFeedbackService(
					session,
					handlerProvider,
					autoSave,
					notifications,
					localization);
				ActionQueryResult actionResult = default;
				bool hasActionResult = false;

				foreach (ActionQueryResult result in new ActionQueryService(state, catalog.Actions).GetActions())
				{
					if (result.ActionId == action.Id)
					{
						actionResult = result;
						hasActionResult = true;

						break;
					}
				}

				Assert.IsTrue(hasActionResult);
				SessionShellScreen shell = FindShell();
				shell.Menu.Hide();
				yield return null;

				VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
				List<PerformActionCommand> submittedCommands = new List<PerformActionCommand>();
				List<Task> commandTasks = new List<Task>();
				ActionCardView card = null;
				card = new ActionCardView(
					root,
					actionResult,
					localization.Get(action.NameKey),
					localization,
					command =>
					{
						submittedCommands.Add(command);
						commandTasks.Add(feedback.ExecuteAsync(command));
					});
				feedback.CommandHandled += command => card.SetBusy(command.OperationId, false);

				using (card)
				{
					Guid uiSessionId = Guid.NewGuid();
					card.Refresh(actionResult, localization.Get(action.NameKey), uiSessionId, 0);
					card.Root.style.position = Position.Absolute;
					card.Root.style.left = 0f;
					card.Root.style.top = 0f;
					yield return null;

					Button performButton = card.Root.Q<Button>(ActionCardView.PerformButtonName);
					Tap(performButton);
					long moneyAfterFirstCommand = state.Character.MoneyMinor;
					long xpAfterFirstCommand = state.Character.Xp;
					bool busyAfterFirstCommand = !performButton.enabledSelf;
					ActionQueryResult refreshedAction = default;
					bool hasRefreshedAction = false;

					foreach (ActionQueryResult result in new ActionQueryService(state, catalog.Actions).GetActions())
					{
						if (result.ActionId == action.Id)
						{
							refreshedAction = result;
							hasRefreshedAction = true;
							break;
						}
					}

					Assert.IsTrue(hasRefreshedAction);
					card.Refresh(refreshedAction, localization.Get(action.NameKey), uiSessionId, 1);
					bool busyAfterProjectionRefresh = !performButton.enabledSelf;
					Tap(performButton);
					Submit(performButton);
					int submittedWhileSavePending = submittedCommands.Count;
					long moneyWhileSavePending = state.Character.MoneyMinor;
					long xpWhileSavePending = state.Character.Xp;
					savePort.PendingSave.SetResult(SaveResult<GameSessionSaveData>.Success(null));

					for (int index = 0; index < commandTasks.Count; index++)
					{
						while (!commandTasks[index].IsCompleted)
						{
							yield return null;
						}
					}

					Assert.IsTrue(busyAfterFirstCommand, "An action must remain busy while its save is pending");
					Assert.IsTrue(busyAfterProjectionRefresh, "A projection refresh must not unlock an action with a pending result");
					Assert.AreEqual(1, submittedWhileSavePending, "A repeated tap must not submit another operation");
					Assert.AreEqual(moneyAfterFirstCommand, moneyWhileSavePending);
					Assert.AreEqual(xpAfterFirstCommand, xpWhileSavePending);
					Assert.AreEqual(1, submittedCommands.Count);
					Assert.IsTrue(performButton.enabledSelf, "The action must return to ready after its save completes");
					Assert.AreNotEqual(Guid.Empty, submittedCommands[0].OperationId);

					Submit(performButton);

					Assert.AreEqual(2, submittedCommands.Count);
					Assert.AreNotEqual(submittedCommands[0].OperationId, submittedCommands[1].OperationId);

					while (!commandTasks[1].IsCompleted)
					{
						yield return null;
					}
				}
			}
		}

		[UnityTest]
		public IEnumerator ActionFeedback_UpdatesHeaderAndProfileForSuccessfulRevisionAndRefusal()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			if (!catalogProvider.IsLoaded)
			{
				Task catalogLoadTask = catalogProvider.LoadAsync();

				while (!catalogLoadTask.IsCompleted)
				{
					yield return null;
				}

				Assert.IsFalse(catalogLoadTask.IsFaulted, catalogLoadTask.Exception?.ToString());
			}

			ContentCatalog<ActionDefinition> actions = catalogProvider.Catalog.Actions;
			ActionDefinition action = actions.Get(ContentId.Create("classic.action.simple_order"));
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			NotificationCenter notifications = scope.Container.Resolve<NotificationCenter>();
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(100, 100);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = FindShell().GetComponent<UIDocument>().rootVisualElement;

			Assert.AreEqual("Money: $150.00", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Balance: $150.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("IT XP: 0", root.Q<Label>(ProfilePanelView.XpName).text);

			FakeSessionSavePort savePort = new FakeSessionSavePort();
			ActionCommandFeedbackService feedback = new ActionCommandFeedbackService(
				session,
				new FixedActionHandlerProvider(new ActionCommandHandler(state, actions)),
				new AutoSaveCommandService(savePort),
				notifications,
				localization);
			PerformActionCommand command = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
			Task task = feedback.ExecuteAsync(command);

			while (!task.IsCompleted)
			{
				yield return null;
			}

			Assert.IsFalse(task.IsFaulted, task.Exception?.ToString());
			Assert.AreEqual(1, session.Revision);
			Assert.IsTrue(new GameSessionProjectionQueryService(session, actions).TryGetProjection(out GameSessionProjection projection));
			Assert.AreEqual(session.Revision, projection.Revision);
			Assert.AreEqual(16200, projection.Snapshot.MoneyMinor);
			Assert.AreEqual(10, projection.Snapshot.Xp);
			Assert.AreEqual("Money: $162.00", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Balance: $162.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("IT XP: 10", root.Q<Label>(ProfilePanelView.XpName).text);

			Notification success = null;

			foreach (Notification notification in notifications.Visible)
			{
				if (notification.Key == "action-result")
				{
					success = notification;
				}
			}

			Assert.IsNotNull(success);
			Assert.AreEqual("Money: +$12.00; XP: +10", success.Message);

			GameState refusedState = CreateProfileState(80, 0);
			session.ReplaceState(new GameSessionState(refusedState, 17, 1));
			FakeSessionSavePort refusedSavePort = new FakeSessionSavePort();
			ActionCommandFeedbackService refusedFeedback = new ActionCommandFeedbackService(
				session,
				new FixedActionHandlerProvider(new ActionCommandHandler(refusedState, actions)),
				new AutoSaveCommandService(refusedSavePort),
				notifications,
				localization);
			Task refusedTask = refusedFeedback.ExecuteAsync(
				new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid()));

			Assert.IsTrue(refusedTask.IsCompleted);
			Assert.AreEqual(0, refusedSavePort.SaveCalls);
			Assert.AreEqual(0, session.Revision);
			Assert.AreEqual(480, refusedState.Clock.TotalMinutes);
			Assert.AreEqual(15000, refusedState.Character.MoneyMinor);
			Assert.AreEqual(0, refusedState.Character.Xp);
			Assert.IsTrue(new GameSessionProjectionQueryService(session, actions).TryGetProjection(out projection));
			Assert.AreEqual(session.Revision, projection.Revision);
			Assert.AreEqual("Money: $150.00", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Balance: $150.00", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("IT XP: 0", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual(1, success.Count);

			Notification failure = null;

			foreach (Notification notification in notifications.Visible)
			{
				if (notification.Kind == NotificationKind.Error)
				{
					failure = notification;
				}
			}

			Assert.IsNotNull(failure);
			Assert.AreEqual("Unavailable: not enough energy.", failure.Message);
		}

		[UnityTest]
		public IEnumerator ActionFeedback_DelayedSaveBlocksDuplicateAndCoalescesSuccess()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			if (!catalogProvider.IsLoaded)
			{
				Task catalogLoadTask = catalogProvider.LoadAsync();

				while (!catalogLoadTask.IsCompleted)
				{
					yield return null;
				}

				Assert.IsFalse(catalogLoadTask.IsFaulted, catalogLoadTask.Exception?.ToString());
			}

			ContentCatalog<ActionDefinition> actions = catalogProvider.Catalog.Actions;
			ActionDefinition action = actions.Get(ContentId.Create("classic.action.simple_order"));
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			NotificationCenter notifications = scope.Container.Resolve<NotificationCenter>();

			using (GameSession session = new GameSession())
			{
				GameState state = CreateProfileState(100, 100);
				session.ReplaceState(new GameSessionState(state, 17, 1));
				ActionCommandHandler handler = new ActionCommandHandler(state, actions);
				FixedActionHandlerProvider handlerProvider = new FixedActionHandlerProvider(handler);
				FakeSessionSavePort savePort = new FakeSessionSavePort();
				savePort.PendingSave = new TaskCompletionSource<SaveResult<GameSessionSaveData>>();
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				ActionCommandFeedbackService feedback = new ActionCommandFeedbackService(
					session,
					handlerProvider,
					autoSave,
					notifications,
					localization);
				int commandHandledCount = 0;
				feedback.CommandHandled += command => commandHandledCount++;
				PerformActionCommand firstCommand = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
				Task firstTask = feedback.ExecuteAsync(firstCommand);

				Assert.IsFalse(firstTask.IsCompleted);
				Assert.AreEqual(0, commandHandledCount);
				Assert.AreEqual(1, savePort.SaveCalls);
				Assert.AreEqual(16200, state.Character.MoneyMinor);
				Assert.AreEqual(10, state.Character.Xp);
				Assert.AreEqual(1, session.Revision);

				PerformActionCommand secondCommand = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
				Task secondTask = feedback.ExecuteAsync(secondCommand);

				Assert.IsFalse(secondTask.IsCompleted);
				Assert.AreEqual(0, commandHandledCount);
				Assert.AreEqual(1, savePort.SaveCalls);
				Assert.AreEqual(17400, state.Character.MoneyMinor);
				Assert.AreEqual(20, state.Character.Xp);
				Assert.AreEqual(2, session.Revision);

				savePort.PendingSave.SetResult(SaveResult<GameSessionSaveData>.Success(null));

				while (!firstTask.IsCompleted)
				{
					yield return null;
				}

				while (!secondTask.IsCompleted)
				{
					yield return null;
				}

				Assert.AreEqual(2, commandHandledCount);
				Assert.AreEqual(2, savePort.SaveCalls);
				Assert.AreEqual(17400, savePort.LastData.Character.Money.Cents);
				Assert.AreEqual(20, savePort.LastData.Character.Xp);

				Notification success = null;

				foreach (Notification notification in notifications.Visible)
				{
					if (notification.Key == "action-result")
					{
						success = notification;
					}
				}

				Assert.IsNotNull(success);
				Assert.AreEqual(NotificationKind.Success, success.Kind);
				Assert.AreEqual("Money: +$12.00; XP: +10", success.Message);
				Assert.AreEqual(2, success.Count);
				VisualElement notificationRoot = FindShell()
					.GetComponent<UIDocument>()
					.rootVisualElement
					.Q<VisualElement>("notifications");
				Assert.IsNotNull(notificationRoot);
				Assert.IsTrue(notificationRoot.ClassListContains("rd-notifications--bottom-center"));
				Assert.IsNotNull(notificationRoot.Q<VisualElement>(className: "rd-toast--success"));

				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, actions);
				Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
				Assert.AreEqual(17400, projection.Snapshot.MoneyMinor);
				Assert.AreEqual(20, projection.Snapshot.Xp);
			}
		}

		[UnityTest]
		public IEnumerator ActionFeedback_SaveWarningHasPriorityOverQueuedSuccess()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			if (!catalogProvider.IsLoaded)
			{
				Task catalogLoadTask = catalogProvider.LoadAsync();

				while (!catalogLoadTask.IsCompleted)
				{
					yield return null;
				}

				Assert.IsFalse(catalogLoadTask.IsFaulted, catalogLoadTask.Exception?.ToString());
			}

			ContentCatalog<ActionDefinition> actions = catalogProvider.Catalog.Actions;
			ActionDefinition action = actions.Get(ContentId.Create("classic.action.simple_order"));
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			NotificationCenter notifications = scope.Container.Resolve<NotificationCenter>();
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(100, 100);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			notifications.Post(new NotificationRequest("Background one", NotificationKind.Info, duration: NotificationRequest.StickyDuration));
			notifications.Post(new NotificationRequest("Background two", NotificationKind.Info, duration: NotificationRequest.StickyDuration));
			notifications.Post(new NotificationRequest("Background three", NotificationKind.Info, duration: NotificationRequest.StickyDuration));

			FakeSessionSavePort savePort = new FakeSessionSavePort
			{
				PendingSave = new TaskCompletionSource<SaveResult<GameSessionSaveData>>()
			};
			ActionCommandFeedbackService feedback = new ActionCommandFeedbackService(
				session,
				new FixedActionHandlerProvider(new ActionCommandHandler(state, actions)),
				new AutoSaveCommandService(savePort),
				notifications,
				localization);
			Task task = feedback.ExecuteAsync(
				new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid()));

			Assert.IsFalse(task.IsCompleted);
			Assert.AreEqual(3, notifications.Visible.Count);
			Assert.AreEqual(1, notifications.QueuedCount);
			savePort.PendingSave.SetResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed));

			while (!task.IsCompleted)
			{
				yield return null;
			}

			Assert.IsFalse(task.IsFaulted, task.Exception?.ToString());
			Assert.AreEqual(2, notifications.QueuedCount);
			notifications.Visible[0].Dismiss();
			notifications.Visible[0].Dismiss();

			int warningIndex = -1;
			int successIndex = -1;

			for (int index = 0; index < notifications.Visible.Count; index++)
			{
				Notification notification = notifications.Visible[index];

				if (notification.Kind == NotificationKind.Warning)
				{
					warningIndex = index;
					Assert.AreEqual("Could not save progress. Try again.", notification.Message);
				}
				else if (notification.Key == "action-result")
				{
					successIndex = index;
				}
			}

			Assert.GreaterOrEqual(warningIndex, 0);
			Assert.Greater(successIndex, warningIndex);
			Assert.AreEqual(10, notifications.Visible[warningIndex].Priority);
			Assert.AreEqual(0, notifications.Visible[successIndex].Priority);
		}

		[UnityTest]
		public IEnumerator ActionFeedback_RequirementRefusalDoesNotSaveOrChangeState()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			if (!catalogProvider.IsLoaded)
			{
				Task catalogLoadTask = catalogProvider.LoadAsync();

				while (!catalogLoadTask.IsCompleted)
				{
					yield return null;
				}

				Assert.IsFalse(catalogLoadTask.IsFaulted, catalogLoadTask.Exception?.ToString());
			}

			ContentCatalog<ActionDefinition> actions = catalogProvider.Catalog.Actions;
			ActionDefinition action = actions.Get(ContentId.Create("classic.action.simple_order"));
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			NotificationCenter notifications = scope.Container.Resolve<NotificationCenter>();

			using (GameSession session = new GameSession())
			{
				GameState state = CreateProfileState(80, 0);
				session.ReplaceState(new GameSessionState(state, 17, 1));
				ActionCommandHandler handler = new ActionCommandHandler(state, actions);
				FakeSessionSavePort savePort = new FakeSessionSavePort();
				ActionCommandFeedbackService feedback = new ActionCommandFeedbackService(
					session,
					new FixedActionHandlerProvider(handler),
					new AutoSaveCommandService(savePort),
					notifications,
					localization);
				int commandHandledCount = 0;
				feedback.CommandHandled += command => commandHandledCount++;
				PerformActionCommand command = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
				Task task = feedback.ExecuteAsync(command);

				Assert.IsTrue(task.IsCompleted);
				Assert.AreEqual(1, commandHandledCount);
				Assert.AreEqual(0, savePort.SaveCalls);
				Assert.AreEqual(480, state.Clock.TotalMinutes);
				Assert.AreEqual(15000, state.Character.MoneyMinor);
				Assert.AreEqual(0, state.Character.Xp);
				Assert.AreEqual(0, session.Revision);
				Assert.AreEqual(1, notifications.Visible.Count);
				Assert.AreEqual(NotificationKind.Error, notifications.Visible[0].Kind);
				Assert.AreEqual("Unavailable: not enough energy.", notifications.Visible[0].Message);
				Assert.IsNotNull(FindShell()
					.GetComponent<UIDocument>()
					.rootVisualElement
					.Q<VisualElement>("notifications")
					.Q<VisualElement>(className: "rd-toast--error"));
			}
		}

		[UnityTest]
		public IEnumerator Profile_NeedBoundaries_DisplayZeroAndOneHundred()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;

			session.ReplaceState(new GameSessionState(CreateProfileState(0, 100), 17, 1));

			Assert.AreEqual(0f, root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).value);
			Assert.AreEqual(100f, root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).value);
			Assert.AreEqual("0/100", root.Q<Label>(ProfilePanelView.SatietyValueName).text);
			Assert.AreEqual("100/100", root.Q<Label>(ProfilePanelView.EnergyValueName).text);

			session.ReplaceState(new GameSessionState(CreateProfileState(100, 0), 17, 1));

			Assert.AreEqual(100f, root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).value);
			Assert.AreEqual(0f, root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).value);
			Assert.AreEqual("100/100", root.Q<Label>(ProfilePanelView.SatietyValueName).text);
			Assert.AreEqual("0/100", root.Q<Label>(ProfilePanelView.EnergyValueName).text);
		}

		[UnityTest]
		public IEnumerator Profile_LocaleChanges_RefreshValuesAndNeedLabels()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			session.ReplaceState(new GameSessionState(CreateProfileState(80, 85), 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;

			yield return localization.SetLocaleAsync("uk");
			yield return null;

			Assert.AreEqual("Досвід IT: 0", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual("Рейтинг ПК: 10", root.Q<Label>(ProfilePanelView.PcRatingName).text);
			Assert.IsTrue(root.Q<Label>(ProfilePanelView.MoneyName).text.StartsWith("Баланс: "));
			Assert.AreEqual("Ситість", root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).title);
			Assert.AreEqual("Енергія", root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).title);
			Assert.AreEqual("Кар'єрний статус", root.Q<Label>(ProfilePanelView.CareerSectionHeadingName).text);
			Assert.AreEqual("Гроші", root.Q<Label>(ProfilePanelView.MoneySectionHeadingName).text);
			Assert.AreEqual("Потреби", root.Q<Label>(ProfilePanelView.NeedsSectionHeadingName).text);
			Assert.AreEqual("Час: день 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;

			Assert.AreEqual("Опыт IT: 0", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual("Рейтинг ПК: 10", root.Q<Label>(ProfilePanelView.PcRatingName).text);
			Assert.IsTrue(root.Q<Label>(ProfilePanelView.MoneyName).text.StartsWith("Баланс: "));
			Assert.AreEqual("Сытость", root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).title);
			Assert.AreEqual("Энергия", root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).title);
			Assert.AreEqual("Карьерный статус", root.Q<Label>(ProfilePanelView.CareerSectionHeadingName).text);
			Assert.AreEqual("Деньги", root.Q<Label>(ProfilePanelView.MoneySectionHeadingName).text);
			Assert.AreEqual("Потребности", root.Q<Label>(ProfilePanelView.NeedsSectionHeadingName).text);
			Assert.AreEqual("Время: день 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);
		}

		[UnityTest]
		public IEnumerator SessionShell_WidthChanges_PreservesActiveTabAndSelectsNavigationLayout()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			VisualElement documentRoot = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement layoutRoot = documentRoot.Q<VisualElement>(className: "shell-root");
			VisualElement body = documentRoot.Q<VisualElement>(className: "shell-body");
			VisualElement navigation = documentRoot.Q<VisualElement>(className: "shell-navigation");
			VisualElement pages = documentRoot.Q<VisualElement>(className: "shell-pages");
			VisualElement careerPage = documentRoot.Q<VisualElement>(SessionShellView.TabPagePrefix + "career");
			Button careerTab = documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + "career");
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			Task catalogLoad = catalogProvider.LoadAsync();
			yield return new WaitUntil(() => catalogLoad.IsCompleted);
			Assert.IsTrue(catalogProvider.IsLoaded, "The context panel requires a loaded catalog");

			GameState gameState = CreateProfileState(80, 85, 12345L);
			session.ReplaceState(new GameSessionState(gameState, 17, 1));
			shell.View.RefreshProjection();
			Guid startingSessionId = session.SessionId;
			long startingMinute = gameState.Clock.TotalMinutes;
			long startingMoney = gameState.Character.MoneyMinor;
			ScrollView careerScroll = documentRoot.Q<ScrollView>("shell-career-scroll");
			layoutRoot.style.flexShrink = 0f;
			object retainedPageState = new object();
			careerPage.userData = retainedPageState;
			Submit(careerTab);
			yield return null;
			yield return null;
			yield return null;

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			VisualElement longContent = new VisualElement();
			longContent.style.height = 2400f;
			longContent.style.flexShrink = 0f;
			careerScroll.Add(longContent);
			yield return null;
			yield return null;

			Assert.Greater(careerScroll.verticalScroller.highValue, 180f);
			careerScroll.scrollOffset = new Vector2(0f, 180f);
			yield return null;
			float retainedScrollOffset = careerScroll.scrollOffset.y;
			Assert.AreEqual(180f, retainedScrollOffset, 1f);

			yield return SetLayoutWidth(layoutRoot, 719f);

			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--compact"));
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.Less(layoutRoot.hierarchy.IndexOf(documentRoot.Q<VisualElement>(className: "shell-header")), layoutRoot.hierarchy.IndexOf(navigation));
			Assert.Less(layoutRoot.hierarchy.IndexOf(body), layoutRoot.hierarchy.IndexOf(navigation));
			Assert.AreEqual(FlexDirection.Row, navigation.resolvedStyle.flexDirection);
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);

			yield return SetLayoutWidth(layoutRoot, 720f);

			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--medium"));
			Assert.IsTrue(navigation.ClassListContains("shell-navigation--medium"));
			Assert.AreSame(body, navigation.parent);
			Assert.Less(body.hierarchy.IndexOf(navigation), body.hierarchy.IndexOf(pages));
			Assert.AreEqual(FlexDirection.Row, body.resolvedStyle.flexDirection);
			Assert.AreEqual(FlexDirection.Column, navigation.resolvedStyle.flexDirection);
			Assert.AreEqual(80f, navigation.resolvedStyle.width, 1f);
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);

			yield return SetLayoutWidth(layoutRoot, 1099f);
			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--medium"));
			Assert.AreEqual(1099f, layoutRoot.resolvedStyle.width, 1f);
			Assert.AreEqual(FlexDirection.Column, navigation.resolvedStyle.flexDirection);
			Assert.AreEqual(80f, navigation.resolvedStyle.width, 1f);
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);

			yield return SetLayoutWidth(layoutRoot, 1100f);
			Assert.AreEqual(1100f, layoutRoot.resolvedStyle.width, 1f);
			bool wideAtBoundary = layoutRoot.resolvedStyle.width >= 1100f;
			Assert.AreEqual(wideAtBoundary, layoutRoot.ClassListContains("shell-root--wide"));
			Assert.AreEqual(!wideAtBoundary, layoutRoot.ClassListContains("shell-root--medium"));
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);

			yield return SetLayoutWidth(layoutRoot, 1101f);

			Assert.GreaterOrEqual(layoutRoot.resolvedStyle.width, 1100f);
			Assert.IsFalse(layoutRoot.ClassListContains("shell-root--medium"));
			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--wide"));
			Assert.IsTrue(navigation.ClassListContains("shell-navigation--wide"));
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.AreEqual(FlexDirection.Row, navigation.resolvedStyle.flexDirection);
			Assert.AreEqual(layoutRoot.resolvedStyle.width, navigation.resolvedStyle.width, 1f);
			VisualElement header = documentRoot.Q<VisualElement>(className: "shell-header");
			Assert.IsNull(documentRoot.Q("shell-context"));
			Assert.AreSame(header, documentRoot.Q(ProfilePanelView.NeedsSectionName).parent);
			Assert.AreEqual(DisplayStyle.Flex, documentRoot.Q(SessionShellView.RankSummaryName).resolvedStyle.display);
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);

			yield return SetLayoutWidth(layoutRoot, 390f);

			Assert.AreEqual(DisplayStyle.None, documentRoot.Q(SessionShellView.RankSummaryName).resolvedStyle.display);
			Assert.IsNotNull(documentRoot.Q("profile-panel").Q(ProfilePanelView.NeedsSectionName));
			Assert.IsNotNull(documentRoot.Q("profile-panel").Q<Button>(ProfilePanelView.QuickWorkButtonName));
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.Less(layoutRoot.hierarchy.IndexOf(body), layoutRoot.hierarchy.IndexOf(navigation));
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreSame(scope, Object.FindObjectsByType<SessionLifetimeScope>()[0]);
			Assert.AreSame(session, scope.Container.Resolve<GameSession>());
			Assert.AreSame(gameState, session.State);
			Assert.AreEqual(startingSessionId, session.SessionId);
			Assert.AreEqual(startingMinute, session.State.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, session.State.Character.MoneyMinor);
		}

		[UnityTest]
		public IEnumerator SessionShell_MobileViewport_KeepsChromeVisibleDuringPageScroll()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			VisualElement documentRoot = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement layoutRoot = documentRoot.Q<VisualElement>(className: "shell-root");
			VisualElement header = documentRoot.Q<VisualElement>(className: "shell-header");
			VisualElement navigation = documentRoot.Q<VisualElement>(className: "shell-navigation");
			VisualElement body = documentRoot.Q<VisualElement>(className: "shell-body");
			ScrollView careerScroll = documentRoot.Q<ScrollView>("shell-career-scroll");
			string[] tabIds = { "profile", "finance", "pc", "software", "career", "life" };
			layoutRoot.style.flexGrow = 0f;
			layoutRoot.style.width = 390f;
			layoutRoot.style.flexShrink = 0f;
			layoutRoot.style.height = 844f;

			yield return null;
			yield return null;

			Assert.AreEqual(390f, layoutRoot.resolvedStyle.width, 1f);
			Assert.AreEqual(844f, layoutRoot.resolvedStyle.height, 1f);
			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--compact"));
			Assert.AreEqual(6, shell.View.TabCount);
			Assert.AreSame(layoutRoot, header.parent);
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.LessOrEqual(header.worldBound.yMax, body.worldBound.yMin + 1f);
			Assert.LessOrEqual(body.worldBound.yMax, navigation.worldBound.yMin + 1f);

			for (int index = 0; index < tabIds.Length; index++)
			{
				Button tab = documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + tabIds[index]);

				Assert.IsNotNull(tab);
				Assert.AreSame(navigation, tab.parent);
				Assert.GreaterOrEqual(
					tab.worldBound.width,
					48f,
					$"Tab {tab.name} is {tab.worldBound.width} wide with flex grow {tab.resolvedStyle.flexGrow}; navigation is {navigation.worldBound.width} wide and {navigation.resolvedStyle.flexDirection}, shell is {layoutRoot.worldBound.width} wide");
				Assert.GreaterOrEqual(tab.worldBound.xMin, navigation.worldBound.xMin - 1f);
				Assert.LessOrEqual(tab.worldBound.xMax, navigation.worldBound.xMax + 1f);
			}

			Submit(documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;

			VisualElement longContent = new VisualElement();
			longContent.style.height = 1200f;
			longContent.style.flexShrink = 0f;
			careerScroll.Add(longContent);
			yield return null;
			yield return null;

			Assert.Greater(careerScroll.verticalScroller.highValue, 0f);
			Rect headerBounds = header.worldBound;
			Rect navigationBounds = navigation.worldBound;
			careerScroll.scrollOffset = new Vector2(0f, careerScroll.verticalScroller.highValue);
			yield return null;
			yield return null;

			Assert.Greater(careerScroll.scrollOffset.y, 0f);
			Assert.AreEqual(headerBounds.y, header.worldBound.y, 1f);
			Assert.AreEqual(navigationBounds.y, navigation.worldBound.y, 1f);
			Assert.AreEqual(6, shell.View.TabCount);

			yield return SetLayoutWidth(layoutRoot, 320f);

			Assert.AreEqual(320f, layoutRoot.resolvedStyle.width, 1f);
			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--compact"));

			for (int index = 0; index < tabIds.Length; index++)
			{
				Button tab = documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + tabIds[index]);

				Assert.GreaterOrEqual(
					tab.worldBound.width,
					48f,
					$"Tab {tab.name} is {tab.worldBound.width} wide at a 320-unit viewport");
				Assert.GreaterOrEqual(tab.worldBound.xMin, navigation.worldBound.xMin - 1f);
				Assert.LessOrEqual(tab.worldBound.xMax, navigation.worldBound.xMax + 1f);
			}
		}

		[UnityTest]
		public IEnumerator SessionShell_AfterFiftyTabTransitions_ReusesBoundViewAndPages()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionShellView view = shell.View;
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement profilePage = root.Q<VisualElement>(SessionShellView.TabPagePrefix + "profile");
			VisualElement financePage = root.Q<VisualElement>(SessionShellView.TabPagePrefix + "finance");
			Button profileTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "profile");
			Button financeTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "finance");

			for (int transition = 0; transition < 50; transition++)
			{
				Button target = transition % 2 == 0 ? financeTab : profileTab;
				Submit(target);
				yield return null;
				yield return null;
			}

			Assert.AreSame(view, shell.View);
			Assert.AreEqual("classic.profile", view.CurrentTabId);
			Assert.AreSame(profilePage, root.Q<VisualElement>(SessionShellView.TabPagePrefix + "profile"));
			Assert.AreSame(financePage, root.Q<VisualElement>(SessionShellView.TabPagePrefix + "finance"));
		}

		[UnityTest]
		public IEnumerator FinanceTab_DisplaysJournalNewestFirstAndLocalizesTransactions()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting the financial journal");
			GameSession session = scope.Container.Resolve<GameSession>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			GameState state = CreateProfileState(80, 85);
			state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				"bank.interest.1",
				FinancialTransactionType.Interest,
				"finance.journal.source.interest",
				480,
				100,
				0,
				100));
			state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				"bank.interest.2",
				FinancialTransactionType.Interest,
				"finance.journal.source.interest",
				540,
				200,
				0,
				200));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			VisualElement entries = root.Q<VisualElement>(FinancialJournalPanelView.EntriesName);
			Assert.AreEqual("classic.finance", shell.View.CurrentTabId);
			Assert.AreEqual(2, entries.childCount);
			Assert.AreEqual("financial-journal-entry-bank.interest.2", entries[0].name);
			string englishEntry = entries[0].Q<Label>().text;
			StringAssert.Contains("Interest", englishEntry);
			StringAssert.Contains("Monthly interest", englishEntry);
			StringAssert.Contains("$2.00", englishEntry);
			StringAssert.Contains("+$2.00", englishEntry);
			StringAssert.Contains("Day 1", englishEntry);

			yield return localization.SetLocaleAsync("uk");
			yield return null;

			string ukrainianEntry = entries[0].Q<Label>().text;
			StringAssert.Contains("Відсотки", ukrainianEntry);
			StringAssert.Contains("Місячні відсотки", ukrainianEntry);
		}

		[UnityTest]
		public IEnumerator FinanceTab_DisplaysBankSummaryAndRefreshesInterestAfterWithdrawal()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting the bank summary");
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, 40000000);
			Assert.IsTrue(state.Bank.TryDeposit(Money.FromCents(30000000)));
			state.Bank.BeginMonth();
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			Label interestRule = root.Q<Label>("bank-summary-interest-rule");
			Label wallet = root.Q<Label>(BankSummaryPanelView.WalletValueName);
			Label deposit = root.Q<Label>(BankSummaryPanelView.DepositValueName);
			Label minimum = root.Q<Label>(BankSummaryPanelView.MinimumValueName);
			Label forecast = root.Q<Label>(BankSummaryPanelView.InterestForecastValueName);
			Label nextInterest = root.Q<Label>(BankSummaryPanelView.NextInterestValueName);
			Assert.IsNotNull(interestRule);
			Assert.IsNotNull(wallet);
			Assert.IsNotNull(deposit);
			Assert.IsNotNull(minimum);
			Assert.IsNotNull(forecast);
			Assert.IsNotNull(nextInterest);
			StringAssert.Contains("Monthly interest", interestRule.text);
			StringAssert.Contains("$1000.00", interestRule.text);
			StringAssert.Contains("$100,000.00", wallet.text);
			StringAssert.Contains("$300,000.00", deposit.text);
			StringAssert.Contains("$300,000.00", minimum.text);
			StringAssert.Contains("$1,000.00", forecast.text);
			StringAssert.Contains("Month 2", nextInterest.text);
			StringAssert.Contains("Day 1", nextInterest.text);
			StringAssert.Contains("00:00", nextInterest.text);

			Assert.IsTrue(state.Bank.TryWithdraw(Money.FromCents(29000000)));
			session.ReplaceState(new GameSessionState(state, 17, 2));
			shell.View.RefreshProjection();
			yield return null;

			StringAssert.Contains("$390,000.00", wallet.text);
			StringAssert.Contains("$10,000.00", deposit.text);
			StringAssert.Contains("$10,000.00", minimum.text);
			StringAssert.Contains("$50.00", forecast.text);

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			StringAssert.Contains("Гаманець", wallet.text);
			StringAssert.Contains("Депозит", deposit.text);
			StringAssert.Contains("Мінімум", minimum.text);
			StringAssert.Contains("Прогноз", forecast.text);
			StringAssert.Contains("Наступна виплата", nextInterest.text);
			StringAssert.Contains("Щомісячні відсотки", interestRule.text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			StringAssert.Contains("Кошелёк", wallet.text);
			StringAssert.Contains("Депозит", deposit.text);
			StringAssert.Contains("Минимум", minimum.text);
			StringAssert.Contains("Прогноз", forecast.text);
			StringAssert.Contains("Следующая выплата", nextInterest.text);
			StringAssert.Contains("Ежемесячный процент", interestRule.text);
		}

		[UnityTest]
		public IEnumerator FinanceConfirmation_IsModalCancelableAndRestoresFocusWithoutStateChange()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting business options");
			BusinessDefinition business = catalogProvider.Catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, business.SetupCostMinor);
			state.Career.Restore(new CareerProgressionSnapshot(business.RequiredRankId, new ContentId[0], 0));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			Button actionButton = root.Q<Button>(BusinessPanelView.ActionButtonName(business.Id));
			Button backgroundButton = root.Q<Button>(SessionShellView.TabButtonPrefix + "profile");
			long startingMinute = state.Clock.TotalMinutes;
			long startingMoney = state.Character.MoneyMinor;
			actionButton.Focus();
			Assert.AreSame(actionButton, root.focusController.focusedElement);
			Submit(actionButton);
			yield return null;

			VisualElement dialog = root.Q<VisualElement>(BusinessPanelView.ConfirmationRootName);
			Button confirmButton = root.Q<Button>(BusinessPanelView.ConfirmButtonName);
			Button cancelButton = root.Q<Button>(BusinessPanelView.CancelButtonName);
			Assert.AreEqual(DisplayStyle.Flex, dialog.resolvedStyle.display);
			Assert.AreSame(root.Q<VisualElement>(className: "shell-root"), dialog.parent);
			Assert.AreSame(cancelButton, root.focusController.focusedElement);
			Assert.IsTrue(dialog.worldBound.Contains(backgroundButton.worldBound.center));
			Assert.AreEqual(PickingMode.Position, dialog.pickingMode);
			VisualElement pickedBackgroundTarget = root.panel.Pick(backgroundButton.worldBound.center);
			Assert.IsTrue(dialog == pickedBackgroundTarget || dialog.Contains(pickedBackgroundTarget));

			PressKey(dialog, '\0', KeyCode.Tab);
			Assert.AreSame(confirmButton, root.focusController.focusedElement);
			PressKey(dialog, '\0', KeyCode.Tab);
			Assert.AreSame(cancelButton, root.focusController.focusedElement);
			PressNavigationCancel(dialog);

			Assert.AreEqual(DisplayStyle.None, dialog.resolvedStyle.display);
			Assert.AreEqual("classic.finance", shell.View.CurrentTabId);
			Assert.AreSame(actionButton, root.focusController.focusedElement);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.IsFalse(state.Businesses.Owns(business.Id));
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[UnityTest]
		public IEnumerator FinanceConfirmation_PropertyPurchaseCancelAndConfirmIsOneShot()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting property options");
			HousingDefinition housing = catalogProvider.Catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			long startingMoney = checked(housing.PurchaseMinor + 100000L);
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, startingMoney);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			Button purchaseButton = root.Q<Button>(PropertyPanelView.HousingActionName(housing.Id));
			purchaseButton.Focus();
			Assert.IsTrue(purchaseButton.enabledInHierarchy);
			long startingMinute = state.Clock.TotalMinutes;
			long startingJournalCount = state.FinancialJournal.Capture().Entries.Count;
			Submit(purchaseButton);

			VisualElement dialog = root.Q<VisualElement>(PropertyPanelView.ConfirmationRootName);
			Button confirmButton = root.Q<Button>(PropertyPanelView.ConfirmButtonName);
			Assert.AreEqual(DisplayStyle.Flex, dialog.resolvedStyle.display);
			Assert.AreEqual("Cancel", root.Q<Button>(PropertyPanelView.CancelButtonName).text);
			PressKey(dialog, '\0', KeyCode.Escape);

			Assert.AreEqual(DisplayStyle.None, dialog.resolvedStyle.display);
			Assert.AreSame(purchaseButton, root.focusController.focusedElement);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.IsFalse(state.Housing.Owns(housing.Id));
			Assert.AreEqual(startingJournalCount, state.FinancialJournal.Capture().Entries.Count);

			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("uk");
			yield return null;
			purchaseButton = root.Q<Button>(PropertyPanelView.HousingActionName(housing.Id));
			purchaseButton.Focus();
			Submit(purchaseButton);
			Assert.AreEqual("Підтвердження дії", dialog.Q<Label>("property-confirmation-title").text);
			Assert.AreEqual("Підтвердити", confirmButton.text);
			Assert.AreEqual("Скасувати", root.Q<Button>(PropertyPanelView.CancelButtonName).text);
			PressNavigationCancel(dialog);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			purchaseButton = root.Q<Button>(PropertyPanelView.HousingActionName(housing.Id));
			purchaseButton.Focus();
			Submit(purchaseButton);
			Assert.AreEqual("Подтверждение действия", dialog.Q<Label>("property-confirmation-title").text);
			Assert.AreEqual("Подтвердить", confirmButton.text);
			Assert.AreEqual("Отмена", root.Q<Button>(PropertyPanelView.CancelButtonName).text);
			Submit(confirmButton);
			Submit(confirmButton);

			for (int attempt = 0; attempt < 120 && !state.Housing.Owns(housing.Id); attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(state.Housing.Owns(housing.Id));
			Assert.AreEqual(startingMoney - housing.PurchaseMinor, state.Character.MoneyMinor);
			Assert.AreEqual(startingJournalCount + 1, state.FinancialJournal.Capture().Entries.Count);
		}

		[UnityTest]
		public IEnumerator FinanceTab_BusinessForecastUsesMaintenanceAndPaysOnlyThroughCommands()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting business options");
			ClassicCatalog catalog = catalogProvider.Catalog;
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, business.SetupCostMinor);
			state.Career.Restore(new CareerProgressionSnapshot(business.RequiredRankId, new ContentId[0], 0));
			long startingMoney = state.Character.MoneyMinor;
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			VisualElement panel = root.Q<VisualElement>(BusinessPanelView.RootName);
			Assert.IsNotNull(panel);
			Assert.AreEqual(0, panel.Q<VisualElement>(BusinessPanelView.OwnedListName).childCount);
			Assert.AreEqual(9, panel.Q<VisualElement>(BusinessPanelView.AvailableListName).childCount);
			StringAssert.Contains("no offline payout", panel.Q<Label>(BusinessPanelView.ActiveTimeNoteName).text);
			StringAssert.Contains("$0.00", panel.Q<Label>(BusinessPanelView.SummaryName).text);
			StringAssert.Contains("$1,000.00", panel.Q<Label>(BusinessPanelView.PriceName(business.Id)).text);
			StringAssert.Contains("$80.00", panel.Q<Label>(BusinessPanelView.GrossName(business.Id)).text);
			StringAssert.Contains("$30.00", panel.Q<Label>(BusinessPanelView.UpkeepName(business.Id)).text);
			StringAssert.Contains("$50.00", panel.Q<Label>(BusinessPanelView.NetName(business.Id)).text);
			StringAssert.Contains("20 active game months", panel.Q<Label>(BusinessPanelView.PaybackName(business.Id)).text);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);

			Submit(panel.Q<Button>(BusinessPanelView.ActionButtonName(business.Id)));
			Assert.AreEqual(DisplayStyle.Flex, root.Q<VisualElement>(BusinessPanelView.ConfirmationRootName).style.display.value);
			Submit(root.Q<Button>(BusinessPanelView.CancelButtonName));
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.IsFalse(state.Businesses.Owns(business.Id));

			Submit(panel.Q<Button>(BusinessPanelView.ActionButtonName(business.Id)));
			Button confirmBusinessPurchase = root.Q<Button>(BusinessPanelView.ConfirmButtonName);
			Submit(confirmBusinessPurchase);
			Submit(confirmBusinessPurchase);

			for (int attempt = 0; attempt < 120 && !state.Businesses.Owns(business.Id); attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(state.Businesses.Owns(business.Id));
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(1, panel.Q<VisualElement>(BusinessPanelView.OwnedListName).childCount);
			Assert.AreEqual(8, panel.Q<VisualElement>(BusinessPanelView.AvailableListName).childCount);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
			Assert.AreEqual(FinancialTransactionType.Expense, state.FinancialJournal.Capture().Entries[0].Type);
			StringAssert.Contains("$50.00", panel.Q<Label>(BusinessPanelView.NetName(business.Id)).text);

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			StringAssert.Contains("у закритій грі виплат немає", panel.Q<Label>(BusinessPanelView.ActiveTimeNoteName).text);
			yield return localization.SetLocaleAsync("ru");
			yield return null;
			StringAssert.Contains("в закрытой игре выплат нет", panel.Q<Label>(BusinessPanelView.ActiveTimeNoteName).text);
		}

		[UnityTest]
		public IEnumerator FinanceTab_PropertyTradesRefreshForecastAndActiveEffects()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting property options");
			ClassicCatalog catalog = catalogProvider.Catalog;
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, 10000000);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			VisualElement propertyPanel = root.Q<VisualElement>(PropertyPanelView.RootName);
			Assert.IsNotNull(propertyPanel);
			Assert.AreEqual(10, propertyPanel.Q<VisualElement>(PropertyPanelView.HousingListName).childCount);
			Assert.AreEqual(10, propertyPanel.Q<VisualElement>(PropertyPanelView.TransportListName).childCount);
			Label monthlyExpenses = propertyPanel.Q<Label>(PropertyPanelView.CurrentMonthlyExpensesName);
			StringAssert.Contains("$0.00", monthlyExpenses.text);

			int initialRestDuration = GetActionDuration(state, catalog, "classic.rest.2");
			ContentId rentalId = ContentId.Create("classic.housing.02");
			Submit(propertyPanel.Q<Button>(PropertyPanelView.HousingActionName(rentalId)));

			for (int attempt = 0; attempt < 120 && state.Housing.ActiveHousingId != rentalId; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(rentalId, state.Housing.ActiveHousingId);
			StringAssert.Contains("$100.00", monthlyExpenses.text);
			StringAssert.Contains("4% → 4%", propertyPanel.Q<Label>(PropertyPanelView.HousingEffectName(rentalId)).text);
			StringAssert.Contains("4% → 2%", propertyPanel.Q<Label>(PropertyPanelView.HousingEffectName(ContentId.Create(HousingSnapshot.BasicHousingIdValue))).text);
			int rentalRestDuration = GetActionDuration(state, catalog, "classic.rest.2");
			Assert.Less(rentalRestDuration, initialRestDuration);

			int initialGigDuration = GetGigDuration(state, catalog, "classic.gig.02");
			ContentId transportId = ContentId.Create("classic.transport.01");
			Button transportActionButton = propertyPanel.Q<Button>(PropertyPanelView.TransportActionName(transportId));

			for (int attempt = 0; attempt < 120 && !transportActionButton.enabledInHierarchy; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(transportActionButton.enabledInHierarchy, "The transport purchase should be enabled after moving into rental housing");
			Submit(transportActionButton);
			Assert.AreEqual(DisplayStyle.Flex, root.Q<VisualElement>(PropertyPanelView.ConfirmationRootName).style.display.value);
			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);
			Submit(root.Q<Button>(PropertyPanelView.CancelButtonName));
			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);
			Submit(propertyPanel.Q<Button>(PropertyPanelView.TransportActionName(transportId)));
			Button confirmPropertyTrade = root.Q<Button>(PropertyPanelView.ConfirmButtonName);
			Submit(confirmPropertyTrade);
			Submit(confirmPropertyTrade);

			for (int attempt = 0; attempt < 120 && !state.Transport.ActiveTransportId.HasValue; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(transportId, state.Transport.ActiveTransportId.Value);
			StringAssert.Contains("$100.80", monthlyExpenses.text);
			StringAssert.Contains("4% → 4%", propertyPanel.Q<Label>(PropertyPanelView.TransportEffectName(transportId)).text);
			StringAssert.Contains("4% → 8%", propertyPanel.Q<Label>(PropertyPanelView.TransportEffectName(ContentId.Create("classic.transport.02"))).text);
			Assert.Less(GetGigDuration(state, catalog, "classic.gig.02"), initialGigDuration);

			ContentId purchasedHousingId = ContentId.Create("classic.housing.06");
			long walletBeforeCancelledPurchase = state.Character.Wallet.Balance.Cents;
			Button purchaseHousingButton = propertyPanel.Q<Button>(PropertyPanelView.HousingActionName(purchasedHousingId));

			for (int attempt = 0; attempt < 120 && !purchaseHousingButton.enabledInHierarchy; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(purchaseHousingButton.enabledInHierarchy);
			Submit(purchaseHousingButton);
			Assert.AreEqual(DisplayStyle.Flex, root.Q<VisualElement>(PropertyPanelView.ConfirmationRootName).style.display.value);
			Submit(root.Q<Button>(PropertyPanelView.CancelButtonName));
			Assert.IsFalse(state.Housing.Owns(purchasedHousingId));
			Assert.AreEqual(walletBeforeCancelledPurchase, state.Character.Wallet.Balance.Cents);

			Submit(purchaseHousingButton);
			Submit(root.Q<Button>(PropertyPanelView.ConfirmButtonName));

			for (int attempt = 0; attempt < 120 && state.Housing.ActiveHousingId != purchasedHousingId; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(purchasedHousingId, state.Housing.ActiveHousingId);
			Assert.IsTrue(state.Housing.Owns(purchasedHousingId));
			StringAssert.Contains("$175.80", monthlyExpenses.text);
			StringAssert.Contains("12% → 2%", propertyPanel.Q<Label>(PropertyPanelView.HousingEffectName(ContentId.Create(HousingSnapshot.BasicHousingIdValue))).text);
			Assert.Less(GetActionDuration(state, catalog, "classic.rest.2"), rentalRestDuration);

			Button sellHousingButton = propertyPanel.Q<Button>(PropertyPanelView.HousingSellName(purchasedHousingId));

			for (int attempt = 0; attempt < 120 && !sellHousingButton.enabledInHierarchy; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(sellHousingButton.enabledInHierarchy);
			Submit(sellHousingButton);
			Submit(root.Q<Button>(PropertyPanelView.ConfirmButtonName));

			for (int attempt = 0; attempt < 120 && state.Housing.Owns(purchasedHousingId); attempt++)
			{
				yield return null;
			}

			Assert.IsFalse(state.Housing.Owns(purchasedHousingId));
			StringAssert.Contains("$0.80", monthlyExpenses.text);

			Button sellTransportButton = propertyPanel.Q<Button>(PropertyPanelView.TransportSellName(transportId));

			for (int attempt = 0; attempt < 120 && !sellTransportButton.enabledInHierarchy; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(sellTransportButton.enabledInHierarchy);
			Submit(sellTransportButton);
			Submit(root.Q<Button>(PropertyPanelView.ConfirmButtonName));

			for (int attempt = 0; attempt < 120 && state.Transport.ActiveTransportId.HasValue; attempt++)
			{
				yield return null;
			}

			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);
			StringAssert.Contains("$0.00", monthlyExpenses.text);
			Assert.AreEqual(initialGigDuration, GetGigDuration(state, catalog, "classic.gig.02"));

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			Assert.AreEqual("Майно і транспорт", propertyPanel.Q<Label>(PropertyPanelView.TitleName).text);
			StringAssert.Contains("Прогноз щомісячних витрат", monthlyExpenses.text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			Assert.AreEqual("Имущество и транспорт", propertyPanel.Q<Label>(PropertyPanelView.TitleName).text);
			StringAssert.Contains("Прогноз ежемесячных расходов", monthlyExpenses.text);
		}

		[UnityTest]
		public IEnumerator SessionShellView_WhenTabButtonIsMissing_RefusesConstruction()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			root.Q<Button>(SessionShellView.TabButtonPrefix + "finance").RemoveFromHierarchy();

			Assert.Throws<System.InvalidOperationException>(() => new SessionShellView(
				root,
				scope.Container.Resolve<ILocalizationService>(),
				scope.Container.Resolve<IScreenNavigatorFactory>(),
				scope.Container.Resolve<GameSessionProjectionQueryService>()));
		}
	}
}