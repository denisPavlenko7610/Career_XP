using System.Collections;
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
		public IEnumerator PcTab_ActiveSession_ShowsLocalizedPurchaseForecast()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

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

			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("uk");
			yield return null;
			StringAssert.StartsWith("Чиста вартість:", root.Q<Label>(itemName + "-net").text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			StringAssert.StartsWith("Чистая стоимость:", root.Q<Label>(itemName + "-net").text);
		}

		[UnityTest]
		public IEnumerator SoftwareTab_PurchaseRefreshesLicenseAndLinkedOrders()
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
			Assert.AreEqual("Locked", linkedOrder.text);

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

			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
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
		public IEnumerator CareerTab_ShowsRankPromotionAndFiltersOrdersFromProfile()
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
			session.ReplaceState(new GameSessionState(state, 17, 1));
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
			Assert.AreEqual(5, root.Q<VisualElement>(CareerWorkPanelView.NextRequirementsName).childCount);

			VisualElement gigs = root.Q<VisualElement>(CareerWorkPanelView.GigListName);
			Assert.AreEqual(21, gigs.childCount);
			Assert.AreEqual("Required software: Code editor", root.Q<Label>(CareerWorkPanelView.GigCardPrefix + "classic.gig.07-software").text);

			Button filter = root.Q<Button>(CareerWorkPanelView.FilterName);
			Submit(filter);
			yield return null;

			Assert.AreEqual(3, gigs.childCount);
			Assert.IsNotNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.01"));
			Assert.IsNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.04"));
			Assert.AreEqual("Show all orders", filter.text);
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
				feedback.CommandHandled += () => commandHandledCount++;
				PerformActionCommand firstCommand = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
				Task firstTask = feedback.ExecuteAsync(firstCommand);

				Assert.IsFalse(firstTask.IsCompleted);
				Assert.AreEqual(1, commandHandledCount);
				Assert.AreEqual(1, savePort.SaveCalls);
				Assert.AreEqual(16200, state.Character.MoneyMinor);
				Assert.AreEqual(10, state.Character.Xp);
				Assert.AreEqual(1, session.Revision);

				PerformActionCommand secondCommand = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
				Task secondTask = feedback.ExecuteAsync(secondCommand);

				Assert.IsFalse(secondTask.IsCompleted);
				Assert.AreEqual(2, commandHandledCount);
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
				feedback.CommandHandled += () => commandHandledCount++;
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
			layoutRoot.style.flexShrink = 0f;
			object retainedPageState = new object();
			careerPage.userData = retainedPageState;
			Submit(careerTab);
			yield return null;
			yield return null;
			yield return null;

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);

			yield return SetLayoutWidth(layoutRoot, 719f);

			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--compact"));
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.Less(layoutRoot.hierarchy.IndexOf(documentRoot.Q<VisualElement>(className: "shell-header")), layoutRoot.hierarchy.IndexOf(navigation));
			Assert.Less(layoutRoot.hierarchy.IndexOf(navigation), layoutRoot.hierarchy.IndexOf(body));
			Assert.AreEqual(FlexDirection.Row, navigation.resolvedStyle.flexDirection);
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);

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

			yield return SetLayoutWidth(layoutRoot, 1099f);
			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--medium"));
			Assert.AreEqual(1099f, layoutRoot.resolvedStyle.width, 1f);
			Assert.AreEqual(FlexDirection.Column, navigation.resolvedStyle.flexDirection);
			Assert.AreEqual(80f, navigation.resolvedStyle.width, 1f);

			yield return SetLayoutWidth(layoutRoot, 1101f);

			Assert.GreaterOrEqual(layoutRoot.resolvedStyle.width, 1100f);
			Assert.IsFalse(layoutRoot.ClassListContains("shell-root--medium"));
			Assert.IsTrue(layoutRoot.ClassListContains("shell-root--wide"));
			Assert.IsTrue(navigation.ClassListContains("shell-navigation--wide"));
			Assert.AreEqual(224f, navigation.resolvedStyle.width, 1f);
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);

			yield return SetLayoutWidth(layoutRoot, 390f);

			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.Less(layoutRoot.hierarchy.IndexOf(navigation), layoutRoot.hierarchy.IndexOf(body));
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);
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