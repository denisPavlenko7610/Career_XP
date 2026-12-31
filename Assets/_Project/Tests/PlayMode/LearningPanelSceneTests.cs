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
	public sealed class LearningPanelSceneTests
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

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static GameState CreateState(ClassicCatalog catalog, long moneyMinor)
		{
			SoftwareState software = new SoftwareState(catalog.Software);
			CourseState courses = new CourseState(catalog.Courses);

			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				software: software,
				courses: courses);
		}

		[UnityTest]
		public IEnumerator LearningPanel_DisplaysCatalogFiltersCoursesAndSubmitsPurchaseAndStudy()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing learning data");
			ClassicCatalog catalog = catalogProvider.Catalog;
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Button careerTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "career");
			Submit(careerTab);
			yield return null;

			Assert.IsNotNull(root.Q<VisualElement>(LearningPanelView.RootName));
			Assert.AreEqual("Study / Work", careerTab.text);
			GameState state = CreateState(catalog, 200000);
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			LearningProjectionQueryService query = new LearningProjectionQueryService(
				state,
				catalog.Education,
				catalog.Courses,
				catalog.Ranks);
			VisualElement host = new VisualElement();
			host.name = "learning-test-host";
			root.Q<VisualElement>(SessionShellView.TabPagePrefix + "career").Add(host);

			using (LearningPanelView panel = new LearningPanelView(host, localization))
			{
				bool purchaseSubmitted = false;
				bool studySubmitted = false;
				ContentId submittedCourseId = default;
				panel.PurchaseSubmitted += id =>
				{
					purchaseSubmitted = true;
					submittedCourseId = id;
				};
				panel.StudySubmitted += id =>
				{
					studySubmitted = true;
					submittedCourseId = id;
				};
				panel.Display(query.GetProjection());

				Assert.AreEqual(4, host.Q<VisualElement>(LearningPanelView.EducationListName).childCount);
				string startingCard = LearningPanelView.EducationCardPrefix + catalog.StartingEducation.Id.Value;
				Button details = host.Q<Button>(startingCard + "-details");
				Label description = host.Q<Label>(startingCard + "-description");
				Assert.AreEqual(DisplayStyle.None, description.style.display.value);
				Submit(details);
				Assert.AreEqual(DisplayStyle.Flex, description.style.display.value);
				Submit(details);
				Assert.AreEqual(DisplayStyle.None, description.style.display.value);
				Assert.IsNotNull(host.Q<VisualElement>(LearningPanelView.CourseCardPrefix + course.Id.Value));
				Button availableFilter = host.Q<Button>(LearningPanelView.AvailableFilterName);
				Button purchasedFilter = host.Q<Button>(LearningPanelView.PurchasedFilterName);
				Assert.IsTrue(availableFilter.ClassListContains("learning-filter--selected"));
				Assert.IsFalse(purchasedFilter.ClassListContains("learning-filter--selected"));
				Assert.IsTrue(host.Q<Button>(LearningPanelView.PurchaseButtonPrefix + course.Id.Value).enabledSelf);

				Submit(purchasedFilter);

				Assert.IsNull(host.Q<VisualElement>(LearningPanelView.CourseCardPrefix + course.Id.Value));
				Submit(availableFilter);
				Submit(host.Q<Button>(LearningPanelView.PurchaseButtonPrefix + course.Id.Value));

				Assert.IsTrue(purchaseSubmitted);
				Assert.AreEqual(course.Id, submittedCourseId);
				Assert.AreEqual(CoursePurchaseResult.Purchased, state.Courses.Purchase(
					course.Id,
					state.Character.Wallet,
					out long moneyDeltaMinor));
				Assert.AreEqual(-course.CostMinor, moneyDeltaMinor);
				state.Courses.ConsumeStudyMinutes(course.Id, course.DurationMinutes - course.BlockMinutes);
				panel.Display(query.GetProjection());
				Submit(purchasedFilter);

				Assert.AreEqual(
					FormatDuration(localization, course.DurationMinutes - course.BlockMinutes) + " / " + FormatDuration(localization, course.DurationMinutes),
					host.Q<Label>(LearningPanelView.CourseCardPrefix + course.Id.Value + "-duration").text);
				Button studyButton = host.Q<Button>(LearningPanelView.StudyButtonPrefix + course.Id.Value);
				Assert.IsTrue(studyButton.enabledSelf);
				Submit(studyButton);

				Assert.IsTrue(studySubmitted);
				Assert.AreEqual(course.Id, submittedCourseId);
			}

			host.RemoveFromHierarchy();
		}

		[UnityTest]
		public IEnumerator LearningPanel_InsufficientFundsAndCompletedCourseDisableActions()
		{
			yield return OpenMain();

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing learning data");
			ClassicCatalog catalog = catalogProvider.Catalog;
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			VisualElement host = new VisualElement();
			host.name = "learning-test-host";
			SessionShellScreen shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			root.Q<VisualElement>(SessionShellView.TabPagePrefix + "career").Add(host);

			using (LearningPanelView panel = new LearningPanelView(host, localization))
			{
				CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
				GameState poorState = CreateState(catalog, 0);
				LearningProjectionQueryService poorQuery = new LearningProjectionQueryService(
					poorState,
					catalog.Education,
					catalog.Courses,
					catalog.Ranks);
				int purchaseCount = 0;
				panel.PurchaseSubmitted += id => purchaseCount++;
				panel.Display(poorQuery.GetProjection());
				Button availableFilter = host.Q<Button>(LearningPanelView.AvailableFilterName);
				Submit(availableFilter);
				Button purchaseButton = host.Q<Button>(LearningPanelView.PurchaseButtonPrefix + course.Id.Value);

				Assert.IsFalse(purchaseButton.enabledSelf);
				Assert.AreEqual("Not enough money", purchaseButton.text);
				Submit(purchaseButton);
				Assert.AreEqual(0, purchaseCount);

				GameState completedState = CreateState(catalog, 200000);
				Assert.AreEqual(CoursePurchaseResult.Purchased, completedState.Courses.Purchase(
					course.Id,
					completedState.Character.Wallet,
					out long moneyDeltaMinor));
				Assert.AreEqual(-course.CostMinor, moneyDeltaMinor);
				completedState.Courses.ConsumeStudyMinutes(course.Id, course.DurationMinutes);
				completedState.Career.RecordCourseCompletion(course.Id);
				LearningProjectionQueryService completedQuery = new LearningProjectionQueryService(
					completedState,
					catalog.Education,
					catalog.Courses,
					catalog.Ranks);
				panel.Display(completedQuery.GetProjection());
				Submit(host.Q<Button>(LearningPanelView.PurchasedFilterName));

				Button studyButton = host.Q<Button>(LearningPanelView.StudyButtonPrefix + course.Id.Value);
				Assert.IsFalse(studyButton.enabledSelf);
				Assert.AreEqual(localization.Get("learning.course.action.completed"), studyButton.text);
			}

			host.RemoveFromHierarchy();
		}

		private static string FormatDuration(ILocalizationService localization, int minutes)
		{
			return localization.Get("room.duration.hours", minutes / GameCalendar.MinutesPerHour);
		}
	}
}