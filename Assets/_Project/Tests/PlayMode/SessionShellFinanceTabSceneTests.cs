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
	public sealed class SessionShellFinanceTabSceneTests
	{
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
			string detailName = entries[0].name + "-detail";
			string englishDetail = entries[0].Q<Label>(detailName).text;
			StringAssert.Contains("Interest", englishDetail);
			StringAssert.Contains("Day 1", englishDetail);
			Assert.AreEqual("Monthly interest", entries[0].Q<Label>(className: "financial-journal-entry-source").text);
			Assert.AreEqual("+$2", entries[0].Q<Label>(className: "financial-journal-entry-amount").text);

			yield return localization.SetLocaleAsync("uk");
			yield return null;

			StringAssert.Contains("Відсотки", entries[0].Q<Label>(detailName).text);
			Assert.AreEqual("Місячні відсотки", entries[0].Q<Label>(className: "financial-journal-entry-source").text);
		}

		[UnityTest]
		public IEnumerator FinanceTab_DisplaysUnpaidRentAsNeutralLocalizedShortfall()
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
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85);
			state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				"housing.rent.unpaid.480",
				FinancialTransactionType.UnpaidRent,
				"finance.journal.source.housing_rent_unpaid",
				480,
				25,
				0,
				0));
			session.ReplaceState(new GameSessionState(state, 17, 1));
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			VisualElement entries = root.Q<VisualElement>(FinancialJournalPanelView.EntriesName);
			Assert.AreEqual(1, entries.childCount);
			VisualElement entry = entries[0];
			Label detail = entry.Q<Label>(entry.name + "-detail");
			Label source = entry.Q<Label>(className: "financial-journal-entry-source");
			Label amount = entry.Q<Label>(className: "financial-journal-entry-amount");

			StringAssert.Contains("Unpaid rent", detail.text);
			Assert.AreEqual("Rent shortfall", source.text);
			Assert.AreEqual("$0.25", amount.text);
			Assert.IsFalse(amount.ClassListContains("financial-journal-entry-amount--positive"));
			Assert.IsFalse(amount.ClassListContains("financial-journal-entry-amount--negative"));

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			entry = entries[0];
			detail = entry.Q<Label>(entry.name + "-detail");
			source = entry.Q<Label>(className: "financial-journal-entry-source");
			amount = entry.Q<Label>(className: "financial-journal-entry-amount");
			StringAssert.Contains("Несплачена оренда", detail.text);
			Assert.AreEqual("Недоплата за оренду", source.text);
			Assert.AreEqual("$0,25", amount.text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			entry = entries[0];
			detail = entry.Q<Label>(entry.name + "-detail");
			source = entry.Q<Label>(className: "financial-journal-entry-source");
			amount = entry.Q<Label>(className: "financial-journal-entry-amount");
			StringAssert.Contains("Неоплаченная аренда", detail.text);
			Assert.AreEqual("Недоплата за аренду", source.text);
			Assert.AreEqual("$0,25", amount.text);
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
			StringAssert.Contains("$1000", interestRule.text);
			StringAssert.Contains("$100,000", wallet.text);
			StringAssert.Contains("$300,000", deposit.text);
			StringAssert.Contains("$300,000", minimum.text);
			StringAssert.Contains("$1,000", forecast.text);
			StringAssert.Contains("Month 2", nextInterest.text);
			StringAssert.Contains("Day 1", nextInterest.text);
			StringAssert.Contains("00:00", nextInterest.text);

			Assert.IsTrue(state.Bank.TryWithdraw(Money.FromCents(29000000)));
			session.ReplaceState(new GameSessionState(state, 17, 2));
			shell.View.RefreshProjection();
			yield return null;

			StringAssert.Contains("$390,000", wallet.text);
			StringAssert.Contains("$10,000", deposit.text);
			StringAssert.Contains("$10,000", minimum.text);
			StringAssert.Contains("$50", forecast.text);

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
		public IEnumerator FinanceTab_BusinessForecastUsesMaintenanceAndPausesInTheMenu()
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
			StringAssert.Contains("while the game is open", panel.Q<Label>(BusinessPanelView.ActiveTimeNoteName).text);
			StringAssert.Contains("$0", panel.Q<Label>(BusinessPanelView.SummaryName).text);
			StringAssert.Contains("$1,000", panel.Q<Label>(BusinessPanelView.PriceName(business.Id)).text);
			StringAssert.Contains("$80", panel.Q<Label>(BusinessPanelView.GrossName(business.Id)).text);
			StringAssert.Contains("$30", panel.Q<Label>(BusinessPanelView.UpkeepName(business.Id)).text);
			StringAssert.Contains("$50", panel.Q<Label>(BusinessPanelView.NetName(business.Id)).text);
			StringAssert.Contains("in 20 min", panel.Q<Label>(BusinessPanelView.PaybackName(business.Id)).text);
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
			StringAssert.Contains("$50", panel.Q<Label>(BusinessPanelView.NetName(business.Id)).text);

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			StringAssert.Contains("поки гру відкрито", panel.Q<Label>(BusinessPanelView.ActiveTimeNoteName).text);
			yield return localization.SetLocaleAsync("ru");
			yield return null;
			StringAssert.Contains("пока игра открыта", panel.Q<Label>(BusinessPanelView.ActiveTimeNoteName).text);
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
			StringAssert.Contains("$0", monthlyExpenses.text);

			int initialRestDuration = GetActionDuration(state, catalog, "classic.rest.2");
			ContentId rentalId = ContentId.Create("classic.housing.02");
			Submit(propertyPanel.Q<Button>(PropertyPanelView.HousingActionName(rentalId)));

			for (int attempt = 0; attempt < 120 && state.Housing.ActiveHousingId != rentalId; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(rentalId, state.Housing.ActiveHousingId);
			StringAssert.Contains("$100", monthlyExpenses.text);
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
			StringAssert.Contains("$100", monthlyExpenses.text);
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
			StringAssert.Contains("$175", monthlyExpenses.text);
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
			StringAssert.Contains("$0", monthlyExpenses.text);
			Assert.AreEqual(initialGigDuration, GetGigDuration(state, catalog, "classic.gig.02"));

			yield return localization.SetLocaleAsync("uk");
			yield return null;
			Assert.AreEqual("Майно і транспорт", propertyPanel.Q<Label>(PropertyPanelView.TitleName).text);
			StringAssert.Contains("Витрати на місяць", monthlyExpenses.text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;
			Assert.AreEqual("Имущество и транспорт", propertyPanel.Q<Label>(PropertyPanelView.TitleName).text);
			StringAssert.Contains("Расходы в месяц", monthlyExpenses.text);
		}
	}
}
