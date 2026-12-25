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
	public sealed class SessionShellNavigationSceneTests
	{
		[UnityTest]
		public IEnumerator MainShell_Loaded_ShowsLocalizedHeaderAndSixTabs()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;

			Assert.AreEqual(6, shell.View.TabCount);
			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			Assert.AreEqual("—", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("—", root.Q<Label>(SessionShellView.TimeName).text);
			Assert.AreEqual("Profile", root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").text);
			Assert.IsTrue(root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").ClassListContains(SessionShellView.SelectedTabClass));

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("uk");
			yield return null;

			Assert.AreEqual("—", root.Q<Label>(SessionShellView.MoneyName).text);
			Assert.AreEqual("Профіль", root.Q<Button>(SessionShellView.TabButtonPrefix + "profile").text);

			yield return localization.SetLocaleAsync("ru");
			yield return null;

			Assert.AreEqual("—", root.Q<Label>(SessionShellView.MoneyName).text);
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
		public IEnumerator SessionShell_RouteStatePersistsWithinSessionAndResetsForNewSession()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before route state is tested");
			GameSession session = scope.Container.Resolve<GameSession>();
			session.ReplaceState(new GameSessionState(CreateProfileState(80, 85), 17, 1));
			Guid firstSessionId = session.SessionId;
			shell.Menu.Hide();

			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement layoutRoot = root.Q<VisualElement>(className: "shell-root");
			layoutRoot.style.flexShrink = 0f;
			layoutRoot.style.width = 390f;
			layoutRoot.style.height = 844f;
			ScrollView financeScroll = root.Q<ScrollView>("shell-finance-scroll");
			ScrollView careerScroll = root.Q<ScrollView>("shell-career-scroll");
			VisualElement financeContent = new VisualElement();
			financeContent.style.height = 1600f;
			financeContent.style.flexShrink = 0f;
			financeScroll.Add(financeContent);
			VisualElement careerContent = new VisualElement();
			careerContent.style.height = 1600f;
			careerContent.style.flexShrink = 0f;
			careerScroll.Add(careerContent);
			yield return null;
			yield return null;

			Button careerTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "career");
			Submit(careerTab);
			yield return null;
			yield return null;

			Button careerFilter = root.Q<Button>(CareerWorkPanelView.FilterName);
			string defaultCareerFilterLabel = careerFilter.text;
			Submit(careerFilter);
			string selectedCareerFilterLabel = careerFilter.text;
			Assert.AreNotEqual(defaultCareerFilterLabel, selectedCareerFilterLabel);
			Button purchasedFilter = root.Q<Button>(LearningPanelView.PurchasedFilterName);
			Button availableFilter = root.Q<Button>(LearningPanelView.AvailableFilterName);
			Submit(purchasedFilter);
			Assert.IsTrue(purchasedFilter.ClassListContains("learning-filter--selected"));
			Assert.IsFalse(availableFilter.ClassListContains("learning-filter--selected"));
			Assert.Greater(careerScroll.verticalScroller.highValue, 120f);
			careerScroll.scrollOffset = new Vector2(0f, 120f);
			yield return null;

			float careerScrollOffset = careerScroll.scrollOffset.y;
			Assert.AreEqual(120f, careerScrollOffset, 1f);
			Button financeTab = root.Q<Button>(SessionShellView.TabButtonPrefix + "finance");
			Submit(financeTab);
			yield return null;
			yield return null;
			Assert.Greater(financeScroll.verticalScroller.highValue, 160f);
			financeScroll.scrollOffset = new Vector2(0f, 160f);
			yield return null;

			float financeScrollOffset = financeScroll.scrollOffset.y;
			Assert.AreEqual(160f, financeScrollOffset, 1f);
			shell.View.RefreshProjection();
			yield return null;
			Assert.AreEqual(financeScrollOffset, financeScroll.scrollOffset.y, 1f);
			Assert.AreEqual(careerScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(selectedCareerFilterLabel, careerFilter.text);
			Assert.IsTrue(purchasedFilter.ClassListContains("learning-filter--selected"));
			Submit(careerTab);
			yield return null;
			yield return null;
			Assert.AreEqual(careerScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(selectedCareerFilterLabel, careerFilter.text);
			Assert.IsTrue(purchasedFilter.ClassListContains("learning-filter--selected"));
			Submit(financeTab);
			yield return null;
			yield return null;
			Assert.AreEqual(financeScrollOffset, financeScroll.scrollOffset.y, 1f);

			session.ReplaceState(new GameSessionState(CreateProfileState(70, 75), 17, 1));
			Assert.AreNotEqual(firstSessionId, session.SessionId);
			yield return null;
			yield return null;

			Assert.AreEqual(0f, financeScroll.scrollOffset.y, 1f);
			Assert.AreEqual(0f, careerScroll.scrollOffset.y, 1f);
			Assert.AreEqual(defaultCareerFilterLabel, careerFilter.text);
			Assert.IsTrue(availableFilter.ClassListContains("learning-filter--selected"));
			Assert.IsFalse(purchasedFilter.ClassListContains("learning-filter--selected"));
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "profile"));
			yield return null;
			yield return null;
			Assert.IsTrue(shell.View.TryNavigateBack(), "Back from the profile returns to the room");
			Assert.IsTrue(shell.View.IsRoomVisible);
			Assert.IsFalse(shell.View.TryNavigateBack());
			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			Assert.AreEqual(session.SessionId, scope.Container.Resolve<GameSession>().SessionId);
		}

		[UnityTest]
		public IEnumerator SessionShell_BackReturnsToProfileThenMenuWithoutCyclingOrChangingState()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, 12345L);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.Menu.Hide();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + "finance"));
			yield return null;
			yield return null;

			long startingMinute = state.Clock.TotalMinutes;
			long startingMoney = state.Character.MoneyMinor;
			PressNavigationCancel(root);
			yield return null;
			yield return null;

			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			Assert.IsFalse(shell.Menu.IsVisible);

			PressKey(root, '\0', KeyCode.Escape);
			yield return null;
			yield return null;

			Assert.IsTrue(shell.Menu.IsVisible);
			Assert.AreEqual("classic.profile", shell.View.CurrentTabId);
			shell.Menu.ShowSettings();
			PressNavigationCancel(root);
			yield return null;

			Assert.IsTrue(shell.Menu.IsVisible);
			Assert.IsFalse(shell.Menu.IsSettingsVisible);
			PressNavigationCancel(root);
			yield return null;

			Assert.IsTrue(shell.Menu.IsVisible, "Back at the main-menu boundary must not cycle to the session shell");
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
		}

		[UnityTest]
		public IEnumerator Header_ShowsFullBalanceAndKeepsSnapshotValuesAcrossNavigation()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before projecting the header values");
			GameSession session = scope.Container.Resolve<GameSession>();
			GameState state = CreateProfileState(80, 85, moneyMinor: 123456789012345L);
			session.ReplaceState(new GameSessionState(state, 17, 1));
			shell.View.RefreshProjection();
			VisualElement root = shell.GetComponent<UIDocument>().rootVisualElement;
			Submit(root.Q<Button>(RoomGoalView.HeaderName));
			VisualElement layoutRoot = root.Q<VisualElement>(className: "shell-root");
			VisualElement header = root.Q<VisualElement>(className: "shell-header");
			Label money = root.Q<Label>(SessionShellView.MoneyName);
			Label time = root.Q<Label>(SessionShellView.TimeName);
			Label profileMoney = root.Q<Label>(ProfilePanelView.MoneyName);
			layoutRoot.style.flexGrow = 0f;
			layoutRoot.style.width = 320f;
			layoutRoot.style.height = 844f;

			yield return null;
			yield return null;

			string fullAmount = "$1,234,567,890,123.45";
			string fullHeaderBalance = fullAmount;
			string fullProfileBalance = "Balance: " + fullAmount;
			Assert.AreEqual(320f, layoutRoot.resolvedStyle.width, 1f);
			Assert.AreEqual(fullHeaderBalance, money.text);
			Assert.AreEqual(fullProfileBalance, profileMoney.text);
			Assert.AreEqual(WhiteSpace.Normal, money.resolvedStyle.whiteSpace);
			Assert.Greater(money.resolvedStyle.height, time.resolvedStyle.height, "A long balance must wrap instead of being clipped");
			Assert.GreaterOrEqual(money.worldBound.xMin, header.worldBound.xMin - 1f);
			Assert.LessOrEqual(money.worldBound.xMax, header.worldBound.xMax + 1f);
			Assert.LessOrEqual(time.worldBound.xMax, header.worldBound.xMax + 1f);

			string expectedTime = time.text;
			long startingMinute = session.State.Clock.TotalMinutes;
			string[] tabIds = { "finance", "pc", "software", "career", "life", "profile" };

			for (int index = 0; index < tabIds.Length; index++)
			{
				Submit(root.Q<Button>(SessionShellView.TabButtonPrefix + tabIds[index]));
				yield return null;
				yield return null;

				Assert.AreEqual(expectedTime, time.text);
				Assert.AreEqual(startingMinute, session.State.Clock.TotalMinutes);
				Assert.AreEqual(fullHeaderBalance, money.text);
				Assert.AreEqual(fullProfileBalance, profileMoney.text);
			}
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
			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			GameSession session = scope.Container.Resolve<GameSession>();
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();
			Task catalogLoad = catalogProvider.LoadAsync();
			yield return new WaitUntil(() => catalogLoad.IsCompleted);
			Assert.IsTrue(catalogProvider.IsLoaded, "The context panel requires a loaded catalog");

			GameState gameState = CreateProfileState(80, 85, 12345L);
			session.ReplaceState(new GameSessionState(gameState, 17, 1));
			shell.View.RefreshProjection();
			Guid startingSessionId = session.SessionId;
			long startingMinute = gameState.Clock.TotalMinutes;
			long startingMoney = gameState.Character.MoneyMinor;
			ScrollView careerScroll = documentRoot.Q<ScrollView>("shell-career-scroll");
			layoutRoot.style.flexShrink = 0f;
			object retainedPageState = new object();
			careerPage.userData = retainedPageState;
			Submit(careerTab);
			yield return null;
			yield return null;
			yield return null;

			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			VisualElement longContent = new VisualElement();
			longContent.style.height = 2400f;
			longContent.style.flexShrink = 0f;
			careerScroll.Add(longContent);
			yield return null;
			yield return null;

			Assert.Greater(careerScroll.verticalScroller.highValue, 180f);
			careerScroll.scrollOffset = new Vector2(0f, 180f);
			yield return null;
			float retainedScrollOffset = careerScroll.scrollOffset.y;
			Assert.AreEqual(180f, retainedScrollOffset, 1f);

			foreach (float width in new[] { 559f, 560f, 800f, 390f })
			{
				yield return SetLayoutWidth(layoutRoot, width);

				Assert.AreEqual(width >= 560f, layoutRoot.ClassListContains("shell-root--tablet"), $"Width {width}");
				Assert.AreSame(layoutRoot, navigation.parent);
				Assert.Less(layoutRoot.hierarchy.IndexOf(body), layoutRoot.hierarchy.IndexOf(navigation));
				Assert.AreEqual(FlexDirection.Row, navigation.resolvedStyle.flexDirection);
				Assert.AreEqual(FlexDirection.Column, body.resolvedStyle.flexDirection);
				Assert.AreEqual("classic.career", shell.View.CurrentTabId);
				Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
				Assert.AreSame(retainedPageState, careerPage.userData);
				Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);
			}

			Assert.IsNotNull(documentRoot.Q("profile-panel").Q(ProfilePanelView.NeedsSectionName));
			Assert.IsNotNull(documentRoot.Q("profile-panel").Q<Button>(ProfilePanelView.QuickWorkButtonName));
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.Less(layoutRoot.hierarchy.IndexOf(body), layoutRoot.hierarchy.IndexOf(navigation));
			Assert.AreEqual("classic.career", shell.View.CurrentTabId);
			Assert.AreEqual(DisplayStyle.Flex, careerPage.resolvedStyle.display);
			Assert.AreSame(retainedPageState, careerPage.userData);
			Assert.AreEqual(retainedScrollOffset, careerScroll.scrollOffset.y, 1f);
			Assert.AreSame(scope, Object.FindObjectsByType<SessionLifetimeScope>()[0]);
			Assert.AreSame(session, scope.Container.Resolve<GameSession>());
			Assert.AreSame(gameState, session.State);
			Assert.AreEqual(startingSessionId, session.SessionId);
			Assert.AreEqual(startingMinute, session.State.Clock.TotalMinutes);
			Assert.AreEqual(startingMoney, session.State.Character.MoneyMinor);
		}

		[UnityTest]
		public IEnumerator SessionShell_MobileViewport_KeepsChromeVisibleDuringPageScroll()
		{
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			VisualElement documentRoot = shell.GetComponent<UIDocument>().rootVisualElement;
			VisualElement layoutRoot = documentRoot.Q<VisualElement>(className: "shell-root");
			VisualElement header = documentRoot.Q<VisualElement>(className: "shell-header");
			VisualElement navigation = documentRoot.Q<VisualElement>(className: "shell-navigation");
			VisualElement body = documentRoot.Q<VisualElement>(className: "shell-body");
			ScrollView careerScroll = documentRoot.Q<ScrollView>("shell-career-scroll");
			string[] tabIds = { "profile", "finance", "pc", "software", "career", "life" };
			layoutRoot.style.flexGrow = 0f;
			layoutRoot.style.width = 390f;
			layoutRoot.style.flexShrink = 0f;
			layoutRoot.style.height = 844f;

			yield return null;
			yield return null;

			Assert.AreEqual(390f, layoutRoot.resolvedStyle.width, 1f);
			Assert.AreEqual(844f, layoutRoot.resolvedStyle.height, 1f);
			Assert.IsFalse(layoutRoot.ClassListContains("shell-root--tablet"));
			Assert.AreEqual(6, shell.View.TabCount);
			Assert.AreSame(layoutRoot, header.parent);
			Assert.AreSame(layoutRoot, navigation.parent);
			Assert.LessOrEqual(header.worldBound.yMax, body.worldBound.yMin + 1f);
			Assert.LessOrEqual(body.worldBound.yMax, navigation.worldBound.yMin + 1f);

			for (int index = 0; index < tabIds.Length; index++)
			{
				Button tab = documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + tabIds[index]);

				Assert.IsNotNull(tab);
				Assert.AreSame(navigation, tab.parent);
				Assert.GreaterOrEqual(
					tab.worldBound.width,
					48f,
					$"Tab {tab.name} is {tab.worldBound.width} wide with flex grow {tab.resolvedStyle.flexGrow}; navigation is {navigation.worldBound.width} wide and {navigation.resolvedStyle.flexDirection}, shell is {layoutRoot.worldBound.width} wide");
				Assert.GreaterOrEqual(tab.worldBound.xMin, navigation.worldBound.xMin - 1f);
				Assert.LessOrEqual(tab.worldBound.xMax, navigation.worldBound.xMax + 1f);
			}

			Submit(documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + "career"));
			yield return null;
			yield return null;

			VisualElement longContent = new VisualElement();
			longContent.style.height = 1200f;
			longContent.style.flexShrink = 0f;
			careerScroll.Add(longContent);
			yield return null;
			yield return null;

			Assert.Greater(careerScroll.verticalScroller.highValue, 0f);
			Rect headerBounds = header.worldBound;
			Rect navigationBounds = navigation.worldBound;
			careerScroll.scrollOffset = new Vector2(0f, careerScroll.verticalScroller.highValue);
			yield return null;
			yield return null;

			Assert.Greater(careerScroll.scrollOffset.y, 0f);
			Assert.AreEqual(headerBounds.y, header.worldBound.y, 1f);
			Assert.AreEqual(navigationBounds.y, navigation.worldBound.y, 1f);
			Assert.AreEqual(6, shell.View.TabCount);

			yield return SetLayoutWidth(layoutRoot, 320f);

			Assert.AreEqual(320f, layoutRoot.resolvedStyle.width, 1f);
			Assert.IsFalse(layoutRoot.ClassListContains("shell-root--tablet"));

			for (int index = 0; index < tabIds.Length; index++)
			{
				Button tab = documentRoot.Q<Button>(SessionShellView.TabButtonPrefix + tabIds[index]);

				Assert.GreaterOrEqual(
					tab.worldBound.width,
					48f,
					$"Tab {tab.name} is {tab.worldBound.width} wide at a 320-unit viewport");
				Assert.GreaterOrEqual(tab.worldBound.xMin, navigation.worldBound.xMin - 1f);
				Assert.LessOrEqual(tab.worldBound.xMax, navigation.worldBound.xMax + 1f);
			}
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
