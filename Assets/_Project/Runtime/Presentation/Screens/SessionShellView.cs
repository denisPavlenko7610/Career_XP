using System;
using System.Collections.Generic;
using RD.Localization;
using RD.Notifications;
using RD.ScreenNavigation;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class SessionShellView : IDisposable
	{
		private const string RootRouteId = "classic.profile";
		private const string CareerRouteId = "classic.career";
		private const string CourseRouteId = "classic.career.courses";
		private const float CompactBreakpoint = 720f;
		private const float WideBreakpoint = 1100f;

		public const string MoneyName = "shell-money";
		public const string RankSummaryName = "shell-rank";
		public const string TimeName = "shell-time";
		public const string TabButtonPrefix = "shell-tab-";
		public const string TabPagePrefix = "shell-page-";
		public const string TabTitlePrefix = "shell-title-";
		public const string SelectedTabClass = "shell-tab--selected";
		public const string ActionCardsName = "shell-action-cards";
		public const string RoomButtonName = "shell-room";
		public const string RoomClass = "shell-root--room";

		private static readonly TabDefinition[] TabDefinitions =
		{
			new TabDefinition("classic.profile", "profile", "shell.tab.profile"),
			new TabDefinition("classic.finance", "finance", "shell.tab.finance"),
			new TabDefinition("classic.pc", "pc", "shell.tab.pc"),
			new TabDefinition("classic.software", "software", "shell.tab.software"),
			new TabDefinition("classic.career", "career", "shell.tab.career"),
			new TabDefinition("classic.life", "life", "shell.tab.life")
		};

		private readonly ILocalizationService _localization;
		private readonly ScreenNavigator _navigator;
		private readonly Button[] _tabButtons;
		private readonly Label[] _tabTitles;
		private readonly Action[] _tabHandlers;
		private readonly Label _money;
		private readonly Label _time;
		private readonly GameSessionProjectionQueryService _projectionQuery;
		private readonly ProfilePanelView _profilePanel;
		private readonly PcEquipmentPanelView _pcEquipmentPanel;
		private readonly SoftwarePanelView _softwarePanel;
		private readonly CareerWorkPanelView _careerWorkPanel;
		private readonly LearningPanelView _learningPanel;
		private readonly TournamentPanelView _tournamentPanel;
		private readonly LifeRecoveryPanelView _lifeRecoveryPanel;
		private readonly RoomView _room;
		private readonly Button _roomButton;
		private readonly FinanceHubView _financeHub;
		private readonly BankSummaryPanelView _bankSummaryPanel;
		private readonly BusinessPanelView _businessPanel;
		private readonly PropertyPanelView _propertyPanel;
		private readonly FinancialJournalPanelView _financialJournalPanel;
		private readonly VisualElement _actionCardsRoot;
		private readonly ScrollView _careerScroll;
		private readonly Dictionary<string, ActionCardView> _actionCards = new Dictionary<string, ActionCardView>();
		private readonly ScrollView[] _pageScrollViews;
		private readonly VisualElement _layoutRoot;
		private readonly VisualElement _body;
		private readonly VisualElement _navigation;
		private readonly VisualElement _pages;
		private readonly VisualElement _header;
		private readonly Label _rankSummary;
		private readonly VisualElement _goal;
		private readonly Label _nextRank;
		private readonly ProgressBar _rankXp;
		private readonly VisualElement _profileContent;
		private readonly VisualElement _needs;
		private readonly VisualElement _quickActions;
		private readonly VisualElement _notificationContainer;
		private readonly NotificationView _notificationView;
		private ResponsiveLayout _responsiveLayout;
		private GameSessionProjection _projection;
		private Guid _displayedSessionId;
		private bool _hasProjection;
		private bool _disposed;
		private bool _navigationRequestPending;
		private bool _profileNavigationPending;
		private bool _backRequested;
		private Vector2 _courseReturnScrollOffset;
		private bool _hasCourseReturnScrollOffset;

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
			_layoutRoot = RequireClass(root, "shell-root");

			if ((notificationCenter == null) != (notificationAssets == null)
				|| (notificationCenter == null) != (notificationStack == null))
			{
				throw new ArgumentException("Notification center, assets, and stack must be provided together");
			}

			VisualElement profilePage = Require<VisualElement>(root, TabPagePrefix + "profile");
			ScrollView profileScroll = new ScrollView(ScrollViewMode.Vertical);
			profileScroll.name = "shell-profile-scroll";
			profileScroll.AddToClassList("shell-profile-scroll");
			profilePage.Add(profileScroll);
			_profilePanel = new ProfilePanelView(profileScroll, localization);
			_profilePanel.ActionSubmitted += OnActionSubmitted;
			_profilePanel.WorkRequested += OnProfileWorkRequested;
			_profilePanel.StudyRequested += OnProfileStudyRequested;
			VisualElement financePage = Require<VisualElement>(root, TabPagePrefix + "finance");
			ScrollView financeScroll = new ScrollView(ScrollViewMode.Vertical);
			financeScroll.name = "shell-finance-scroll";
			financeScroll.AddToClassList("shell-finance-scroll");
			financePage.Add(financeScroll);
			_financeHub = new FinanceHubView(financeScroll, localization);
			_bankSummaryPanel = new BankSummaryPanelView(_financeHub.OverviewContent, localization);
			_businessPanel = new BusinessPanelView(_financeHub.BusinessContent, localization, _layoutRoot);
			_businessPanel.ActionSubmitted += OnBusinessActionSubmitted;
			_propertyPanel = new PropertyPanelView(_financeHub.PropertyContent, localization, _layoutRoot);
			_propertyPanel.ActionSubmitted += OnPropertyActionSubmitted;
			_financialJournalPanel = new FinancialJournalPanelView(_financeHub.JournalContent, localization);
			VisualElement pcPage = Require<VisualElement>(root, TabPagePrefix + "pc");
			ScrollView pcScroll = new ScrollView(ScrollViewMode.Vertical);
			pcScroll.name = "shell-pc-scroll";
			pcScroll.AddToClassList("shell-pc-scroll");
			pcPage.Add(pcScroll);
			_pcEquipmentPanel = new PcEquipmentPanelView(pcScroll, localization);
			_pcEquipmentPanel.PurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			VisualElement softwarePage = Require<VisualElement>(root, TabPagePrefix + "software");
			ScrollView softwareScroll = new ScrollView(ScrollViewMode.Vertical);
			softwareScroll.name = "shell-software-scroll";
			softwareScroll.AddToClassList("shell-software-scroll");
			softwarePage.Add(softwareScroll);
			_softwarePanel = new SoftwarePanelView(softwareScroll, localization);
			_softwarePanel.PurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_softwarePanel.RetryRequested += OnSoftwareRetryRequested;
			VisualElement careerPage = Require<VisualElement>(root, TabPagePrefix + "career");
			_careerScroll = new ScrollView(ScrollViewMode.Vertical);
			_careerScroll.name = "shell-career-scroll";
			_careerScroll.AddToClassList("shell-career-scroll");
			careerPage.Add(_careerScroll);
			_learningPanel = new LearningPanelView(_careerScroll, localization);
			_learningPanel.PurchaseSubmitted += OnCoursePurchaseSubmitted;
			_learningPanel.StudySubmitted += OnCourseStudySubmitted;
			_careerWorkPanel = new CareerWorkPanelView(_careerScroll, localization);
			_careerWorkPanel.PromotionRequested += OnCareerWorkPromotionRequested;
			_careerWorkPanel.CourseRouteRequested += OnCareerWorkCourseRouteRequested;
			_careerWorkPanel.SolutionRouteRequested += OnCareerWorkSolutionRouteRequested;
			_tournamentPanel = new TournamentPanelView(_careerScroll, localization);
			_tournamentPanel.PlaySubmitted += OnTournamentPlaySubmitted;
			_actionCardsRoot = new VisualElement();
			_actionCardsRoot.name = ActionCardsName;
			_actionCardsRoot.AddToClassList("shell-action-cards");
			_careerScroll.Add(_actionCardsRoot);
			VisualElement lifePage = Require<VisualElement>(root, TabPagePrefix + "life");
			ScrollView lifeScroll = new ScrollView(ScrollViewMode.Vertical);
			lifeScroll.name = "shell-life-scroll";
			lifeScroll.AddToClassList("shell-life-scroll");
			lifePage.Add(lifeScroll);
			_lifeRecoveryPanel = new LifeRecoveryPanelView(lifeScroll, localization);
			_lifeRecoveryPanel.ActionSubmitted += OnActionSubmitted;
			_pageScrollViews = new ScrollView[] { profileScroll, financeScroll, pcScroll, softwareScroll, _careerScroll, lifeScroll };
			_body = RequireClass(root, "shell-body");
			_navigation = RequireClass(root, "shell-navigation");
			_pages = RequireClass(root, "shell-pages");
			_profileContent = RequireClass(profileScroll, "profile-panel");
			VisualElement careerContent = Require<VisualElement>(
				_profileContent,
				ProfilePanelView.CareerSectionName + SharedUiComponents.SectionContentSuffix);
			_needs = Require<VisualElement>(_profileContent, ProfilePanelView.NeedsSectionName);
			_quickActions = Require<VisualElement>(_profileContent, ProfilePanelView.QuickActionsSectionName);
			_goal = new VisualElement();
			_goal.AddToClassList("shell-goal");
			_nextRank = new Label();
			_nextRank.AddToClassList("shell-goal-title");
			_rankXp = new ProgressBar();
			_rankXp.AddToClassList("shell-goal-progress");
			_goal.Add(_nextRank);
			_goal.Add(_rankXp);
			careerContent.Add(_goal);
			_money = Require<Label>(root, MoneyName);
			_time = Require<Label>(root, TimeName);
			_money.AddToClassList("shell-money");
			_time.AddToClassList("shell-time");
			_header = RequireClass(root, "shell-header");
			_rankSummary = new Label();
			_rankSummary.name = RankSummaryName;
			_rankSummary.AddToClassList("shell-rank");
			_rankSummary.style.display = DisplayStyle.None;
			_header.Add(_rankSummary);
			_roomButton = new Button(ShowRoom);
			_roomButton.name = RoomButtonName;
			_roomButton.AddToClassList("shell-room-button");
			_header.Insert(0, _roomButton);
			_room = new RoomView(localization);
			_room.ActionSubmitted += OnActionSubmitted;
			_room.GigSubmitted += OnGigSubmitted;
			_room.PromotionSubmitted += OnCareerWorkPromotionRequested;
			_room.CoursePurchaseSubmitted += OnCoursePurchaseSubmitted;
			_room.CourseStudySubmitted += OnCourseStudySubmitted;
			_room.PartPurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			_room.SoftwarePurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_room.MenuRequested += OnRoomMenuRequested;
			_room.BankTransferSubmitted += OnBankTransferSubmitted;
			_room.PropertyRequested += _propertyPanel.Request;
			_room.BusinessRequested += _businessPanel.Request;
			_room.CityRequested += OnRoomCityRequested;
			_room.ProfileRequested += OnRoomProfileRequested;
			_room.StudyRequested += OnRoomStudyRequested;
			_room.PcRequested += OnRoomPcRequested;
			_room.SoftwareRequested += OnRoomSoftwareRequested;
			_layoutRoot.Insert(_layoutRoot.hierarchy.IndexOf(_navigation) + 1, _room.Root);
			HideRoom();
			_tabButtons = new Button[TabDefinitions.Length];
			_tabTitles = new Label[TabDefinitions.Length];
			_tabHandlers = new Action[TabDefinitions.Length];
			IScreen[] screens = new IScreen[TabDefinitions.Length + 1];

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				TabDefinition definition = TabDefinitions[index];
				Button button = Require<Button>(root, TabButtonPrefix + definition.ElementId);
				VisualElement page = Require<VisualElement>(root, TabPagePrefix + definition.ElementId);
				button.AddToClassList("shell-tab--" + definition.ElementId);
				_tabButtons[index] = button;
				_tabTitles[index] = Require<Label>(root, TabTitlePrefix + definition.ElementId);
				screens[index] = new TabContentScreen(definition.RouteId, page);
			}

			screens[TabDefinitions.Length] = new TabContentScreen(
				CourseRouteId,
				Require<VisualElement>(root, TabPagePrefix + "career"));

			_navigator = navigatorFactory.Create(screens) ?? throw new InvalidOperationException("The screen navigator factory returned no navigator");
			_navigator.Changed += OnNavigationChanged;
			_localization.LocaleChanged += OnLocaleChanged;
			_layoutRoot.RegisterCallback<GeometryChangedEvent>(OnLayoutRootGeometryChanged);
			ApplyResponsiveLayout(_layoutRoot.resolvedStyle.width);

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				string routeId = TabDefinitions[index].RouteId;
				Action handler = () => OnTabButtonClicked(routeId);
				_tabHandlers[index] = handler;
				_tabButtons[index].clicked += handler;
			}

			RefreshLocalizedText();
			_ = NavigateRootAsync(TabDefinitions[0].RouteId);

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

		public int TabCount
		{
			get { return TabDefinitions.Length; }
		}

		public string CurrentTabId
		{
			get { return _navigator.CurrentScreenId; }
		}

		public bool IsRoomVisible { get; private set; }

		public void ShowRoom()
		{
			if (_disposed || !_hasProjection)
			{
				return;
			}

			IsRoomVisible = true;
			_room.CloseSheet();
			_room.Root.style.display = DisplayStyle.Flex;
			_layoutRoot.AddToClassList(RoomClass);
		}

		public bool TryNavigateBack()
		{
			if (_disposed)
			{
				return true;
			}

			if (IsRoomVisible)
			{
				return _room.GoBack();
			}

			if (_navigationRequestPending || _navigator.IsTransitioning)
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

			if (CurrentTabId != RootRouteId)
			{
				ShowRoom();
				_ = NavigateRootAsync(RootRouteId);

				return true;
			}

			ShowRoom();

			return IsRoomVisible;
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public event Action<CareerWorkProjection> CareerDisplayed;

		public event Action<ContentId> GigSubmitted;

		public event Action MenuRequested;

		public event Action<ContentId> EquipmentPurchaseSubmitted;

		public event Action<ContentId> SoftwarePurchaseSubmitted;

		public event Action<ContentId> CoursePurchaseSubmitted;

		public event Action<ContentId> CourseStudySubmitted;

		public event Action<TournamentPlayCommand> TournamentPlaySubmitted;

		public event Action<PropertyPanelAction> PropertyActionSubmitted;

		public event Action<BankTransferCommand> BankTransferSubmitted;

		public event Action<BusinessPanelAction> BusinessActionSubmitted;

		public event Action<ContentId> PromotionSubmitted;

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

		public void SetActionCommandBusy(Guid operationId, bool busy)
		{
			if (_disposed || operationId == Guid.Empty)
			{
				return;
			}

			_room.SetBusy(operationId, busy);
			_profilePanel.SetBusy(operationId, busy);
			_lifeRecoveryPanel.SetBusy(operationId, busy);

			foreach (ActionCardView card in _actionCards.Values)
			{
				card.SetBusy(operationId, busy);
			}
		}

		public void SetGigCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_room.SetCommandBusy(busy);
		}

		public void SetEquipmentPurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_pcEquipmentPanel.SetPurchaseBusy(busy);
			_room.SetCommandBusy(busy);
		}

		public void SetPropertyCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_propertyPanel.SetBusy(busy);
			_room.SetCommandBusy(busy);
		}

		public void SetBusinessCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_businessPanel.SetBusy(busy);
			_room.SetCommandBusy(busy);
		}

		public void ShowBusinessCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_businessPanel.ShowCommandResult(result);
		}

		public void ShowBusinessCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_businessPanel.ShowCommandError();
		}

		public void ShowPropertyCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_propertyPanel.ShowCommandResult(result);
		}

		public void ShowPropertyCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_propertyPanel.ShowCommandError();
		}

		public void SetSoftwarePurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_softwarePanel.SetPurchaseBusy(busy);
			_room.SetCommandBusy(busy);
		}

		public void ShowSoftwarePurchaseResult(AutoSaveCommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			if (!result.CommandResult.Succeeded)
			{
				RefreshProjection();
			}

			_softwarePanel.ShowPurchaseResult(result);
		}

		public void ShowSoftwarePurchaseError()
		{
			if (_disposed)
			{
				return;
			}

			_softwarePanel.ShowPurchaseError();
		}

		public void SetLearningCommandsBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_learningPanel.SetCommandsBusy(busy);
			_room.SetCommandBusy(busy);
		}

		public void ShowLearningCommandResult(ContentId courseId, CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_learningPanel.ShowCommandResult(courseId, result);
		}

		public void ShowLearningCommandError(ContentId courseId)
		{
			if (_disposed)
			{
				return;
			}

			_learningPanel.ShowCommandError(courseId);
		}

		public void SetTournamentCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_tournamentPanel.SetCommandBusy(busy);
		}

		public void ShowTournamentCommandResult(TournamentPlayResult result, bool isPractice)
		{
			if (_disposed)
			{
				return;
			}

			_tournamentPanel.ShowCommandResult(result, isPractice);
		}

		public void ShowTournamentCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_tournamentPanel.ShowCommandError();
		}

		public void SetPromotionCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_careerWorkPanel.SetPromotionCommandBusy(busy);
			_room.SetCommandBusy(busy);
		}

		public void ShowPromotionCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_careerWorkPanel.ShowPromotionCommandResult(result);
		}

		public void ShowPromotionCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_careerWorkPanel.ShowPromotionCommandError();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_room.Dispose();
			ClearActionCards();
			_profilePanel.ActionSubmitted -= OnActionSubmitted;
			_profilePanel.WorkRequested -= OnProfileWorkRequested;
			_profilePanel.StudyRequested -= OnProfileStudyRequested;
			_pcEquipmentPanel.PurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
			_pcEquipmentPanel.Dispose();
			_softwarePanel.PurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
			_softwarePanel.RetryRequested -= OnSoftwareRetryRequested;
			_softwarePanel.Dispose();
			_learningPanel.PurchaseSubmitted -= OnCoursePurchaseSubmitted;
			_learningPanel.StudySubmitted -= OnCourseStudySubmitted;
			_learningPanel.Dispose();
			_careerWorkPanel.PromotionRequested -= OnCareerWorkPromotionRequested;
			_careerWorkPanel.CourseRouteRequested -= OnCareerWorkCourseRouteRequested;
			_careerWorkPanel.SolutionRouteRequested -= OnCareerWorkSolutionRouteRequested;
			_careerWorkPanel.Dispose();
			_tournamentPanel.PlaySubmitted -= OnTournamentPlaySubmitted;
			_tournamentPanel.Dispose();
			_lifeRecoveryPanel.ActionSubmitted -= OnActionSubmitted;
			_lifeRecoveryPanel.Dispose();
			_bankSummaryPanel.Clear();
			_businessPanel.ActionSubmitted -= OnBusinessActionSubmitted;
			_businessPanel.Dispose();
			_propertyPanel.ActionSubmitted -= OnPropertyActionSubmitted;
			_propertyPanel.Dispose();
			_financialJournalPanel.Clear();
			_careerWorkPanel.Dispose();
			_notificationView?.Dispose();
			_notificationContainer?.RemoveFromHierarchy();
			ActionSubmitted = null;
			EquipmentPurchaseSubmitted = null;
			SoftwarePurchaseSubmitted = null;
			CoursePurchaseSubmitted = null;
			CourseStudySubmitted = null;
			TournamentPlaySubmitted = null;
			PropertyActionSubmitted = null;
			BankTransferSubmitted = null;
			BusinessActionSubmitted = null;
			PromotionSubmitted = null;
			CareerDisplayed = null;
			GigSubmitted = null;
			MenuRequested = null;
			_localization.LocaleChanged -= OnLocaleChanged;
			_navigator.Changed -= OnNavigationChanged;
			_layoutRoot.UnregisterCallback<GeometryChangedEvent>(OnLayoutRootGeometryChanged);

			for (int index = 0; index < _tabButtons.Length; index++)
			{
				_tabButtons[index].clicked -= _tabHandlers[index];
			}

			_navigator.Dispose();
		}

		private static T Require<T>(VisualElement root, string name) where T : VisualElement
		{
			T element = root.Q<T>(name);

			if (element == null)
			{
				throw new InvalidOperationException("Session shell is missing element " + name);
			}

			return element;
		}

		private static VisualElement RequireClass(VisualElement root, string className)
		{
			VisualElement element = root.Q<VisualElement>(className: className);

			if (element == null)
			{
				throw new InvalidOperationException("Session shell is missing class " + className);
			}

			return element;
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

			ResponsiveLayout responsiveLayout = width < CompactBreakpoint
				? ResponsiveLayout.Compact
				: width < WideBreakpoint
					? ResponsiveLayout.Medium
					: ResponsiveLayout.Wide;

			if (_responsiveLayout == responsiveLayout)
			{
				return;
			}

			_responsiveLayout = responsiveLayout;
			_layoutRoot.EnableInClassList("shell-root--compact", responsiveLayout == ResponsiveLayout.Compact);
			_layoutRoot.EnableInClassList("shell-root--medium", responsiveLayout == ResponsiveLayout.Medium);
			_layoutRoot.EnableInClassList("shell-root--wide", responsiveLayout == ResponsiveLayout.Wide);
			_navigation.EnableInClassList("shell-navigation--medium", responsiveLayout == ResponsiveLayout.Medium);
			_navigation.EnableInClassList("shell-navigation--wide", responsiveLayout == ResponsiveLayout.Wide);

			_navigation.RemoveFromHierarchy();

			if (responsiveLayout == ResponsiveLayout.Medium)
			{
				_body.Insert(0, _navigation);
			}
			else if (responsiveLayout == ResponsiveLayout.Compact)
			{
				_layoutRoot.Insert(_layoutRoot.hierarchy.IndexOf(_body) + 1, _navigation);
			}
			else
			{
				_layoutRoot.Insert(_layoutRoot.hierarchy.IndexOf(_body), _navigation);
			}

			UpdateContext();
		}

		private void UpdateContext()
		{
			bool isWide = _responsiveLayout == ResponsiveLayout.Wide && _hasProjection;
			_rankSummary.style.display = isWide ? DisplayStyle.Flex : DisplayStyle.None;

			if (isWide == (_needs.parent == _header))
			{
				return;
			}

			if (isWide)
			{
				_header.Insert(_header.IndexOf(_rankSummary), _needs);
				_header.Q(SessionMenuView.MenuButtonName)?.BringToFront();
			}
			else
			{
				_profileContent.Insert(_profileContent.IndexOf(_quickActions), _needs);
			}
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			RefreshLocalizedText();
			_profilePanel.SetLocale(change.CurrentLocale);
			_pcEquipmentPanel.SetLocale(change.CurrentLocale);
			_softwarePanel.SetLocale(change.CurrentLocale);
			_careerWorkPanel.SetLocale(change.CurrentLocale);
			_learningPanel.SetLocale(change.CurrentLocale);
			_tournamentPanel.RefreshLocalizedText();
			_lifeRecoveryPanel.SetLocale(change.CurrentLocale);
			_financeHub.SetLocale(change.CurrentLocale);
			_bankSummaryPanel.SetLocale(change.CurrentLocale);
			_businessPanel.SetLocale(change.CurrentLocale);
			_propertyPanel.SetLocale(change.CurrentLocale);
			_financialJournalPanel.SetLocale(change.CurrentLocale);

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
			_room.RefreshLocalizedText();
			_profilePanel.RefreshLocalizedText();
			_pcEquipmentPanel.RefreshLocalizedText();
			_softwarePanel.RefreshLocalizedText();
			_careerWorkPanel.RefreshLocalizedText();
			_learningPanel.RefreshLocalizedText();
			_tournamentPanel.RefreshLocalizedText();
			_lifeRecoveryPanel.RefreshLocalizedText();
			_financeHub.RefreshLocalizedText();
			_bankSummaryPanel.RefreshLocalizedText();
			_businessPanel.RefreshLocalizedText();
			_propertyPanel.RefreshLocalizedText();
			_financialJournalPanel.RefreshLocalizedText();

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				string label = _localization.Get(TabDefinitions[index].LocalizationKey);
				_tabButtons[index].text = label;
				_tabTitles[index].text = label;
			}
		}

		private void DisplayProjection(GameSessionProjection projection)
		{
			bool isNewSession = _displayedSessionId != projection.SessionId || !_hasProjection;

			if (_displayedSessionId != projection.SessionId)
			{
				ResetPageState();
				_displayedSessionId = projection.SessionId;
			}

			_projection = projection;
			_hasProjection = true;
			UpdateContext();
			_room.Display(projection);

			if (isNewSession)
			{
				ShowRoom();
			}

			DisplayProfile(projection.Snapshot, projection.CareerWork, projection.Actions);
			CareerDisplayed?.Invoke(projection.CareerWork);
			if (projection.PcEquipment == null)
			{
				_pcEquipmentPanel.Clear();
			}
			else
			{
				_pcEquipmentPanel.Display(projection.PcEquipment);
			}

			if (projection.Software == null)
			{
				_softwarePanel.Clear();
			}
			else
			{
				_softwarePanel.Display(projection.Software);
			}

			if (projection.Learning == null)
			{
				_learningPanel.Clear();
			}
			else
			{
				_learningPanel.Display(projection.Learning);
			}

			if (projection.FoodRest == null)
			{
				_lifeRecoveryPanel.Clear();
			}
			else
			{
				_lifeRecoveryPanel.Display(projection.FoodRest);
			}

			_careerWorkPanel.Display(projection.CareerWork);
			if (projection.Tournaments == null)
			{
				_tournamentPanel.Clear();
			}
			else
			{
				_tournamentPanel.Display(projection.Tournaments, projection.SessionId);
			}

			_financeHub.Display(projection);
			_bankSummaryPanel.Display(projection.Bank);
			if (projection.Business == null)
			{
				_businessPanel.Clear();
			}
			else
			{
				_businessPanel.Display(projection.Business);
			}

			if (projection.Property == null)
			{
				_propertyPanel.Clear();
			}
			else
			{
				_propertyPanel.Display(projection.Property);
			}

			_financialJournalPanel.Display(projection.Snapshot.FinancialJournal);
			RefreshActionCards(projection);
		}

		private void DisplayProfile(
			GameSnapshot snapshot,
			CareerWorkProjection careerWork,
			IReadOnlyList<ActionQueryResult> actions)
		{
			string rankNameKey = careerWork == null ? null : careerWork.CurrentRank.NameKey;
			_profilePanel.Display(snapshot, rankNameKey, actions);
			CareerRankProjection next = careerWork?.NextRank;
			_goal.style.display = next == null ? DisplayStyle.None : DisplayStyle.Flex;

			if (next != null)
			{
				_nextRank.text = _localization.Get("career.work.next-rank", _localization.Get(next.NameKey));
				_rankXp.highValue = Math.Max(1L, next.XpRequired);
				_rankXp.value = careerWork.CurrentXp;
				_rankXp.title = _localization.Get("shell.goal.xp", careerWork.CurrentXp, next.XpRequired);
			}

			string currentRank = string.IsNullOrWhiteSpace(rankNameKey)
				? _localization.Get("profile.value.unavailable")
				: _localization.Get(rankNameKey);
			_rankSummary.text = next == null ? currentRank : currentRank + "   " + _rankXp.title;

			_money.text = _localization.Get("shell.header.money.value", _profilePanel.FormatMoney(snapshot.MoneyMinor));

			long day = snapshot.TotalMinutes / GameCalendar.MinutesPerDay + 1;
			int minuteOfDay = (int)(snapshot.TotalMinutes % GameCalendar.MinutesPerDay);
			int hour = minuteOfDay / GameCalendar.MinutesPerHour;
			int minute = minuteOfDay % GameCalendar.MinutesPerHour;
			_time.text = _localization.Get("shell.header.time.value", day, hour, minute);
		}

		private void ClearProjection()
		{
			_projection = null;
			_hasProjection = false;
			HideRoom();
			_room.Clear();
			UpdateContext();
			_profilePanel.Clear();
			_pcEquipmentPanel.Clear();
			_softwarePanel.Clear();
			_careerWorkPanel.Clear();
			_learningPanel.Clear();
			_tournamentPanel.Clear();
			_lifeRecoveryPanel.Clear();
			_financeHub.Clear();
			_bankSummaryPanel.Clear();
			_businessPanel.Clear();
			_propertyPanel.Clear();
			_financialJournalPanel.Clear();
			_money.text = _localization.Get("shell.header.money");
			_time.text = _localization.Get("shell.header.time");
			ClearActionCards();
			CareerDisplayed?.Invoke(null);
		}

		private void ResetPageState()
		{
			foreach (ScrollView scrollView in _pageScrollViews)
			{
				scrollView.scrollOffset = Vector2.zero;
			}

			_careerWorkPanel.Clear();
			_learningPanel.Clear();
		}

		private void RefreshActionCards(GameSessionProjection projection)
		{
			HashSet<string> currentActionIds = new HashSet<string>();

			for (int index = 0; index < projection.Actions.Count; index++)
			{
				ActionQueryResult action = projection.Actions[index];
				string actionId = action.ActionId.Value;
				currentActionIds.Add(actionId);

				if (_actionCards.TryGetValue(actionId, out ActionCardView card))
				{
					card.Refresh(action, _localization.Get(action.NameKey), projection.SessionId, projection.Revision);
				}
				else
				{
					ActionCardView newCard = new ActionCardView(
						_actionCardsRoot,
						action,
						_localization.Get(action.NameKey),
						_localization,
						OnActionSubmitted);
					newCard.Refresh(action, _localization.Get(action.NameKey), projection.SessionId, projection.Revision);

					_actionCards.Add(actionId, newCard);
				}
			}

			List<string> staleActionIds = new List<string>();

			foreach (KeyValuePair<string, ActionCardView> cardEntry in _actionCards)
			{
				if (!currentActionIds.Contains(cardEntry.Key))
				{
					cardEntry.Value.Dispose();
					staleActionIds.Add(cardEntry.Key);
				}
			}

			foreach (string staleActionId in staleActionIds)
			{
				_actionCards.Remove(staleActionId);
			}
		}

		private void ClearActionCards()
		{
			foreach (ActionCardView card in _actionCards.Values)
			{
				card.Dispose();
			}

			_actionCards.Clear();
		}

		private void OnActionSubmitted(PerformActionCommand command)
		{
			ActionSubmitted?.Invoke(command);
		}

		private void HideRoom()
		{
			IsRoomVisible = false;
			_room.Root.style.display = DisplayStyle.None;
			_layoutRoot.RemoveFromClassList(RoomClass);
		}

		private void OnBankTransferSubmitted(BankTransferCommand command)
		{
			BankTransferSubmitted?.Invoke(command);
		}

		private void OnGigSubmitted(ContentId gigId)
		{
			GigSubmitted?.Invoke(gigId);
		}

		private void OnRoomMenuRequested()
		{
			MenuRequested?.Invoke();
		}

		private void OnRoomCityRequested()
		{
			OnTabButtonClicked("classic.finance");
		}

		private void OnRoomProfileRequested()
		{
			OnTabButtonClicked(RootRouteId);
		}

		private void OnRoomStudyRequested()
		{
			OnTabButtonClicked(CareerRouteId);
		}

		private void OnRoomPcRequested()
		{
			OnTabButtonClicked("classic.pc");
		}

		private void OnRoomSoftwareRequested()
		{
			OnTabButtonClicked("classic.software");
		}

		private void OnProfileWorkRequested()
		{
			_ = NavigateProfileCareerSectionAsync(CareerWorkPanelView.NextRequirementsName);
		}

		private void OnProfileStudyRequested()
		{
			_ = NavigateProfileCareerSectionAsync(LearningPanelView.CourseListName);
		}

		private async Awaitable NavigateProfileCareerSectionAsync(string targetName)
		{
			if (_disposed || _profileNavigationPending)
			{
				return;
			}

			_profileNavigationPending = true;

			try
			{
				while (!_disposed && (_navigationRequestPending || _navigator.IsTransitioning))
				{
					await Awaitable.NextFrameAsync();
				}

				if (_disposed)
				{
					return;
				}

				await NavigateRootAsync(CareerRouteId);

				while (!_disposed && (_navigationRequestPending || _navigator.IsTransitioning))
				{
					await Awaitable.NextFrameAsync();
				}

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
				_profileNavigationPending = false;
			}
		}

		private void OnEquipmentPurchaseSubmitted(ContentId equipmentId)
		{
			EquipmentPurchaseSubmitted?.Invoke(equipmentId);
		}

		private void OnSoftwarePurchaseSubmitted(ContentId softwareId)
		{
			SoftwarePurchaseSubmitted?.Invoke(softwareId);
		}

		private void OnSoftwareRetryRequested()
		{
			if (_disposed)
			{
				return;
			}

			RefreshProjection();
			_softwarePanel.ClearPurchaseStatus();
		}

		private void OnCoursePurchaseSubmitted(ContentId courseId)
		{
			CoursePurchaseSubmitted?.Invoke(courseId);
		}

		private void OnCourseStudySubmitted(ContentId courseId)
		{
			CourseStudySubmitted?.Invoke(courseId);
		}

		private void OnCareerWorkCourseRouteRequested(ContentId courseId)
		{
			if (_disposed || _navigationRequestPending)
			{
				return;
			}

			_courseReturnScrollOffset = _careerScroll.scrollOffset;
			_hasCourseReturnScrollOffset = true;
			_ = NavigateCareerCourseAsync(courseId);
		}

		private async Awaitable NavigateCareerCourseAsync(ContentId courseId)
		{
			await NavigateSubpageAsync(CourseRouteId);

			while (!_disposed && (_navigationRequestPending || _navigator.IsTransitioning))
			{
				await Awaitable.NextFrameAsync();
			}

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
			_learningPanel.ScrollToCourse(courseId);
		}

		private void OnCareerWorkPromotionRequested(ContentId targetRankId)
		{
			PromotionSubmitted?.Invoke(targetRankId);
		}

		private void OnCareerWorkSolutionRouteRequested(string routeId)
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

		private void OnTournamentPlaySubmitted(TournamentPlayCommand command)
		{
			TournamentPlaySubmitted?.Invoke(command);
		}

		private void OnPropertyActionSubmitted(PropertyPanelAction action)
		{
			PropertyActionSubmitted?.Invoke(action);
		}

		private void OnBusinessActionSubmitted(BusinessPanelAction action)
		{
			BusinessActionSubmitted?.Invoke(action);
		}

		private void OnNavigationChanged(ScreenNavigationChanged change)
		{
			UpdateContext();
			bool isCareerRoute = change.CurrentScreenId == CareerRouteId || change.CurrentScreenId == CourseRouteId;

			if (!isCareerRoute)
			{
				_tournamentPanel.CancelUnsubmittedAttempt();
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
				_tabButtons[index].EnableInClassList(SelectedTabClass, TabDefinitions[index].RouteId == selectedRouteId);
			}
		}

		private void OnTabButtonClicked(string routeId)
		{
			if (!_disposed)
			{
				HideRoom();
				_ = NavigateRootAsync(routeId);
			}
		}

		private async Awaitable NavigateRootAsync(string routeId)
		{
			if (_disposed || _navigationRequestPending)
			{
				return;
			}

			_hasCourseReturnScrollOffset = false;

			_navigationRequestPending = true;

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
				_navigationRequestPending = false;
			}
		}

		private async Awaitable NavigateSubpageAsync(string routeId)
		{
			if (_disposed || _navigationRequestPending)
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

			_navigationRequestPending = true;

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
				_navigationRequestPending = false;
			}
		}

		private async Awaitable PopToParentAsync()
		{
			if (_disposed || _navigationRequestPending)
			{
				return;
			}

			_navigationRequestPending = true;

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
				_navigationRequestPending = false;
			}
		}

		private async Awaitable ProcessQueuedBackAsync()
		{
			while (!_disposed && (_navigationRequestPending || _navigator.IsTransitioning))
			{
				await Awaitable.NextFrameAsync();
			}

			_backRequested = false;

			if (!_disposed)
			{
				TryNavigateBack();
			}
		}

		private enum ResponsiveLayout
		{
			Uninitialized,
			Compact,
			Medium,
			Wide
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