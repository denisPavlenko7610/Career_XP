using System.Collections;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class LifeRecoveryPanelSceneTests
	{
		private const string MainScene = "Main";

		private static IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			Assert.AreEqual(1, scopes.Length);
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
		}

		private static IEnumerator WaitForCatalog(ClassicCatalogProvider catalogProvider)
		{
			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing recovery options");
		}

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static GameState CreateState(long moneyMinor, int satiety = 80, int energy = 85)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, satiety, energy, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		[UnityTest]
		public IEnumerator LifeTab_DisplaysForecastRefusalAndSubmitsAvailableFood()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			yield return WaitForCatalog(catalogProvider);

			ClassicCatalog catalog = catalogProvider.Catalog;
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState sessionState = CreateState(199);
			session.ReplaceState(new GameSessionState(sessionState, 17, 1));
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "life"));
			yield return null;

			VisualElement productionPanel = root.Q<VisualElement>(LifeRecoveryPanelView.RootName);
			Assert.IsNotNull(productionPanel);
			Assert.AreEqual(8, productionPanel.Q<VisualElement>(LifeRecoveryPanelView.FoodListName).childCount);
			Assert.AreEqual(6, productionPanel.Q<VisualElement>(LifeRecoveryPanelView.RestListName).childCount);

			VisualElement host = new VisualElement();
			host.name = "life-recovery-test-host";
			root.Q<VisualElement>(SessionShellView.TabPagePrefix + "life").Add(host);
			GameState state = CreateState(199);

			using (LifeRecoveryPanelView panel = new LifeRecoveryPanelView(host, localization))
			{
				panel.Display(new FoodRestProjectionQueryService(state, catalog).GetProjection());

				ContentId sandwichId = ContentId.Create("classic.food.2");
				Button sandwichButton = host.Q<Button>(LifeRecoveryPanelView.ButtonName(sandwichId));
				Assert.IsNotNull(sandwichButton);
				Assert.IsFalse(sandwichButton.enabledSelf);
				Assert.AreEqual(localization.Get("action.card.locked.money"), host.Q<Label>(LifeRecoveryPanelView.FailureName(sandwichId)).text);
				Assert.AreEqual("Cost: $2.00", host.Q<Label>(LifeRecoveryPanelView.CostName(sandwichId)).text);
				Assert.AreEqual("Time: 15 min", host.Q<Label>(LifeRecoveryPanelView.TimeName(sandwichId)).text);
				Assert.AreEqual("Satiety after action: 80 → 80", host.Q<Label>(LifeRecoveryPanelView.SatietyName(sandwichId)).text);

				yield return localization.SetLocaleAsync("uk");
				panel.SetLocale("uk");
				Assert.AreEqual("Їжа та відпочинок", host.Q<Label>(LifeRecoveryPanelView.TitleName).text);

				yield return localization.SetLocaleAsync("ru");
				panel.SetLocale("ru");
				Assert.AreEqual("Еда и отдых", host.Q<Label>(LifeRecoveryPanelView.TitleName).text);

				yield return localization.SetLocaleAsync("en");
				panel.SetLocale("en");
				state = CreateState(200);
				panel.Display(new FoodRestProjectionQueryService(state, catalog).GetProjection());

				PerformActionCommand submitted = default;
				CommandResult commandResult = default;
				panel.ActionSubmitted += command =>
				{
					submitted = command;
					commandResult = new ActionCommandHandler(state, catalog.Actions).Handle(command);
				};
				sandwichButton = host.Q<Button>(LifeRecoveryPanelView.ButtonName(sandwichId));

				Assert.IsTrue(sandwichButton.enabledSelf);
				Assert.AreEqual(string.Empty, host.Q<Label>(LifeRecoveryPanelView.FailureName(sandwichId)).text);
				Assert.AreEqual("Satiety after action: 80 → 98", host.Q<Label>(LifeRecoveryPanelView.SatietyName(sandwichId)).text);
				Submit(sandwichButton);

				Assert.AreEqual(sandwichId, submitted.ActionId);
				Assert.AreEqual(15, submitted.DurationMinutes);
				Assert.IsTrue(commandResult.Succeeded, commandResult.ToString());
				Assert.AreEqual(495, state.Clock.TotalMinutes);
				Assert.AreEqual(0, state.Character.MoneyMinor);
				Assert.AreEqual(98, state.Character.Satiety);
				Assert.AreEqual(85, state.Character.Energy);
			}
		}

		[UnityTest]
		public IEnumerator Profile_QuickFoodAndSleep_ExecuteWithoutLeavingProfile()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			yield return WaitForCatalog(catalogProvider);

			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateState(0, 0, 0);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			SessionShellView view = shell.View;
			string profileTabId = view.CurrentTabId;
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Button foodButton = root.Q<Button>(ProfilePanelView.QuickFoodButtonName);
			PerformActionCommand submitted = default;
			view.ActionSubmitted += command => submitted = command;

			Assert.IsNotNull(foodButton);
			Assert.IsTrue(foodButton.enabledSelf);
			Submit(foodButton);
			Assert.AreEqual(ContentId.Create("classic.action.food_aid"), submitted.ActionId);

			for (int attempt = 0; attempt < 120 && state.Character.Satiety == 0; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(15, state.Character.Satiety);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(profileTabId, view.CurrentTabId);

			Button sleepButton = root.Q<Button>(ProfilePanelView.QuickSleepButtonName);

			Assert.IsNotNull(sleepButton);
			Assert.IsTrue(sleepButton.enabledSelf);
			Submit(sleepButton);

			for (int attempt = 0; attempt < 120 && state.Clock.TotalMinutes < 1020; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(1020, state.Clock.TotalMinutes);
			Assert.AreEqual(85, state.Character.Energy);
			Assert.AreEqual(profileTabId, view.CurrentTabId);
		}

		[UnityTest]
		public IEnumerator Profile_QuickFoodAtFullSatiety_IsDisabledWithReason()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			yield return WaitForCatalog(catalogProvider);

			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateState(0, 100, 0);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Button foodButton = root.Q<Button>(ProfilePanelView.QuickFoodButtonName);
			Label failure = root.Q<Label>(ProfilePanelView.QuickFoodFailureName);
			long startingMinutes = state.Clock.TotalMinutes;

			Assert.IsNotNull(foodButton);
			Assert.IsNotNull(failure);
			Assert.IsFalse(foodButton.enabledSelf);
			Assert.IsTrue(failure.resolvedStyle.display != DisplayStyle.None);
			Assert.IsFalse(string.IsNullOrEmpty(failure.text));
			Submit(foodButton);
			yield return null;

			Assert.AreEqual(100, state.Character.Satiety);
			Assert.AreEqual(startingMinutes, state.Clock.TotalMinutes);
		}
	}
}