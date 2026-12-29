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
using static CareerXP.Tests.SessionShellTestSupport;

namespace CareerXP.Tests
{
	public sealed class SessionShellShopTabsSceneTests
	{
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
			Assert.AreEqual(localization.Get("world.item.preset_1_1970.name"), root.Q<Label>(firstPreset + "-name").text);
			Assert.AreEqual("Tier 1; full build price: $0; target rating: 10", root.Q<Label>(firstPreset + "-details").text);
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
			Assert.AreEqual("Trade-in: $0", root.Q<Label>(itemName + "-refund").text);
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
		public IEnumerator PcTab_EquipmentPurchase_CancelDoesNotChangeStateAndConfirmIsOneShot()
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
			PcEquipmentDefinition candidate = GetEquipmentItem(catalog, PcEquipmentSlot.Cpu, 3);
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(candidate.PriceMinor, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 2));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "pc"));
			yield return null;
			yield return null;

			Button purchase = root.Q<Button>(PcEquipmentPanelView.PurchaseButtonPrefix + candidate.Id.Value);
			VisualElement dialog = root.Q<VisualElement>(PcEquipmentPanelView.ConfirmationRootName);
			Button confirm = root.Q<Button>(PcEquipmentPanelView.ConfirmButtonName);
			Button cancel = root.Q<Button>(PcEquipmentPanelView.CancelButtonName);
			long startingMoney = state.Character.MoneyMinor;
			long startingCommands = state.Log.TotalRecorded;
			int startingOwnedItems = state.Equipment.OwnedItemCount;
			int startingRating = state.Equipment.Rating;
			purchase.Focus();
			Assert.IsTrue(purchase.enabledSelf, "The exact equipment price must be affordable");
			Submit(purchase);

			Assert.AreEqual(DisplayStyle.Flex, dialog.resolvedStyle.display);
			Assert.AreSame(cancel, root.focusController.focusedElement);
			Assert.AreEqual(
				localization.Get(
					"pc.equipment.confirm.purchase",
					localization.Get("world.item.cpu_3_1970.name"),
					"$200",
					"$25",
					"$175",
					"25",
					"31"),
				root.Q<Label>(PcEquipmentPanelView.ConfirmationMessageName).text);
			Submit(cancel);

			Assert.AreEqual(DisplayStyle.None, dialog.resolvedStyle.display);
			Assert.AreSame(purchase, root.focusController.focusedElement);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(startingOwnedItems, state.Equipment.OwnedItemCount);
			Assert.AreEqual(startingRating, state.Equipment.Rating);
			Assert.AreEqual(startingCommands, state.Log.TotalRecorded);

			Submit(purchase);
			Submit(confirm);
			Submit(confirm);

			for (int attempt = 0; attempt < 120 && state.Character.MoneyMinor == startingMoney; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(2500, state.Character.MoneyMinor);
			Assert.AreEqual(startingOwnedItems, state.Equipment.OwnedItemCount);
			Assert.AreEqual(31, state.Equipment.Rating);
			Assert.AreEqual(startingCommands + 1, state.Log.TotalRecorded);
			Assert.IsTrue(state.Equipment.TryGetEquippedItem(PcEquipmentSlot.Cpu, out ContentId equippedCpuId));
			Assert.AreEqual(candidate.Id, equippedCpuId);
		}

		[UnityTest]
		public IEnumerator PcTab_EquipmentPurchase_OneCentShortIsRejectedBeforeConfirmation()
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
			PcEquipmentDefinition candidate = GetEquipmentItem(catalog, PcEquipmentSlot.Cpu, 3);
			long startingMoney = candidate.PriceMinor - 1;
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = GameState.StartNew(
				new StartingConfig(startingMoney, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 2));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "pc"));
			yield return null;
			yield return null;

			Button purchase = root.Q<Button>(PcEquipmentPanelView.PurchaseButtonPrefix + candidate.Id.Value);
			VisualElement dialog = root.Q<VisualElement>(PcEquipmentPanelView.ConfirmationRootName);
			long startingCommands = state.Log.TotalRecorded;

			Assert.IsFalse(purchase.enabledSelf);
			Assert.AreEqual(localization.Get("pc.equipment.unaffordable"), purchase.text);
			Submit(purchase);

			Assert.AreEqual(DisplayStyle.None, dialog.resolvedStyle.display);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
			Assert.AreEqual(6, state.Equipment.OwnedItemCount);
			Assert.AreEqual(25, state.Equipment.Rating);
			Assert.AreEqual(startingCommands, state.Log.TotalRecorded);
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
			Assert.AreEqual("Price: $15", root.Q<Label>(licenseName + "-price").text);
			Assert.IsTrue(purchase.enabledSelf);
			Assert.AreEqual("Purchase", purchase.text);
			Assert.AreEqual(localization.Get("action.card.locked.software"), linkedOrder.text);
			shell.View.Commands.SetSoftwarePurchasesBusy(true);
			purchase = root.Q<Button>(SoftwarePanelView.PurchaseButtonPrefix + software.Id.Value);
			Assert.AreEqual(localization.Get("software.panel.busy"), purchase.text);
			Assert.IsFalse(purchase.enabledSelf);
			shell.View.Commands.SetSoftwarePurchasesBusy(false);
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
			shell.View.Commands.ShowSoftwarePurchaseResult(staleTask.Result);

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

			shell.View.Commands.ShowSoftwarePurchaseError();
			Assert.AreEqual(localization.Get("software.panel.status.failed"), root.Q<Label>(SoftwarePanelView.PurchaseStatusName).text);
			Submit(root.Q<Button>(SoftwarePanelView.RetryButtonName));
			yield return null;
			yield return null;

			Assert.AreEqual(staleCommandCount + 1, state.Log.TotalRecorded, "Retrying an error state must only refresh the projection");
			Assert.IsTrue(state.Software.HasSoftware(software.Id));
			Assert.AreEqual(software.PriceMinor, state.Character.MoneyMinor);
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
	}
}
