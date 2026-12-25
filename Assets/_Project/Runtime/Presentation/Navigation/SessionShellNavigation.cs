using System;
using System.Collections.Generic;
using RD.Localization;
using RD.ScreenNavigation;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class SessionShellNavigation : IDisposable
	{
		public const string RootRouteId = "classic.profile";
		public const string FinanceRouteId = "classic.finance";
		public const string PcRouteId = "classic.pc";
		public const string SoftwareRouteId = "classic.software";
		public const string CareerRouteId = "classic.career";
		public const string CourseRouteId = "classic.career.courses";

		private static readonly TabDefinition[] TabDefinitions =
		{
			new TabDefinition(RootRouteId, "profile", "shell.tab.profile"),
			new TabDefinition(FinanceRouteId, "finance", "shell.tab.finance"),
			new TabDefinition(PcRouteId, "pc", "shell.tab.pc"),
			new TabDefinition(SoftwareRouteId, "software", "shell.tab.software"),
			new TabDefinition(CareerRouteId, "career", "shell.tab.career"),
			new TabDefinition("classic.life", "life", "shell.tab.life")
		};

		private readonly ILocalizationService _localization;
		private readonly ScrollView _careerScroll;
		private readonly ScreenNavigator _navigator;
		private readonly Button[] _tabButtons;
		private readonly Label[] _tabTitles;
		private readonly Action[] _tabHandlers;
		private bool _disposed;
		private bool _requestPending;
		private bool _careerSectionPending;
		private bool _backRequested;
		private Vector2 _courseReturnScrollOffset;
		private bool _hasCourseReturnScrollOffset;

		public SessionShellNavigation(
			VisualElement root,
			ScrollView careerScroll,
			ILocalizationService localization,
			IScreenNavigatorFactory navigatorFactory
		)
		{
			if (root == null)
			{
				throw new ArgumentNullException(nameof(root));
			}

			if (navigatorFactory == null)
			{
				throw new ArgumentNullException(nameof(navigatorFactory));
			}

			_careerScroll = careerScroll ?? throw new ArgumentNullException(nameof(careerScroll));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_tabButtons = new Button[TabDefinitions.Length];
			_tabTitles = new Label[TabDefinitions.Length];
			_tabHandlers = new Action[TabDefinitions.Length];
			IScreen[] screens = new IScreen[TabDefinitions.Length + 1];

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				TabDefinition definition = TabDefinitions[index];
				Button button = SessionShellElements.Require<Button>(root, SessionShellView.TabButtonPrefix + definition.ElementId);
				VisualElement page = SessionShellElements.Require<VisualElement>(root, SessionShellView.TabPagePrefix + definition.ElementId);
				button.AddToClassList("shell-tab--" + definition.ElementId);
				_tabButtons[index] = button;
				_tabTitles[index] = SessionShellElements.Require<Label>(root, SessionShellView.TabTitlePrefix + definition.ElementId);
				screens[index] = new TabContentScreen(definition.RouteId, page);
			}

			screens[TabDefinitions.Length] = new TabContentScreen(
				CourseRouteId,
				SessionShellElements.Require<VisualElement>(root, SessionShellView.TabPagePrefix + "career"));

			_navigator = navigatorFactory.Create(screens) ?? throw new InvalidOperationException("The screen navigator factory returned no navigator");
			_navigator.Changed += OnNavigationChanged;

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				string routeId = TabDefinitions[index].RouteId;
				Action handler = () => OpenTab(routeId);
				_tabHandlers[index] = handler;
				_tabButtons[index].clicked += handler;
			}
		}

		public event Action TabOpening;

		public event Action CareerLeft;

		public event Action<ContentId> CourseReached;

		public event Action QueuedBackReady;

		public static int TabCount
		{
			get { return TabDefinitions.Length; }
		}

		public string CurrentRouteId
		{
			get { return _navigator.CurrentScreenId; }
		}

		private bool IsBusy
		{
			get { return _requestPending || _navigator.IsTransitioning; }
		}

		public void OpenTab(string routeId)
		{
			if (!_disposed)
			{
				TabOpening?.Invoke();
				_ = NavigateRootAsync(routeId);
			}
		}

		public void ShowRoot()
		{
			_ = NavigateRootAsync(RootRouteId);
		}

		public void OpenSolution(string routeId)
		{
			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				if (TabDefinitions[index].RouteId == routeId)
				{
					_ = NavigateSubpageAsync(routeId);

					return;
				}
			}
		}

		public void OpenCourse(ContentId courseId)
		{
			if (_disposed || _requestPending)
			{
				return;
			}

			_courseReturnScrollOffset = _careerScroll.scrollOffset;
			_hasCourseReturnScrollOffset = true;
			_ = NavigateCourseAsync(courseId);
		}

		public void OpenCareerSection(string targetName)
		{
			_ = NavigateCareerSectionAsync(targetName);
		}

		public bool TryNavigateBack()
		{
			if (IsBusy)
			{
				if (!_backRequested)
				{
					_backRequested = true;
					_ = ProcessQueuedBackAsync();
				}

				return true;
			}

			if (_navigator.Depth > 1)
			{
				_ = PopToParentAsync();

				return true;
			}

			return false;
		}

		public void RefreshLocalizedText()
		{
			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				string label = _localization.Get(TabDefinitions[index].LocalizationKey);
				_tabButtons[index].text = label;
				_tabTitles[index].text = label;
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			TabOpening = null;
			CareerLeft = null;
			CourseReached = null;
			QueuedBackReady = null;
			_navigator.Changed -= OnNavigationChanged;

			for (int index = 0; index < _tabButtons.Length; index++)
			{
				_tabButtons[index].clicked -= _tabHandlers[index];
			}

			_navigator.Dispose();
		}

		private void OnNavigationChanged(ScreenNavigationChanged change)
		{
			bool isCareerRoute = change.CurrentScreenId == CareerRouteId || change.CurrentScreenId == CourseRouteId;

			if (!isCareerRoute)
			{
				CareerLeft?.Invoke();
			}

			if (change.Kind == ScreenNavigationChangeKind.Popped
				&& change.CurrentScreenId == CareerRouteId
				&& _hasCourseReturnScrollOffset)
			{
				_careerScroll.scrollOffset = _courseReturnScrollOffset;
				_hasCourseReturnScrollOffset = false;
			}
			else if (change.Kind == ScreenNavigationChangeKind.Cleared
				|| change.Kind == ScreenNavigationChangeKind.Replaced)
			{
				_hasCourseReturnScrollOffset = false;
			}

			string selectedRouteId = change.CurrentScreenId == CourseRouteId
				? CareerRouteId
				: change.CurrentScreenId;

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				_tabButtons[index].EnableInClassList(SessionShellView.SelectedTabClass, TabDefinitions[index].RouteId == selectedRouteId);
			}
		}

		private async Awaitable NavigateCareerSectionAsync(string targetName)
		{
			if (_disposed || _careerSectionPending)
			{
				return;
			}

			_careerSectionPending = true;

			try
			{
				await WaitUntilIdleAsync();

				if (_disposed)
				{
					return;
				}

				await NavigateRootAsync(CareerRouteId);
				await WaitUntilIdleAsync();

				if (_disposed)
				{
					return;
				}

				await Awaitable.NextFrameAsync();
				VisualElement target = _careerScroll.Q<VisualElement>(targetName);

				if (target != null)
				{
					_careerScroll.ScrollTo(target);
				}
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				_careerSectionPending = false;
			}
		}

		private async Awaitable NavigateCourseAsync(ContentId courseId)
		{
			await NavigateSubpageAsync(CourseRouteId);
			await WaitUntilIdleAsync();

			if (_disposed)
			{
				return;
			}

			if (_navigator.CurrentScreenId != CourseRouteId)
			{
				_hasCourseReturnScrollOffset = false;

				return;
			}

			await Awaitable.NextFrameAsync();
			CourseReached?.Invoke(courseId);
		}

		private async Awaitable NavigateRootAsync(string routeId)
		{
			if (_disposed || _requestPending)
			{
				return;
			}

			_hasCourseReturnScrollOffset = false;
			_requestPending = true;

			try
			{
				if (_navigator.Depth == 1 && _navigator.CurrentScreenId == routeId)
				{
					return;
				}

				if (_navigator.Depth > 1)
				{
					await _navigator.ClearAsync();
				}

				if (_navigator.Depth == 0)
				{
					await _navigator.PushAsync(routeId);
				}
				else
				{
					await _navigator.ReplaceAsync(routeId);
				}
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				_requestPending = false;
			}
		}

		private async Awaitable NavigateSubpageAsync(string routeId)
		{
			if (_disposed || _requestPending)
			{
				return;
			}

			IReadOnlyList<string> routeStack = _navigator.GetStack();

			for (int index = 0; index < routeStack.Count; index++)
			{
				if (routeStack[index] == routeId)
				{
					return;
				}
			}

			_requestPending = true;

			try
			{
				if (_navigator.Depth == 0)
				{
					await _navigator.PushAsync(RootRouteId);
				}

				await _navigator.PushAsync(routeId);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				_requestPending = false;
			}
		}

		private async Awaitable PopToParentAsync()
		{
			if (_disposed || _requestPending)
			{
				return;
			}

			_requestPending = true;

			try
			{
				await _navigator.PopAsync();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				_requestPending = false;
			}
		}

		private async Awaitable ProcessQueuedBackAsync()
		{
			await WaitUntilIdleAsync();
			_backRequested = false;

			if (!_disposed)
			{
				QueuedBackReady?.Invoke();
			}
		}

		private async Awaitable WaitUntilIdleAsync()
		{
			while (!_disposed && IsBusy)
			{
				await Awaitable.NextFrameAsync();
			}
		}

		private readonly struct TabDefinition
		{
			public TabDefinition(string routeId, string elementId, string localizationKey)
			{
				RouteId = routeId;
				ElementId = elementId;
				LocalizationKey = localizationKey;
			}

			public string RouteId { get; }
			public string ElementId { get; }
			public string LocalizationKey { get; }
		}

		private sealed class TabContentScreen : IScreen
		{
			private readonly VisualElement _element;

			public TabContentScreen(string id, VisualElement element)
			{
				Id = id;
				_element = element;
			}

			public string Id { get; }

			public bool IsVisible { get; private set; }

			public async Awaitable ShowAsync(object arguments = null)
			{
				_element.style.display = DisplayStyle.Flex;
				_element.style.visibility = Visibility.Visible;
				_element.style.position = Position.Relative;
				IsVisible = true;
				await Awaitable.NextFrameAsync();
			}

			public async Awaitable HideAsync()
			{
				_element.style.visibility = Visibility.Hidden;
				_element.style.position = Position.Absolute;
				_element.style.left = 0f;
				_element.style.top = 0f;
				_element.style.right = 0f;
				_element.style.bottom = 0f;
				IsVisible = false;
				await Awaitable.NextFrameAsync();
			}
		}
	}
}
