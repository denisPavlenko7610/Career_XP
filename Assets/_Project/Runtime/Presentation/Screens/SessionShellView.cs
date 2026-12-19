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
		private const float CompactBreakpoint = 720f;
		private const float WideBreakpoint = 1100f;

		public const string MoneyName = "shell-money";
		public const string TimeName = "shell-time";
		public const string TabButtonPrefix = "shell-tab-";
		public const string TabPagePrefix = "shell-page-";
		public const string TabTitlePrefix = "shell-title-";
		public const string SelectedTabClass = "shell-tab--selected";
		public const string ActionCardsName = "shell-action-cards";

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
		private readonly BankSummaryPanelView _bankSummaryPanel;
		private readonly FinancialJournalPanelView _financialJournalPanel;
		private readonly VisualElement _actionCardsRoot;
		private readonly Dictionary<string, ActionCardView> _actionCards = new Dictionary<string, ActionCardView>();
		private readonly VisualElement _layoutRoot;
		private readonly VisualElement _body;
		private readonly VisualElement _navigation;
		private readonly VisualElement _pages;
		private readonly VisualElement _notificationContainer;
		private readonly NotificationView _notificationView;
		private ResponsiveLayout _responsiveLayout;
		private GameSessionProjection _projection;
		private bool _actionsBusy;
		private bool _hasProjection;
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

			if ((notificationCenter == null) != (notificationAssets == null)
				|| (notificationCenter == null) != (notificationStack == null))
			{
				throw new ArgumentException("Notification center, assets, and stack must be provided together");
			}

			_profilePanel = new ProfilePanelView(Require<VisualElement>(root, TabPagePrefix + "profile"), localization);
			_profilePanel.ActionSubmitted += OnActionSubmitted;
			VisualElement financePage = Require<VisualElement>(root, TabPagePrefix + "finance");
			ScrollView financeScroll = new ScrollView(ScrollViewMode.Vertical);
			financeScroll.name = "shell-finance-scroll";
			financeScroll.AddToClassList("shell-finance-scroll");
			financePage.Add(financeScroll);
			_bankSummaryPanel = new BankSummaryPanelView(financeScroll, localization);
			_financialJournalPanel = new FinancialJournalPanelView(financeScroll, localization);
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
			VisualElement careerPage = Require<VisualElement>(root, TabPagePrefix + "career");
			ScrollView careerScroll = new ScrollView(ScrollViewMode.Vertical);
			careerScroll.name = "shell-career-scroll";
			careerScroll.AddToClassList("shell-career-scroll");
			careerPage.Add(careerScroll);
			_learningPanel = new LearningPanelView(careerScroll, localization);
			_learningPanel.PurchaseSubmitted += OnCoursePurchaseSubmitted;
			_learningPanel.StudySubmitted += OnCourseStudySubmitted;
			_careerWorkPanel = new CareerWorkPanelView(careerScroll, localization);
			_tournamentPanel = new TournamentPanelView(careerScroll, localization);
			_tournamentPanel.PlaySubmitted += OnTournamentPlaySubmitted;
			_actionCardsRoot = new VisualElement();
			_actionCardsRoot.name = ActionCardsName;
			_actionCardsRoot.AddToClassList("shell-action-cards");
			careerScroll.Add(_actionCardsRoot);
			VisualElement lifePage = Require<VisualElement>(root, TabPagePrefix + "life");
			ScrollView lifeScroll = new ScrollView(ScrollViewMode.Vertical);
			lifeScroll.name = "shell-life-scroll";
			lifeScroll.AddToClassList("shell-life-scroll");
			lifePage.Add(lifeScroll);
			_lifeRecoveryPanel = new LifeRecoveryPanelView(lifeScroll, localization);
			_lifeRecoveryPanel.ActionSubmitted += OnActionSubmitted;
			_layoutRoot = RequireClass(root, "shell-root");
			_body = RequireClass(root, "shell-body");
			_navigation = RequireClass(root, "shell-navigation");
			_pages = RequireClass(root, "shell-pages");
			_money = Require<Label>(root, MoneyName);
			_time = Require<Label>(root, TimeName);
			_tabButtons = new Button[TabDefinitions.Length];
			_tabTitles = new Label[TabDefinitions.Length];
			_tabHandlers = new Action[TabDefinitions.Length];
			IScreen[] screens = new IScreen[TabDefinitions.Length];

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
			_ = NavigateAsync(TabDefinitions[0].RouteId);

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

		public event Action<PerformActionCommand> ActionSubmitted;

		public event Action<ContentId> EquipmentPurchaseSubmitted;

		public event Action<ContentId> SoftwarePurchaseSubmitted;

		public event Action<ContentId> CoursePurchaseSubmitted;

		public event Action<ContentId> CourseStudySubmitted;

		public event Action<TournamentPlayCommand> TournamentPlaySubmitted;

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

		public void SetActionsBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_actionsBusy = busy;
			_profilePanel.SetBusy(busy);
			_lifeRecoveryPanel.SetBusy(busy);

			foreach (ActionCardView card in _actionCards.Values)
			{
				card.SetBusy(busy);
			}
		}

		public void SetEquipmentPurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_pcEquipmentPanel.SetPurchaseBusy(busy);
		}

		public void SetSoftwarePurchasesBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_softwarePanel.SetPurchaseBusy(busy);
		}

		public void SetLearningCommandsBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_learningPanel.SetCommandsBusy(busy);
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

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			ClearActionCards();
			_profilePanel.ActionSubmitted -= OnActionSubmitted;
			_pcEquipmentPanel.PurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
			_pcEquipmentPanel.Dispose();
			_softwarePanel.PurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
			_softwarePanel.Dispose();
			_learningPanel.PurchaseSubmitted -= OnCoursePurchaseSubmitted;
			_learningPanel.StudySubmitted -= OnCourseStudySubmitted;
			_learningPanel.Dispose();
			_tournamentPanel.PlaySubmitted -= OnTournamentPlaySubmitted;
			_tournamentPanel.Dispose();
			_lifeRecoveryPanel.ActionSubmitted -= OnActionSubmitted;
			_lifeRecoveryPanel.Dispose();
			_bankSummaryPanel.Clear();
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
			if (width <= 0f)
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

			if (responsiveLayout == ResponsiveLayout.Compact)
			{
				MoveNavigationToCompactLayout();
			}
			else
			{
				MoveNavigationToSidebarLayout();
			}
		}

		private void MoveNavigationToCompactLayout()
		{
			if (_navigation.parent == _layoutRoot && _layoutRoot.hierarchy.IndexOf(_navigation) < _layoutRoot.hierarchy.IndexOf(_body))
			{
				return;
			}

			_navigation.RemoveFromHierarchy();
			_layoutRoot.Insert(_layoutRoot.hierarchy.IndexOf(_body), _navigation);
		}

		private void MoveNavigationToSidebarLayout()
		{
			if (_navigation.parent == _body && _body.hierarchy.IndexOf(_navigation) == 0)
			{
				return;
			}

			_navigation.RemoveFromHierarchy();
			int pagesIndex = _body.hierarchy.IndexOf(_pages);
			_body.Insert(pagesIndex, _navigation);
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
			_bankSummaryPanel.SetLocale(change.CurrentLocale);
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
			_profilePanel.RefreshLocalizedText();
			_pcEquipmentPanel.RefreshLocalizedText();
			_softwarePanel.RefreshLocalizedText();
			_careerWorkPanel.RefreshLocalizedText();
			_learningPanel.RefreshLocalizedText();
			_tournamentPanel.RefreshLocalizedText();
			_lifeRecoveryPanel.RefreshLocalizedText();
			_bankSummaryPanel.RefreshLocalizedText();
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
			_projection = projection;
			_hasProjection = true;
			DisplayProfile(projection.Snapshot, projection.CareerWork, projection.Actions);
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

			_bankSummaryPanel.Display(projection.Bank);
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
			_profilePanel.Clear();
			_pcEquipmentPanel.Clear();
			_softwarePanel.Clear();
			_careerWorkPanel.Clear();
			_learningPanel.Clear();
			_tournamentPanel.Clear();
			_lifeRecoveryPanel.Clear();
			_bankSummaryPanel.Clear();
			_financialJournalPanel.Clear();
			_money.text = _localization.Get("shell.header.money");
			_time.text = _localization.Get("shell.header.time");
			ClearActionCards();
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
					newCard.SetBusy(_actionsBusy);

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

		private void OnEquipmentPurchaseSubmitted(ContentId equipmentId)
		{
			EquipmentPurchaseSubmitted?.Invoke(equipmentId);
		}

		private void OnSoftwarePurchaseSubmitted(ContentId softwareId)
		{
			SoftwarePurchaseSubmitted?.Invoke(softwareId);
		}

		private void OnCoursePurchaseSubmitted(ContentId courseId)
		{
			CoursePurchaseSubmitted?.Invoke(courseId);
		}

		private void OnCourseStudySubmitted(ContentId courseId)
		{
			CourseStudySubmitted?.Invoke(courseId);
		}

		private void OnTournamentPlaySubmitted(TournamentPlayCommand command)
		{
			TournamentPlaySubmitted?.Invoke(command);
		}

		private void OnNavigationChanged(ScreenNavigationChanged change)
		{
			if (change.CurrentScreenId != "classic.career")
			{
				_tournamentPanel.CancelUnsubmittedAttempt();
			}

			for (int index = 0; index < TabDefinitions.Length; index++)
			{
				_tabButtons[index].EnableInClassList(SelectedTabClass, TabDefinitions[index].RouteId == change.CurrentScreenId);
			}
		}

		private void OnTabButtonClicked(string routeId)
		{
			if (!_disposed)
			{
				_ = NavigateAsync(routeId);
			}
		}

		private async Awaitable NavigateAsync(string routeId)
		{
			try
			{
				if (_navigator.CurrentScreenId != routeId)
				{
					await _navigator.ReplaceAsync(routeId);
				}
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}

		private enum ResponsiveLayout
		{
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
				IsVisible = true;
				await Awaitable.NextFrameAsync();
			}

			public async Awaitable HideAsync()
			{
				_element.style.display = DisplayStyle.None;
				IsVisible = false;
				await Awaitable.NextFrameAsync();
			}
		}
	}
}