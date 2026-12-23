using System.Collections;
using System.Threading;
using System.Threading.Tasks;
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
	public sealed class TournamentPanelSceneTests
	{
		private const string MainScene = "Main";

		private sealed class MemorySavePort : IGameSessionSavePort
		{
			public int SaveCalls { get; private set; }
			public GameSessionSaveData LastData { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(
				GameSessionSaveData data,
				CancellationToken cancellationToken = default)
			{
				SaveCalls++;
				LastData = data;

				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(data));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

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

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing tournaments");
		}

		private static IEnumerator WaitForTab(SessionShellScreen shell, string tabId)
		{
			for (int attempt = 0; attempt < 30 && shell.View.CurrentTabId != tabId; attempt++)
			{
				yield return null;
			}

			Assert.AreEqual(tabId, shell.View.CurrentTabId);
			yield return null;
			yield return null;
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

		private static GameState CreateState(ClassicCatalog catalog, long xp)
		{
			return GameState.StartNew(
				new StartingConfig(200000, xp, 0, 80, 85, 480, StartingConfig.MaximumPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				software: new SoftwareState(catalog.Software),
				courses: new CourseState(catalog.Courses));
		}

		private static IEnumerator AnswerQuestions(
			VisualElement root,
			TournamentCardProjection tournament,
			ClassicCatalog catalog,
			bool correct)
		{
			foreach (TournamentQuestionProjection question in tournament.Questions)
			{
				int correctIndex = catalog.QuizQuestions.Get(question.QuestionId).CorrectIndex;
				int selectedIndex = correct ? correctIndex : (correctIndex + 1) % 3;
				Button answerButton = root.Q<Button>(TournamentPanelView.AnswerButtonPrefix + selectedIndex.ToString());
				Assert.IsNotNull(answerButton);
				Submit(answerButton);
				Submit(root.Q<Button>(TournamentPanelView.NextButtonName));
				yield return null;
			}
		}

		[UnityTest]
		public IEnumerator CareerPanel_ShowsLockReasonAndCancelsUnfinishedAttemptAfterTabExit()
		{
			yield return OpenMain();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return WaitForCatalog(catalogProvider);
			ClassicCatalog catalog = catalogProvider.Catalog;
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateState(catalog, 0);
			session.ReplaceState(new GameSessionState(state, 17, 5));
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			shell.View.RefreshProjection();
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return WaitForTab(shell, "classic.career");
			Label title = root.Q<Label>(TournamentPanelView.TitleName);
			Assert.AreEqual("Tournaments", title.text);
			yield return localization.SetLocaleAsync("uk");
			yield return null;
			Assert.AreEqual("Турніри", title.text);
			yield return localization.SetLocaleAsync("ru");
			yield return null;
			Assert.AreEqual("Турниры", title.text);
			yield return localization.SetLocaleAsync("en");
			yield return null;

			Button lockedRewardButton = root.Q<Button>(TournamentPanelView.RewardButtonPrefix + "classic.tournament.2");
			Label lockedReason = root.Q<Label>("tournament-card-classic.tournament.2-availability");
			Assert.IsNotNull(lockedRewardButton);
			Assert.IsNotNull(lockedReason);
			Assert.IsFalse(lockedRewardButton.enabledSelf);
			StringAssert.Contains("800", lockedReason.text);

			Submit(root.Q<Button>(TournamentPanelView.RewardButtonPrefix + "classic.tournament.1"));
			yield return null;
			Assert.AreEqual(DisplayStyle.Flex, root.Q<VisualElement>(TournamentPanelView.QuestionSectionName).style.display.value);
			Submit(root.Q<Button>(TournamentPanelView.AnswerButtonPrefix + "0"));
			Submit(root.Q<Button>(TournamentPanelView.NextButtonName));
			yield return null;
			StringAssert.Contains("2 of 5", root.Q<Label>(TournamentPanelView.ProgressName).text);

			long startingMoney = state.Character.MoneyMinor;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "life"));
			yield return WaitForTab(shell, "classic.life");

			Assert.AreEqual(DisplayStyle.None, root.Q<VisualElement>(TournamentPanelView.QuestionSectionName).style.display.value);
			Assert.AreEqual(0, state.Career.TournamentWins);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);

			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return WaitForTab(shell, "classic.career");
			Submit(root.Q<Button>(TournamentPanelView.RewardButtonPrefix + "classic.tournament.1"));
			yield return null;
			StringAssert.Contains("1 of 5", root.Q<Label>(TournamentPanelView.ProgressName).text);
		}

		[UnityTest]
		public IEnumerator TournamentPanel_DisposingUnfinishedAttemptDoesNotSaveAndReopenStartsFresh()
		{
			yield return OpenMain();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return WaitForCatalog(catalogProvider);
			ClassicCatalog catalog = catalogProvider.Catalog;
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return WaitForTab(shell, "classic.career");

			GameState state = CreateState(catalog, 0);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 17, 5));
			TournamentProjectionQueryService query = new TournamentProjectionQueryService(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);
			TournamentCardProjection tournament = null;

			foreach (TournamentCardProjection candidate in query.GetProjection().Tournaments)
			{
				if (candidate.Id == ContentId.Create("classic.tournament.1"))
				{
					tournament = candidate;
				}
			}

			Assert.IsNotNull(tournament);
			MemorySavePort savePort = new MemorySavePort();
			Task<SaveResult<GameSessionSaveData>> initialSave = savePort.SaveAsync(session.CaptureSaveData());
			Assert.AreEqual(SaveStatus.Succeeded, initialSave.Result.Status);
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			int submittedCount = 0;
			VisualElement careerPage = root.Q<VisualElement>(SessionShellView.TabPagePrefix + "career");
			VisualElement firstHost = new VisualElement();
			careerPage.Add(firstHost);

			using (TournamentPanelView panel = new TournamentPanelView(firstHost, localization))
			{
				panel.PlaySubmitted += command =>
				{
					submittedCount++;
					_ = autoSave.Begin(session, handler, command);
				};
				panel.Display(query.GetProjection(), session.SessionId);
				Submit(firstHost.Q<Button>(TournamentPanelView.RewardButtonPrefix + tournament.Id.Value));

				TournamentQuestionProjection firstQuestion = tournament.Questions[0];
				int correctIndex = catalog.QuizQuestions.Get(firstQuestion.QuestionId).CorrectIndex;
				Submit(firstHost.Q<Button>(TournamentPanelView.AnswerButtonPrefix + correctIndex.ToString()));
				Submit(firstHost.Q<Button>(TournamentPanelView.NextButtonName));
				yield return null;

				StringAssert.Contains("2 of 5", firstHost.Q<Label>(TournamentPanelView.ProgressName).text);
				Assert.AreEqual(0, submittedCount);
				Assert.AreEqual(1, savePort.SaveCalls);
				Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
				Assert.AreEqual(startingXp, state.Character.Xp);
				Assert.AreEqual(0, state.Career.TournamentWins);
			}

			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(0, submittedCount);
			Assert.AreEqual(startingMoney, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(startingXp, savePort.LastData.Character.Xp);
			Assert.AreEqual(0, savePort.LastData.Career.TournamentWins);

			VisualElement secondHost = new VisualElement();
			careerPage.Add(secondHost);

			using (TournamentPanelView panel = new TournamentPanelView(secondHost, localization))
			{
				panel.PlaySubmitted += command =>
				{
					submittedCount++;
					_ = autoSave.Begin(session, handler, command);
				};
				panel.Display(query.GetProjection(), session.SessionId);
				Submit(secondHost.Q<Button>(TournamentPanelView.RewardButtonPrefix + tournament.Id.Value));
				yield return null;

				StringAssert.Contains("1 of 5", secondHost.Q<Label>(TournamentPanelView.ProgressName).text);
				Submit(secondHost.Q<Button>(TournamentPanelView.CancelButtonName));
				yield return null;

				Assert.AreEqual(DisplayStyle.None, secondHost.Q<VisualElement>(TournamentPanelView.QuestionSectionName).style.display.value);
				Assert.AreEqual(0, submittedCount);
				Assert.AreEqual(1, savePort.SaveCalls);
				Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
				Assert.AreEqual(startingXp, state.Character.Xp);
				Assert.AreEqual(0, state.Career.TournamentWins);
			}

			session.Dispose();
		}

		[UnityTest]
		public IEnumerator TournamentPanel_WinPaysOnceAndPracticeDuringCooldownPaysNothing()
		{
			yield return OpenMain();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			yield return WaitForCatalog(catalogProvider);
			ClassicCatalog catalog = catalogProvider.Catalog;
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return WaitForTab(shell, "classic.career");

			GameState state = CreateState(catalog, 0);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 17, 5));
			TournamentProjectionQueryService query = new TournamentProjectionQueryService(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);
			TournamentCardProjection tournament = null;

			foreach (TournamentCardProjection candidate in query.GetProjection().Tournaments)
			{
				if (candidate.Id == ContentId.Create("classic.tournament.1"))
				{
					tournament = candidate;
				}
			}

			Assert.IsNotNull(tournament);
			VisualElement host = new VisualElement();
			root.Q<VisualElement>(SessionShellView.TabPagePrefix + "career").Add(host);
			MemorySavePort savePort = new MemorySavePort();
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			int submittedCount = 0;
			AutoSaveTournamentCommandTicket ticket = default;

			using (TournamentPanelView panel = new TournamentPanelView(host, localization))
			{
				panel.PlaySubmitted += command =>
				{
					submittedCount++;
					ticket = autoSave.Begin(session, handler, command);
					panel.ShowCommandResult(ticket.PlayResult, command.IsPractice);
				};
				panel.Display(query.GetProjection(), session.SessionId);

				Submit(host.Q<Button>(TournamentPanelView.RewardButtonPrefix + tournament.Id.Value));
				yield return AnswerQuestions(host, tournament, catalog, false);
				Assert.IsTrue(ticket.PlayResult.Succeeded);
				Assert.IsFalse(ticket.PlayResult.Won);
				Assert.AreEqual(0, ticket.PlayResult.CorrectAnswers);
				Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
				Assert.AreEqual(startingXp, state.Character.Xp);
				Assert.AreEqual(0, state.Career.TournamentWins);
				StringAssert.Contains("0/5", host.Q<Label>(TournamentPanelView.ResultName).text);

				Submit(host.Q<Button>(TournamentPanelView.ResultBackButtonName));
				panel.Display(query.GetProjection(), session.SessionId);
				Submit(host.Q<Button>(TournamentPanelView.RewardButtonPrefix + tournament.Id.Value));
				yield return AnswerQuestions(host, tournament, catalog, true);
				Assert.IsTrue(ticket.PlayResult.Succeeded);
				Assert.IsTrue(ticket.PlayResult.Won);
				Assert.AreEqual(5, ticket.PlayResult.CorrectAnswers);
				Assert.AreEqual(startingMoney + 4000, state.Character.MoneyMinor);
				Assert.AreEqual(startingXp + 40, state.Character.Xp);
				Assert.AreEqual(1, state.Career.TournamentWins);
				Assert.AreEqual(2, submittedCount);
				StringAssert.Contains("5/5", host.Q<Label>(TournamentPanelView.ResultName).text);
				StringAssert.Contains("40", host.Q<Label>(TournamentPanelView.RewardResultName).text);

				while (!ticket.SaveTask.IsCompleted)
				{
					yield return null;
				}

				Assert.AreEqual(SaveStatus.Succeeded, ticket.SaveTask.Result.Value);
				Assert.AreEqual(2, savePort.SaveCalls);
				Submit(host.Q<Button>(TournamentPanelView.ResultBackButtonName));
				panel.Display(query.GetProjection(), session.SessionId);

				Button rewardButton = host.Q<Button>(TournamentPanelView.RewardButtonPrefix + tournament.Id.Value);
				Label cooldown = host.Q<Label>("tournament-card-classic.tournament.1-availability");
				Assert.IsFalse(rewardButton.enabledSelf);
				StringAssert.Contains("Next reward in", cooldown.text);
				Submit(rewardButton);
				Assert.AreEqual(2, submittedCount);

				Submit(host.Q<Button>(TournamentPanelView.PracticeButtonPrefix + tournament.Id.Value));
				yield return AnswerQuestions(host, tournament, catalog, true);
				Assert.IsTrue(ticket.PlayResult.Succeeded);
				Assert.AreEqual(startingMoney + 4000, state.Character.MoneyMinor);
				Assert.AreEqual(startingXp + 40, state.Character.Xp);
				Assert.AreEqual(1, state.Career.TournamentWins);
				Assert.AreEqual(3, submittedCount);

				while (!ticket.SaveTask.IsCompleted)
				{
					yield return null;
				}

				Assert.AreEqual(SaveStatus.Succeeded, ticket.SaveTask.Result.Value);
				Assert.AreEqual(3, savePort.SaveCalls);
			}

			session.Dispose();
		}
	}
}