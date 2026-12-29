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
	public sealed class SessionShellCareerTabSceneTests
	{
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
			Assert.AreEqual(24, gigs.childCount);
			Assert.AreEqual("Required software: Line editor", root.Q<Label>(CareerWorkPanelView.GigCardPrefix + "classic.gig.07-software").text);
			string firstGigName = CareerWorkPanelView.GigCardPrefix + "classic.gig.01";
			Assert.AreEqual("Reward: $13.20", root.Q<Label>(firstGigName + "-reward").text);
			Assert.AreEqual("XP: 10", root.Q<Label>(firstGigName + "-xp").text);
			Assert.AreEqual("Time: 1 h", root.Q<Label>(firstGigName + "-duration").text);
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
			Assert.AreEqual(24, gigs.childCount);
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

			FindShell().Menu.Hide();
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

			Assert.AreEqual(6, gigs.childCount);
			Assert.IsNotNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.01"));
			Assert.IsNull(root.Q<VisualElement>(CareerWorkPanelView.GigCardPrefix + "classic.gig.04"));
			Assert.AreEqual("Show all orders", filter.text);
			search.value = "classic.gig.07";
			yield return null;
			Assert.AreEqual(1, gigs.childCount);
			Assert.AreEqual(localization.Get("career.work.orders.empty"), root.Q<Label>("career-work-orders-empty").text);
			search.value = string.Empty;
			yield return null;
			Assert.AreEqual(6, gigs.childCount);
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
			Assert.AreEqual(24, gigs.childCount);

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
			string[] expectedTimes = { "Time: 1 h", "Time: 2 h", "Time: 4 h" };
			string[] expectedRewards = { "Reward: $8", "Reward: $16", "Reward: $32" };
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
			FindShell().Menu.Hide();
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
			Assert.AreEqual("$166", root.Q<Label>(SessionShellView.MoneyName).text);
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

			VisualElement scene = root.Q<VisualElement>(SessionShellView.PromotionSceneName);
			Assert.AreEqual(DisplayStyle.Flex, scene.style.display.value);
			Assert.AreEqual("Self-taught", scene.Q<Label>(SessionShellView.PromotionSceneTitleName).text);
			StringAssert.Contains("Hourly pay:", scene.Q<Label>("promotion-scene-details").text);
			Assert.AreEqual(1, scene.Query<Button>().ToList().Count);

			Submit(scene.Q<Button>(SessionShellView.PromotionSceneContinueName));
			yield return null;

			Assert.AreEqual(DisplayStyle.None, scene.style.display.value);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);

			shell.View.RefreshProjection();
			session.ReplaceState(new GameSessionState(state, 17, 1));
			yield return null;

			Assert.AreEqual(DisplayStyle.None, scene.style.display.value);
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
			Assert.AreEqual(DisplayStyle.None, root.Q<VisualElement>(SessionShellView.PromotionSceneName).style.display.value);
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
			Assert.AreEqual("Software: not owned / Line editor", softwareProgress.text);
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
	}
}
