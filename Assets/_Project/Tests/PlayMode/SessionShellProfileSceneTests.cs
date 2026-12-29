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
	public sealed class SessionShellProfileSceneTests
	{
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
			Assert.AreEqual("Balance: $150", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("1970 · Day 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);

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
			Assert.AreEqual("$155", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("1970 · Day 1, 09:00", root.Q<Label>(SessionShellView.TimeName).text);
			Assert.AreEqual("IT XP: 25", root.Q<Label>(ProfilePanelView.XpName).text);
			Assert.AreEqual("PC rating: 10", root.Q<Label>(ProfilePanelView.PcRatingName).text);
			Assert.AreEqual("Balance: $155", root.Q<Label>(ProfilePanelView.MoneyName).text);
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
			Assert.AreEqual("Balance: $150", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("Career status", root.Q<Label>(ProfilePanelView.CareerSectionHeadingName).text);
			Assert.AreEqual("Money", root.Q<Label>(ProfilePanelView.MoneySectionHeadingName).text);
			Assert.AreEqual("Needs", root.Q<Label>(ProfilePanelView.NeedsSectionHeadingName).text);
			Assert.AreEqual(80f, root.Q<ProgressBar>(ProfilePanelView.SatietyBarName).value);
			Assert.AreEqual(85f, root.Q<ProgressBar>(ProfilePanelView.EnergyBarName).value);
			Assert.AreEqual("1970 · Day 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);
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
			Assert.AreEqual("Balance: $0", root.Q<Label>(ProfilePanelView.MoneyName).text);
			Assert.AreEqual("1970 · Day 1, 08:05", root.Q<Label>(SessionShellView.TimeName).text);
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
			Assert.AreEqual("1970 · День 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);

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
			Assert.AreEqual("1970 · День 1, 08:00", root.Q<Label>(SessionShellView.TimeName).text);
		}
	}
}
