using System;
using System.Collections;
using System.Collections.Generic;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Localization;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace CareerXP.Tests
{
	public sealed class ActionCardViewTests
	{
		private const string MainScene = "Main";

		private static ContentCatalog<ActionDefinition> CreateCatalog(ActionDefinition action)
		{
			return new ContentCatalog<ActionDefinition>(new ActionDefinition[] { action });
		}

		private static GameState CreateState(
			long moneyMinor,
			int satiety,
			int energy,
			int pcRating = StartingConfig.DefaultPcRating
		)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, satiety, energy, 480, pcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		private static IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope[] scopes = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>();
			Assert.AreEqual(1, scopes.Length, "Main scene must hold exactly one session scope");
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
		}

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		[UnityTest]
		public IEnumerator AvailableCard_ShowsDetailsAndSubmitsOneCommand()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			GameState state = CreateState(500, 90, 85);
			ContentId actionId = ContentId.Create("test.action.card");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.card.name",
				60,
				500,
				new ActionRequirement(actionId, 85, 80, 90),
				new ActionEffect(actionId, 10, -8, -3, 1200),
				0,
				"always");
			ContentCatalog<ActionDefinition> catalog = CreateCatalog(action);
			ActionQueryResult queryResult = new ActionQueryService(state, catalog).GetActions()[0];
			ActionCommandHandler handler = new ActionCommandHandler(state, catalog);
			int commandCount = 0;
			CommandResult commandResult = default;
			VisualElement root = UnityEngine.Object.FindObjectsByType<SessionShellScreen>()[0]
				.GetComponent<UIDocument>()
				.rootVisualElement;
			VisualElement profilePage = root.Q<VisualElement>("shell-page-profile");

			using (ActionCardView card = new ActionCardView(
				profilePage,
				queryResult,
				"Test action",
				localization,
				command =>
				{
					commandCount++;
					commandResult = handler.Handle(command);
				}))
			{
				Assert.IsTrue(queryResult.IsAvailable);
				Assert.AreEqual("Test action", profilePage.Q<Label>(ActionCardView.TitleName).text);
				Assert.AreEqual("Time: 60 min", profilePage.Q<Label>(ActionCardView.TimeName).text);
				Assert.AreEqual("Cost: $5.00", profilePage.Q<Label>(ActionCardView.CostName).text);
				Assert.AreEqual("Reward: $12.00", profilePage.Q<Label>(ActionCardView.RewardName).text);
				Assert.AreEqual("XP: +10", profilePage.Q<Label>(ActionCardView.XpName).text);
				Assert.AreEqual("Energy: −8", profilePage.Q<Label>(ActionCardView.EnergyName).text);
				Assert.AreEqual("Satiety: −3", profilePage.Q<Label>(ActionCardView.SatietyName).text);
				Assert.AreEqual(DisplayStyle.None, profilePage.Q<VisualElement>(ActionCardView.PcRatingName).style.display.value);
				Assert.AreEqual("Requires energy at least 85", profilePage.Q<Label>(ActionCardView.MinimumEnergyName).text);
				Assert.AreEqual("Requires satiety at least 80", profilePage.Q<Label>(ActionCardView.MinimumSatietyName).text);
				Assert.AreEqual("Requires satiety at most 90", profilePage.Q<Label>(ActionCardView.MaximumSatietyName).text);
				Assert.AreEqual(DisplayStyle.None, profilePage.Q<VisualElement>(ActionCardView.FailureContainerName).style.display.value);
				Assert.IsTrue(profilePage.Q<Button>(ActionCardView.PerformButtonName).enabledSelf);

				Submit(profilePage.Q<Button>(ActionCardView.PerformButtonName));

				Assert.AreEqual(1, commandCount);
				Assert.IsTrue(commandResult.Succeeded, commandResult.ToString());
				Assert.AreEqual(540, state.Clock.TotalMinutes);
				Assert.AreEqual(1200, state.Character.MoneyMinor);
				Assert.AreEqual(10, state.Character.Xp);
				Assert.AreEqual(77, state.Character.Energy);
				Assert.AreEqual(84, state.Character.Satiety);
			}
		}

		[UnityTest]
		public IEnumerator BusyCard_BlocksRepeatedSubmitAndReturnsToReady()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			GameState state = CreateState(15000, 80, 85);
			ContentId actionId = ContentId.Create("test.action.busy");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.busy.name",
				60,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 1, 0, 0),
				0,
				"always");
			ActionQueryResult queryResult = new ActionQueryService(state, CreateCatalog(action)).GetActions()[0];
			VisualElement root = UnityEngine.Object.FindObjectsByType<SessionShellScreen>()[0]
				.GetComponent<UIDocument>()
				.rootVisualElement;
			VisualElement profilePage = root.Q<VisualElement>("shell-page-profile");
			int submissionCount = 0;
			List<PerformActionCommand> submittedCommands = new List<PerformActionCommand>();

			using (ActionCardView card = new ActionCardView(
				profilePage,
				queryResult,
				"Busy action",
				localization,
				command =>
				{
					submissionCount++;
					submittedCommands.Add(command);
				}))
			{
				Button button = profilePage.Q<Button>(ActionCardView.PerformButtonName);

				Submit(button);

				Assert.AreEqual(1, submissionCount);
				Assert.IsFalse(button.enabledSelf);
				Assert.AreEqual("Working...", button.text);

				Submit(button);

				Assert.AreEqual(1, submissionCount);

				card.SetBusy(false);

				Assert.IsTrue(button.enabledSelf);
				Assert.AreEqual("Perform", button.text);

				Submit(button);

				Assert.AreEqual(2, submissionCount);
				Assert.AreEqual(submittedCommands[0].OperationId, submittedCommands[1].OperationId);

				card.SetBusy(false);
				card.Refresh(queryResult, "Busy action", Guid.NewGuid(), 1);
				Submit(button);

				Assert.AreEqual(3, submissionCount);
				Assert.AreNotEqual(submittedCommands[0].OperationId, submittedCommands[2].OperationId);
			}
		}

		[UnityTest]
		public IEnumerator UnavailableCard_ShowsReasonAndDoesNotSubmitCommand()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			GameState state = CreateState(299, 80, 85);
			ContentId actionId = ContentId.Create("test.action.locked");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.locked.name",
				60,
				300,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0),
				0,
				"always");
			ContentCatalog<ActionDefinition> catalog = CreateCatalog(action);
			ActionQueryResult queryResult = new ActionQueryService(state, catalog).GetActions()[0];
			ActionCommandHandler handler = new ActionCommandHandler(state, catalog);
			int commandCount = 0;
			VisualElement root = UnityEngine.Object.FindObjectsByType<SessionShellScreen>()[0]
				.GetComponent<UIDocument>()
				.rootVisualElement;
			VisualElement profilePage = root.Q<VisualElement>("shell-page-profile");

			using (new ActionCardView(
				profilePage,
				queryResult,
				"Locked action",
				localization,
				command =>
				{
					commandCount++;
					handler.Handle(command);
				}))
			{
				Assert.IsFalse(queryResult.IsAvailable);
				Assert.AreEqual(RequirementFailure.NotEnoughMoney, queryResult.Failure);
				Assert.IsFalse(profilePage.Q<Button>(ActionCardView.PerformButtonName).enabledSelf);
				Assert.AreEqual(DisplayStyle.Flex, profilePage.Q<Label>(ActionCardView.FailureMessageName).style.display.value);
				Assert.IsNotEmpty(profilePage.Q<Label>(ActionCardView.FailureIconName).text);
				Assert.AreEqual("Unavailable: not enough money.", profilePage.Q<Label>(ActionCardView.FailureMessageName).text);

				Submit(profilePage.Q<Button>(ActionCardView.PerformButtonName));

				Assert.AreEqual(0, commandCount);
				Assert.AreEqual(480, state.Clock.TotalMinutes);
				Assert.AreEqual(299, state.Character.MoneyMinor);
			}
		}

		[UnityTest]
		public IEnumerator CardInterface_RefreshesForAllSupportedLocales()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			GameState state = CreateState(25000, 80, 85);
			ContentId actionId = ContentId.Create("classic.action.pc_upgrade_office");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"classic.action.pc_upgrade_office.name",
				5,
				25000,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0, 0, 25),
				0,
				"always");
			ContentCatalog<ActionDefinition> catalog = CreateCatalog(action);
			ActionQueryResult queryResult = new ActionQueryService(state, catalog).GetActions()[0];
			ActionCommandHandler handler = new ActionCommandHandler(state, catalog);
			CommandResult commandResult = default;
			VisualElement root = UnityEngine.Object.FindObjectsByType<SessionShellScreen>()[0]
				.GetComponent<UIDocument>()
				.rootVisualElement;
			VisualElement profilePage = root.Q<VisualElement>("shell-page-profile");

			using (ActionCardView card = new ActionCardView(
				profilePage,
				queryResult,
				localization.Get(action.NameKey),
				localization,
				command => commandResult = handler.Handle(command)))
			{
				Assert.IsTrue(queryResult.IsAvailable);
				Assert.AreEqual("Upgrade to office PC", profilePage.Q<Label>(ActionCardView.TitleName).text);
				Assert.AreEqual("PC rating after action: 25", profilePage.Q<Label>(ActionCardView.PcRatingName).text);

				Submit(profilePage.Q<Button>(ActionCardView.PerformButtonName));

				Assert.IsTrue(commandResult.Succeeded, commandResult.ToString());
				card.SetBusy(false);
				ActionQueryResult ownedResult = new ActionQueryService(state, catalog).GetActions()[0];
				card.Refresh(ownedResult, localization.Get(action.NameKey));

				Assert.IsFalse(ownedResult.IsAvailable);
				Assert.AreEqual(RequirementFailure.PcUpgradeAlreadyOwned, ownedResult.Failure);
				Assert.IsFalse(profilePage.Q<Button>(ActionCardView.PerformButtonName).enabledSelf);
				Assert.AreEqual(
					"Unavailable: this PC level is already owned.",
					profilePage.Q<Label>(ActionCardView.FailureMessageName).text);

				yield return localization.SetLocaleAsync("uk");
				card.Refresh(ownedResult, localization.Get(action.NameKey));

				Assert.AreEqual("Оновити до офісного ПК", profilePage.Q<Label>(ActionCardView.TitleName).text);
				Assert.AreEqual("Рейтинг ПК після дії: 25", profilePage.Q<Label>(ActionCardView.PcRatingName).text);
				Assert.AreEqual("Недоступно: цей рівень ПК уже придбано.", profilePage.Q<Label>(ActionCardView.FailureMessageName).text);

				yield return localization.SetLocaleAsync("ru");
				card.Refresh(ownedResult, localization.Get(action.NameKey));

				Assert.AreEqual("Улучшить ПК до офисного", profilePage.Q<Label>(ActionCardView.TitleName).text);
				Assert.AreEqual("Рейтинг ПК после действия: 25", profilePage.Q<Label>(ActionCardView.PcRatingName).text);
				Assert.AreEqual("Недоступно: этот уровень ПК уже приобретён.", profilePage.Q<Label>(ActionCardView.FailureMessageName).text);
			}
		}
	}
}