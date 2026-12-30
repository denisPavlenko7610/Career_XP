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
	public sealed class SessionShellActionFeedbackSceneTests
	{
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

			Assert.AreEqual("$150", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Balance: $150", root.Q<Label>(ProfilePanelView.MoneyName).text);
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
			Assert.AreEqual("$162", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Balance: $162", root.Q<Label>(ProfilePanelView.MoneyName).text);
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
			Assert.AreEqual("Money: +$12; XP: +10", success.Message);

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
			Assert.AreEqual("$150", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Balance: $150", root.Q<Label>(ProfilePanelView.MoneyName).text);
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
		public IEnumerator ActionFeedback_UnpaidRentShowsLocalizedShortfallWarning()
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
				GameState state = CreateProfileState(100, 100, moneyMinor: 5000);
				long rentMinor = state.Character.MoneyMinor - action.CostMinor + 1;
				long rentDueMinute = state.Clock.TotalMinutes + action.DurationMinutes;
				state.Housing.SetAddress(ContentId.Create("classic.housing.02"), rentMinor, rentDueMinute);
				session.ReplaceState(new GameSessionState(state, 17, 1));
				FakeSessionSavePort savePort = new FakeSessionSavePort();
				ActionCommandFeedbackService feedback = new ActionCommandFeedbackService(
					session,
					new FixedActionHandlerProvider(new ActionCommandHandler(state, actions)),
					new AutoSaveCommandService(savePort),
					notifications,
					localization);
				Task task = feedback.ExecuteAsync(new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid()));

				while (!task.IsCompleted)
				{
					yield return null;
				}

				Assert.IsFalse(task.IsFaulted, task.Exception?.ToString());
				Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
				Assert.AreEqual(1, savePort.SaveCalls);

				Notification warning = null;

				foreach (Notification notification in notifications.Visible)
				{
					if (notification.Key == "housing-rent-unpaid")
					{
						warning = notification;
					}
				}

				CultureInfo culture = CultureInfo.GetCultureInfo("en-US");

				if (localization.CurrentLocale == "uk")
				{
					culture = CultureInfo.GetCultureInfo("uk-UA");
				}
				else if (localization.CurrentLocale == "ru")
				{
					culture = CultureInfo.GetCultureInfo("ru-RU");
				}

				NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
				numberFormat.CurrencySymbol = "$";
				numberFormat.CurrencyPositivePattern = 0;
				numberFormat.CurrencyNegativePattern = 1;
				string rent = (rentMinor / 100m).ToString("C2", numberFormat);
				string shortfall = (1 / 100m).ToString("C2", numberFormat);
				string expectedMessage = localization.Get("housing.rent.unpaid", rent, shortfall);

				Assert.IsNotNull(warning);
				Assert.AreEqual(NotificationKind.Warning, warning.Kind);
				Assert.AreEqual(20, warning.Priority);
				Assert.AreEqual(expectedMessage, warning.Message);
			}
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
				Assert.AreEqual("Money: +$12; XP: +10", success.Message);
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
	}
}
