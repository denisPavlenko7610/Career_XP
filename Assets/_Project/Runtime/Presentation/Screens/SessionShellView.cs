using System;
using System.Collections.Generic;
using RD.Localization;
using RD.Notifications;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class SessionShellView : IDisposable
	{
		private const float TabletBreakpoint = 560f;

		public const string MoneyName = "shell-money";
		public const string TimeName = "shell-time";
		public const string TabButtonPrefix = "shell-tab-";
		public const string TabPagePrefix = "shell-page-";
		public const string TabTitlePrefix = "shell-title-";
		public const string SelectedTabClass = "shell-tab--selected";
		public const string ActionCardsName = "shell-action-cards";
		public const string RoomButtonName = "shell-room";
		private const int MaximumInlineMoneyLength = 11;
		public const string PromotionSceneName = "promotion-scene";
		public const string PromotionSceneTitleName = "promotion-scene-title";
		public const string PromotionSceneContinueName = "promotion-scene-continue";
		public const string RoomClass = "shell-root--room";

		private readonly ILocalizationService _localization;
		private readonly GameSessionProjectionQueryService _projectionQuery;
		private readonly SessionShellPanels _panels;
		private readonly SessionShellNavigation _navigation;
		private readonly VisualElement _layoutRoot;
		private readonly Label _money;
		private readonly VisualElement _header;
		private readonly Label _time;
		private readonly Button _roomButton;
		private readonly VisualElement _goal;
		private readonly Label _nextRank;
		private readonly ProgressBar _rankXp;
		private readonly VisualElement _notificationContainer;
		private readonly NotificationView _notificationView;
		private readonly ConfirmationDialogView _promotionScene;
		private GameSessionProjection _projection;
		private Guid _displayedSessionId;
		private bool _hasProjection;
		private long _nextPriceMinor = long.MaxValue;
		private bool _disposed;

		public SessionShellView(
			VisualElement root,
			ILocalizationService localization,
			IScreenNavigatorFactory navigatorFactory,
			GameSessionProjectionQueryService projectionQuery
		)
			: this(root, localization, navigatorFactory, projectionQuery, null, null, null)
		{
		}

		public SessionShellView(
			VisualElement root,
			ILocalizationService localization,
			IScreenNavigatorFactory navigatorFactory,
			GameSessionProjectionQueryService projectionQuery,
			NotificationCenter notificationCenter,
			NotificationAssets notificationAssets,
			VisualTreeAsset notificationStack
		)
		{
			if (root == null)
			{
				throw new ArgumentNullException(nameof(root));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));

			if (navigatorFactory == null)
			{
				throw new ArgumentNullException(nameof(navigatorFactory));
			}

			_projectionQuery = projectionQuery ?? throw new ArgumentNullException(nameof(projectionQuery));
			_layoutRoot = SessionShellElements.RequireClass(root, "shell-root");

			if ((notificationCenter == null) != (notificationAssets == null)
				|| (notificationCenter == null) != (notificationStack == null))
			{
				throw new ArgumentException("Notification center, assets, and stack must be provided together");
			}

			_panels = new SessionShellPanels(root, _layoutRoot, localization);
			_panels.Profile.WorkRequested += OnProfileWorkRequested;
			_panels.Profile.StudyRequested += OnProfileStudyRequested;
			_panels.CareerWork.CourseRouteRequested += OnCourseRouteRequested;
			_panels.CareerWork.SolutionRouteRequested += OnSolutionRouteRequested;
			Commands = new SessionShellCommandView(_panels, RefreshProjection);
			_promotionScene = new ConfirmationDialogView(
				_layoutRoot, localization, PromotionSceneName, PromotionSceneTitleName, "promotion-scene-details",
				PromotionSceneContinueName, null, confirmLabelKey: "menu.continue", singleAction: true);
			_promotionScene.SetPicture("promotion");
			_goal = new VisualElement();
			_goal.AddToClassList("shell-goal");
			_nextRank = new Label();
			_nextRank.AddToClassList("shell-goal-title");
			_rankXp = new ProgressBar();
			_rankXp.AddToClassList("shell-goal-progress");
			_goal.Add(_nextRank);
			_goal.Add(_rankXp);
			SessionShellElements.Require<VisualElement>(
				_panels.ProfileScroll,
				ProfilePanelView.CareerSectionName + SharedUiComponents.SectionContentSuffix).Add(_goal);
			_money = SessionShellElements.Require<Label>(root, MoneyName);
			_time = SessionShellElements.Require<Label>(root, TimeName);
			_money.AddToClassList("shell-money");
			_time.AddToClassList("shell-time");
			_roomButton = new Button(ShowRoom);
			_roomButton.name = RoomButtonName;
			_roomButton.AddToClassList("shell-room-button");
			_header = SessionShellElements.RequireClass(root, "shell-header");
			_header.Insert(0, _roomButton);
			_panels.Room.MenuRequested += OnRoomMenuRequested;
			_panels.Room.CityRequested += OnRoomCityRequested;
			_panels.Room.ProfileRequested += OnRoomProfileRequested;
			_panels.Room.StudyRequested += OnRoomStudyRequested;
			_panels.Room.TournamentRequested += OnRoomTournamentRequested;
			_panels.Room.PcRequested += OnRoomPcRequested;
			VisualElement navigationBar = SessionShellElements.RequireClass(root, "shell-navigation");
			_layoutRoot.Insert(_layoutRoot.hierarchy.IndexOf(navigationBar) + 1, _panels.Room.Root);
			HideRoom();
			_navigation = new SessionShellNavigation(root, _panels.CareerScroll, localization, navigatorFactory);
			_navigation.TabOpening += HideRoom;
			_navigation.CareerLeft += _panels.Tournament.CancelUnsubmittedAttempt;
			_navigation.CourseReached += OnCourseReached;
			_navigation.QueuedBackReady += OnQueuedBackReady;
			_localization.LocaleChanged += OnLocaleChanged;
			_layoutRoot.RegisterCallback<GeometryChangedEvent>(OnLayoutRootGeometryChanged);
			ApplyResponsiveLayout(_layoutRoot.resolvedStyle.width);
			RefreshLocalizedText();
			_navigation.ShowRoot();

			if (notificationCenter != null)
			{
				TemplateContainer notificationContainer = notificationStack.Instantiate();
				VisualElement notificationRoot = notificationContainer.Q<VisualElement>("notifications");

				if (notificationRoot == null)
				{
					throw new InvalidOperationException("Notification stack is missing its notifications root");
				}

				root.Add(notificationContainer);
				_notificationContainer = notificationContainer;
				_notificationView = new NotificationView(
					notificationCenter,
					notificationRoot,
					notificationAssets,
					NotificationAnchor.BottomCenter);
			}
		}

		public event Action<CareerWorkProjection> CareerDisplayed;

		public event Action MenuRequested;

		public SessionShellCommandView Commands { get; }

		public int TabCount
		{
			get { return SessionShellNavigation.TabCount; }
		}

		public string CurrentTabId
		{
			get { return _navigation.CurrentRouteId; }
		}

		public bool IsRoomVisible { get; private set; }

		public string CurrentEra
		{
			get { return _panels.Room.Era; }
		}

		public void ShowRoom()
		{
			if (_disposed || !_hasProjection)
			{
				return;
			}

			IsRoomVisible = true;
			_panels.Room.ShowHome();
			_panels.Room.Root.style.display = DisplayStyle.Flex;
			_layoutRoot.AddToClassList(RoomClass);
		}

		public void ShowPromotionScene(ContentId rankId)
		{
			CareerWorkProjection career = _projection?.CareerWork;
			if (_disposed || career == null || career.CurrentRank.Id != rankId)
			{
				return;
			}

			CareerRankProjection rank = career.CurrentRank;
			int unlockedJobs = 0;
			foreach (CareerGigProjection gig in career.Gigs)
			{
				if (gig.RequiredRankId == rankId)
				{
					unlockedJobs++;
				}
			}

			string pay = RoomText.FormatMoney(rank.PayMinorPerHour, RoomText.GetCulture(_localization.CurrentLocale));
			switch (rank.Rank)
			{
				case RoomLookBuilder.PosterRank:
					_promotionScene.Show(rank.NameKey, "room.promotion.poster", null, null, pay, unlockedJobs);
					break;

				case RoomLookBuilder.NeonSignRank:
					_promotionScene.Show(rank.NameKey, "room.promotion.neon", null, null, pay, unlockedJobs);
					break;

				default:
					_promotionScene.Show(rank.NameKey, "room.promotion.details", null, null, pay, unlockedJobs);
					break;
			}
		}

		public bool TryNavigateBack()
		{
			if (_disposed)
			{
				return true;
			}

			if (_promotionScene.IsOpen)
			{
				_promotionScene.Cancel();

				return true;
			}

			if (IsRoomVisible)
			{
				return _panels.Room.GoBack();
			}

			if (_navigation.TryNavigateBack())
			{
				return true;
			}

			ShowRoom();

			if (CurrentTabId != SessionShellNavigation.RootRouteId)
			{
				_navigation.ShowRoot();

				return true;
			}

			return IsRoomVisible;
		}

		public void RefreshProjection()
		{
			if (_disposed)
			{
				return;
			}

			if (!_projectionQuery.TryGetProjection(out GameSessionProjection projection))
			{
				ClearProjection();

				return;
			}

			DisplayProjection(projection);
		}

		public void ShowBalance(long moneyMinor)
		{
			if (_disposed || !_hasProjection)
			{
				return;
			}

			if (moneyMinor >= _nextPriceMinor)
			{
				RefreshProjection();

				return;
			}

			ShowMoney(moneyMinor);
			_panels.ShowBalance(moneyMinor);
		}

		public void SetRoomPose(RoomPose pose)
		{
			_panels.Room.SetPose(pose);
		}

		public void SetMotionEnabled(bool enabled)
		{
			_panels.Room.SetMotionEnabled(enabled);
		}

		private void ShowMoney(long moneyMinor)
		{
			string amount = _panels.Profile.FormatMoney(moneyMinor);
			_money.text = _localization.Get("shell.header.money.value", amount);
			_header.EnableInClassList("shell-header--long-balance", amount.Length > MaximumInlineMoneyLength);
		}

		public void SetSafeArea(RectOffset insets)
		{
			_layoutRoot.style.paddingLeft = insets.left;
			_layoutRoot.style.paddingRight = insets.right;
			_layoutRoot.style.paddingTop = insets.top;
			_layoutRoot.style.paddingBottom = insets.bottom;
			_panels.Room.SetSafeArea(insets);
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_localization.LocaleChanged -= OnLocaleChanged;
			_layoutRoot.UnregisterCallback<GeometryChangedEvent>(OnLayoutRootGeometryChanged);
			_panels.Profile.WorkRequested -= OnProfileWorkRequested;
			_panels.Profile.StudyRequested -= OnProfileStudyRequested;
			_panels.CareerWork.CourseRouteRequested -= OnCourseRouteRequested;
			_panels.CareerWork.SolutionRouteRequested -= OnSolutionRouteRequested;
			_promotionScene.Dispose();
			Commands.Dispose();
			_panels.Dispose();
			_notificationView?.Dispose();
			_notificationContainer?.RemoveFromHierarchy();
			CareerDisplayed = null;
			MenuRequested = null;
			_navigation.Dispose();
		}

		private void OnLayoutRootGeometryChanged(GeometryChangedEvent change)
		{
			ApplyResponsiveLayout(_layoutRoot.resolvedStyle.width);
		}

		private void ApplyResponsiveLayout(float width)
		{
			if (float.IsNaN(width) || width <= 0f)
			{
				return;
			}

			_layoutRoot.EnableInClassList("shell-root--tablet", width >= TabletBreakpoint);
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			RefreshLocalizedText();
			_panels.SetLocale(change.CurrentLocale);

			if (_hasProjection)
			{
				DisplayProjection(_projection);
			}
			else
			{
				ClearProjection();
			}
		}

		private void RefreshLocalizedText()
		{
			_money.text = _localization.Get("shell.header.money");
			_time.text = _localization.Get("shell.header.time");
			_roomButton.text = _localization.Get("room.title");
			_panels.RefreshLocalizedText();
			_navigation.RefreshLocalizedText();
		}

		private void DisplayProjection(GameSessionProjection projection)
		{
			bool isNewSession = _displayedSessionId != projection.SessionId || !_hasProjection;

			if (_displayedSessionId != projection.SessionId)
			{
				_promotionScene.Dismiss();
				_panels.ResetPages();
				_displayedSessionId = projection.SessionId;
			}

			_projection = projection;
			_nextPriceMinor = NextPriceQuery.Find(projection);
			_hasProjection = true;
			_panels.Room.Display(projection);
			RoomEra.Apply(_layoutRoot, _panels.Room.Era);

			if (isNewSession)
			{
				ShowRoom();
			}

			DisplayProfile(projection.Snapshot, projection.CareerWork, projection.Actions);
			CareerDisplayed?.Invoke(projection.CareerWork);
			_panels.Display(projection);
		}

		private void DisplayProfile(
			GameSnapshot snapshot,
			CareerWorkProjection careerWork,
			IReadOnlyList<ActionQueryResult> actions)
		{
			string rankNameKey = careerWork == null ? null : careerWork.CurrentRank.NameKey;
			_panels.Profile.Display(snapshot, rankNameKey, actions);
			CareerRankProjection next = careerWork?.NextRank;
			_goal.style.display = next == null ? DisplayStyle.None : DisplayStyle.Flex;

			if (next != null)
			{
				_nextRank.text = _localization.Get("career.work.next-rank", _localization.Get(next.NameKey));
				_rankXp.highValue = Math.Max(1L, next.XpRequired);
				_rankXp.value = careerWork.CurrentXp;
				_rankXp.title = _localization.Get("shell.goal.xp", careerWork.CurrentXp, next.XpRequired);
			}

			ShowMoney(snapshot.MoneyMinor);

			long day = snapshot.TotalMinutes / GameCalendar.MinutesPerDay + 1;
			int minuteOfDay = (int)(snapshot.TotalMinutes % GameCalendar.MinutesPerDay);
			int hour = minuteOfDay / GameCalendar.MinutesPerHour;
			int minute = minuteOfDay % GameCalendar.MinutesPerHour;
			WorldProjection world = _projection.World;
			_time.text = world == null
				? _localization.Get("shell.header.time.value", day, hour, minute)
				: _localization.Get("room.time.year", world.Year, day, hour, minute);
		}

		private void ClearProjection()
		{
			_promotionScene.Dismiss();
			_projection = null;
			_hasProjection = false;
			HideRoom();
			RoomEra.Apply(_layoutRoot, null);
			_panels.Clear();
			_money.text = _localization.Get("shell.header.money");
			_time.text = _localization.Get("shell.header.time");
			CareerDisplayed?.Invoke(null);
		}

		private void HideRoom()
		{
			IsRoomVisible = false;
			_panels.Room.Root.style.display = DisplayStyle.None;
			_layoutRoot.RemoveFromClassList(RoomClass);
		}

		private void OnRoomMenuRequested()
		{
			MenuRequested?.Invoke();
		}

		private void OnRoomCityRequested()
		{
			_navigation.OpenTab(SessionShellNavigation.FinanceRouteId);
		}

		private void OnRoomProfileRequested()
		{
			_navigation.OpenTab(SessionShellNavigation.RootRouteId);
		}

		private void OnRoomStudyRequested()
		{
			_navigation.OpenTab(SessionShellNavigation.CareerRouteId);
		}

		private void OnRoomTournamentRequested()
		{
			_navigation.OpenCareerSection(TournamentPanelView.TournamentListName);
		}

		private void OnRoomPcRequested()
		{
			_navigation.OpenTab(SessionShellNavigation.PcRouteId);
		}

		private void OnProfileWorkRequested()
		{
			_navigation.OpenCareerSection(CareerWorkPanelView.NextRequirementsName);
		}

		private void OnProfileStudyRequested()
		{
			_navigation.OpenCareerSection(LearningPanelView.CourseListName);
		}

		private void OnCourseRouteRequested(ContentId courseId)
		{
			_navigation.OpenCourse(courseId);
		}

		private void OnSolutionRouteRequested(string routeId)
		{
			_navigation.OpenSolution(routeId);
		}

		private void OnCourseReached(ContentId courseId)
		{
			_panels.Learning.ScrollToCourse(courseId);
		}

		private void OnQueuedBackReady()
		{
			TryNavigateBack();
		}
	}
}
