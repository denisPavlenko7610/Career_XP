using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class CareerWorkPanelView : IDisposable
	{
		public const string RootName = "career-work-panel";
		public const string CurrentRankName = "career-work-current-rank";
		public const string CurrentXpName = "career-work-current-xp";
		public const string CurrentPayName = "career-work-current-pay";
		public const string NextRankName = "career-work-next-rank";
		public const string NextRequirementsName = "career-work-next-requirements";
		public const string PromotionStatusName = "career-work-promotion-status";
		public const string PromotionButtonName = "career-work-promotion";
		public const string PromotionFeedbackName = "career-work-promotion-feedback";
		public const string RankLadderName = "career-work-rank-ladder";
		public const string RankCardPrefix = "career-work-rank-";
		public const string SearchName = "career-work-search";
		public const string FilterName = "career-work-filter";
		public const string GigListName = "career-work-gig-list";
		public const string GigCardPrefix = "career-work-gig-";
		public const string GigSolutionSuffix = "-solution";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _rankLadderTitle;
		private readonly VisualElement _rankLadder;
		private readonly Label _currentRank;
		private readonly Label _currentXp;
		private readonly Label _currentPay;
		private readonly Label _nextRank;
		private readonly VisualElement _nextRequirements;
		private readonly Label _promotionStatus;
		private readonly Button _promotionButton;
		private readonly Label _promotionFeedback;
		private readonly Label _ordersTitle;
		private readonly TextField _search;
		private readonly Button _filter;
		private readonly VisualElement _gigList;
		private CareerWorkProjection _projection;
		private string _locale = "en";
		private string _searchTerm = string.Empty;
		private bool _showAvailableOnly;
		private bool _promotionBusy;
		private bool _disposed;

		public event Action<ContentId> PromotionRequested;

		public event Action<ContentId> CourseRouteRequested;

		public event Action<string> SolutionRouteRequested;

		public CareerWorkPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("career-work-panel");

			VisualElement rankSection = CreateSection("career-work-rank-section");
			_title = CreateLabel("career-work-title", "text-title");
			_title.AddToClassList("career-work-title");
			_currentRank = CreateLabel(CurrentRankName, "text-primary");
			_currentRank.AddToClassList("career-work-detail");
			_currentXp = CreateLabel(CurrentXpName, "text-secondary");
			_currentXp.AddToClassList("career-work-detail");
			_currentPay = CreateLabel(CurrentPayName, "text-secondary");
			_currentPay.AddToClassList("career-work-detail");
			_nextRank = CreateLabel(NextRankName, "text-title");
			_nextRank.AddToClassList("career-work-detail");
			_nextRequirements = new VisualElement();
			_nextRequirements.name = NextRequirementsName;
			_nextRequirements.AddToClassList("layout-column");
			_promotionStatus = CreateLabel(PromotionStatusName, "text-warning");
			_promotionStatus.AddToClassList("career-work-status");
			_promotionButton = new Button(OnPromotionClicked);
			_promotionButton.name = PromotionButtonName;
			_promotionButton.AddToClassList("button");
			_promotionButton.AddToClassList("button-primary");
			_promotionButton.AddToClassList("career-work-promotion-button");
			_promotionFeedback = CreateLabel(PromotionFeedbackName, "text-secondary");
			_promotionFeedback.AddToClassList("career-work-status");
			rankSection.Add(_title);
			rankSection.Add(_currentRank);
			rankSection.Add(_currentXp);
			rankSection.Add(_currentPay);
			rankSection.Add(_nextRank);
			rankSection.Add(_nextRequirements);
			rankSection.Add(_promotionStatus);
			rankSection.Add(_promotionButton);
			rankSection.Add(_promotionFeedback);
			_root.Add(rankSection);

			VisualElement rankLadderSection = CreateSection("career-work-rank-ladder-section");
			_rankLadderTitle = CreateLabel("career-work-rank-ladder-title", "text-title");
			_rankLadderTitle.AddToClassList("career-work-title");
			_rankLadder = new VisualElement();
			_rankLadder.name = RankLadderName;
			_rankLadder.AddToClassList("career-work-rank-ladder");
			rankLadderSection.Add(_rankLadderTitle);
			rankLadderSection.Add(_rankLadder);
			_root.Add(rankLadderSection);

			VisualElement ordersSection = CreateSection("career-work-orders-section");
			_ordersTitle = CreateLabel("career-work-orders-title", "text-title");
			_ordersTitle.AddToClassList("career-work-title");
			_search = new TextField();
			_search.name = SearchName;
			_search.AddToClassList("career-work-search");
			_search.RegisterValueChangedCallback(OnSearchChanged);
			_filter = new Button();
			_filter.name = FilterName;
			_filter.AddToClassList("button");
			_filter.AddToClassList("button-secondary");
			_filter.AddToClassList("career-work-filter");
			_filter.clicked += OnFilterClicked;
			_gigList = new VisualElement();
			_gigList.name = GigListName;
			_gigList.AddToClassList("career-work-gig-list");
			ordersSection.Add(_ordersTitle);
			ordersSection.Add(_search);
			ordersSection.Add(_filter);
			ordersSection.Add(_gigList);
			_root.Add(ordersSection);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public void Display(CareerWorkProjection projection)
		{
			_projection = projection;
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			_searchTerm = string.Empty;
			_search.SetValueWithoutNotify(string.Empty);
			_showAvailableOnly = false;
			RefreshContent();
		}

		public void RefreshLocalizedText()
		{
			RefreshContent();
		}

		public void SetLocale(string locale)
		{
			_locale = string.IsNullOrWhiteSpace(locale) ? "en" : locale;
			RefreshContent();
		}

		public void SetPromotionCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_promotionBusy = busy;
			_promotionButton.text = _localization.Get(busy
				? "career.work.promotion.busy"
				: "career.work.promotion.action");

			if (busy)
			{
				_promotionFeedback.text = string.Empty;
				_promotionFeedback.RemoveFromClassList("text-positive");
				_promotionFeedback.RemoveFromClassList("text-warning");
			}

			bool canPromote = _projection != null && _projection.NextRank != null && _projection.NextRank.IsAvailable;
			_promotionButton.SetEnabled(canPromote && !busy);
		}

		public void ShowPromotionCommandResult(CommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			_promotionFeedback.RemoveFromClassList("text-positive");
			_promotionFeedback.RemoveFromClassList("text-warning");

			if (result.Succeeded && _projection != null)
			{
				_promotionFeedback.text = _localization.Get(
					"career.work.promotion.success",
					_localization.Get(_projection.CurrentRank.NameKey));
				_promotionFeedback.AddToClassList("text-positive");

				return;
			}

			if (result.Failure != RequirementFailure.None)
			{
				_promotionFeedback.text = _localization.Get(
					"career.work.promotion.refused",
					_localization.Get(ActionCardView.GetFailureKey(result.Failure)));
			}
			else
			{
				_promotionFeedback.text = _localization.Get("career.work.promotion.failed");
			}

			_promotionFeedback.AddToClassList("text-warning");
		}

		public void ShowPromotionCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_promotionFeedback.text = _localization.Get("career.work.promotion.failed");
			_promotionFeedback.RemoveFromClassList("text-positive");
			_promotionFeedback.AddToClassList("text-warning");
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_search.UnregisterValueChangedCallback(OnSearchChanged);
			_filter.clicked -= OnFilterClicked;
			_promotionButton.clicked -= OnPromotionClicked;
			_root.RemoveFromHierarchy();
			PromotionRequested = null;
			CourseRouteRequested = null;
			SolutionRouteRequested = null;
		}

		private static VisualElement CreateSection(string name)
		{
			VisualElement section = new VisualElement();
			section.name = name;
			section.AddToClassList("career-work-section");
			section.AddToClassList("layout-column");

			return section;
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);

			return label;
		}

		private static CultureInfo GetCulture(string locale)
		{
			switch (locale)
			{
				case "uk":
					return CultureInfo.GetCultureInfo("uk-UA");
				case "ru":
					return CultureInfo.GetCultureInfo("ru-RU");
				default:
					return CultureInfo.GetCultureInfo("en-US");
			}
		}

		private void RefreshContent()
		{
			_title.text = _localization.Get("career.work.title");
			_rankLadderTitle.text = _localization.Get("career.work.ranks.title");
			_ordersTitle.text = _localization.Get("career.work.orders.title");
			_search.label = _localization.Get("career.work.orders.search");
			_search.SetEnabled(_projection != null && !_disposed);
			_filter.text = _localization.Get(_showAvailableOnly
				? "career.work.orders.filter-all"
				: "career.work.orders.filter-available");
			_filter.SetEnabled(_projection != null && !_disposed);
			CultureInfo culture = GetCulture(_locale);

			if (_projection == null)
			{
				string unavailable = _localization.Get("profile.value.unavailable");
				_currentRank.text = _localization.Get("career.work.current-rank", unavailable);
				_currentXp.text = _localization.Get("career.work.current-xp", unavailable);
				_currentPay.text = _localization.Get("career.work.current-pay", unavailable);
				_nextRank.text = unavailable;
				_nextRequirements.Clear();
				_promotionStatus.text = string.Empty;
				_promotionButton.text = _localization.Get("career.work.promotion.action");
				_promotionButton.SetEnabled(false);
				_promotionFeedback.text = string.Empty;
				_promotionFeedback.RemoveFromClassList("text-positive");
				_promotionFeedback.RemoveFromClassList("text-warning");
				RefreshRankLadder(culture);
				RefreshGigList();

				return;
			}

			_currentRank.text = _localization.Get("career.work.current-rank", _localization.Get(_projection.CurrentRank.NameKey));
			_currentXp.text = _localization.Get("career.work.current-xp", _projection.CurrentXp.ToString("N0", culture));
			_currentPay.text = _localization.Get("career.work.current-pay", FormatMoney(_projection.CurrentRank.PayMinorPerHour, culture));
			RefreshNextRank(culture);
			RefreshRankLadder(culture);
			RefreshGigList();
		}

		private void RefreshRankLadder(CultureInfo culture)
		{
			_rankLadder.Clear();

			if (_projection == null)
			{
				Label empty = CreateLabel("career-work-rank-ladder-empty", "text-secondary");
				empty.text = _localization.Get("profile.value.unavailable");
				_rankLadder.Add(empty);

				return;
			}

			foreach (CareerRankProjection rank in _projection.Ranks)
			{
				_rankLadder.Add(CreateRankCard(rank, culture));
			}
		}

		private VisualElement CreateRankCard(CareerRankProjection rank, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = RankCardPrefix + rank.Id.Value;
			card.AddToClassList("career-work-rank-card");
			card.EnableInClassList("career-work-rank-card--current", rank.IsCurrent);
			card.EnableInClassList("career-work-rank-card--next", rank.IsNext);

			Label title = CreateLabel(card.name + "-title", "text-primary");
			title.AddToClassList("career-work-rank-title");
			title.text = _localization.Get("career.work.rank.title", rank.Rank.ToString("N0", culture), _localization.Get(rank.NameKey));
			card.Add(title);

			Label status = CreateLabel(card.name + "-status", "text-secondary");
			status.AddToClassList("career-work-rank-status");
			status.text = _localization.Get(GetRankStatusKey(rank));
			card.Add(status);

			AddDetail(card, card.name + "-pay", "career.work.rank.pay", FormatMoney(rank.PayMinorPerHour, culture));
			AddRankRequirementDetail(
				card,
				card.name + "-xp",
				"career.work.rank.requirement.xp",
				rank.CurrentXp.ToString("N0", culture),
				rank.XpRequired.ToString("N0", culture),
				rank.XpRequirementMet);

			if (rank.MinPcRating > 0)
			{
				AddRankRequirementDetail(
					card,
					card.name + "-pc",
					"career.work.rank.requirement.pc",
					rank.CurrentPcRating.ToString("N0", culture),
					rank.MinPcRating.ToString("N0", culture),
					rank.PcRatingRequirementMet);
			}

			if (rank.MinKarma != 0)
			{
				AddRankRequirementDetail(
					card,
					card.name + "-karma",
					"career.work.rank.requirement.karma",
					rank.CurrentKarma.ToString("N0", culture),
					rank.MinKarma.ToString("N0", culture),
					rank.KarmaRequirementMet);
			}

			if (rank.TournamentWinsRequired > 0)
			{
				AddRankRequirementDetail(
					card,
					card.name + "-tournament",
					"career.work.rank.requirement.tournament",
					rank.CurrentTournamentWins.ToString("N0", culture),
					rank.TournamentWinsRequired.ToString("N0", culture),
					rank.TournamentWinsRequirementMet);
			}

			if (!string.IsNullOrWhiteSpace(rank.RequiredCourseNameKey))
			{
				string courseStatus = _localization.Get(rank.RequiredCourseCompleted
					? "career.work.course.completed"
					: "career.work.course.incomplete");
				AddDetail(
					card,
					card.name + "-course",
					"career.work.rank.requirement.course",
					_localization.Get(rank.RequiredCourseNameKey),
					courseStatus);
			}

			return card;
		}

		private static string GetRankStatusKey(CareerRankProjection rank)
		{
			if (rank.IsCurrent)
			{
				return "career.work.rank.status.current";
			}

			if (rank.IsReached)
			{
				return "career.work.rank.status.reached";
			}

			if (rank.IsNext)
			{
				return "career.work.rank.status.next";
			}

			return "career.work.rank.status.future";
		}

		private void AddRankRequirementDetail(
			VisualElement parent,
			string name,
			string key,
			string current,
			string required,
			bool isMet)
		{
			Label detail = CreateLabel(name, "text-secondary");
			detail.AddToClassList("career-work-detail");
			detail.text = _localization.Get(
				key,
				current,
				required,
				_localization.Get(isMet ? "career.work.requirement.met" : "career.work.requirement.unmet"));
			parent.Add(detail);
		}

		private void RefreshNextRank(CultureInfo culture)
		{
			_nextRequirements.Clear();

			if (_projection.NextRank == null)
			{
				_nextRank.text = _localization.Get("career.work.highest-rank");
				_promotionStatus.text = string.Empty;
				_promotionButton.text = _localization.Get(_promotionBusy
					? "career.work.promotion.busy"
					: "career.work.promotion.action");
				_promotionButton.SetEnabled(false);
				_promotionStatus.RemoveFromClassList("text-positive");
				_promotionStatus.RemoveFromClassList("text-warning");

				return;
			}

			CareerRankProjection nextRank = _projection.NextRank;
			_nextRank.text = _localization.Get("career.work.next-rank", _localization.Get(nextRank.NameKey));
			_promotionButton.text = _localization.Get(_promotionBusy
				? "career.work.promotion.busy"
				: "career.work.promotion.action");
			_promotionButton.SetEnabled(nextRank.IsAvailable && !_promotionBusy && !_disposed);
			AddDetail(_nextRequirements, "career-work-next-xp", "career.work.requirement.xp", nextRank.XpRequired.ToString("N0", culture));
			AddDetail(_nextRequirements, "career-work-next-pc", "career.work.requirement.pc", nextRank.MinPcRating.ToString("N0", culture));
			AddDetail(_nextRequirements, "career-work-next-karma", "career.work.requirement.karma", nextRank.MinKarma.ToString("N0", culture));
			AddDetail(_nextRequirements, "career-work-next-tournament", "career.work.requirement.tournament", nextRank.TournamentWinsRequired.ToString("N0", culture));

			if (!string.IsNullOrWhiteSpace(nextRank.RequiredCourseNameKey))
			{
				AddDetail(
					_nextRequirements,
					"career-work-next-course",
					"career.work.requirement.course",
					_localization.Get(nextRank.RequiredCourseNameKey));
				AddDetail(
					_nextRequirements,
					NextRequirementsName + "-course-progress",
					"career.work.requirement.course-progress",
					_localization.Get(nextRank.RequiredCourseCompleted
						? "career.work.course.completed"
						: "career.work.course.incomplete"),
					_localization.Get("career.work.course.completed"));

				if (!nextRank.RequiredCourseCompleted && nextRank.RequiredCourseId.HasValue)
				{
					Button courseSolution = new Button(() => OnCourseSolutionClicked(nextRank.RequiredCourseId.Value));
					courseSolution.name = NextRequirementsName + "-course-solution";
					courseSolution.AddToClassList("button");
					courseSolution.AddToClassList("button-secondary");
					courseSolution.text = _localization.Get("career.work.solution.course");
					_nextRequirements.Add(courseSolution);
				}
			}

			_promotionStatus.text = nextRank.IsAvailable
				? _localization.Get("career.work.status.promotion-ready")
				: _localization.Get(ActionCardView.GetFailureKey(nextRank.Failure));
			_promotionStatus.EnableInClassList("text-positive", nextRank.IsAvailable);
			_promotionStatus.EnableInClassList("text-warning", !nextRank.IsAvailable);
		}

		private void OnPromotionClicked()
		{
			if (_disposed || _promotionBusy || _projection == null || _projection.NextRank == null || !_projection.NextRank.IsAvailable)
			{
				return;
			}

			PromotionRequested?.Invoke(_projection.NextRank.Id);
		}

		private void RefreshGigList()
		{
			_gigList.Clear();

			if (_projection == null)
			{
				Label empty = CreateLabel("career-work-orders-empty", "text-secondary");
				empty.text = _localization.Get("profile.value.unavailable");
				_gigList.Add(empty);

				return;
			}

			foreach (CareerGigProjection gig in _projection.Gigs)
			{
				if ((_showAvailableOnly && !gig.IsAvailable) || !MatchesSearch(gig))
				{
					continue;
				}

				_gigList.Add(CreateGigCard(gig));
			}

			if (_gigList.childCount == 0)
			{
				Label empty = CreateLabel("career-work-orders-empty", "text-secondary");
				empty.text = _localization.Get("career.work.orders.empty");
				_gigList.Add(empty);
			}
		}

		private bool MatchesSearch(CareerGigProjection gig)
		{
			string searchTerm = _searchTerm.Trim();

			if (searchTerm.Length == 0)
			{
				return true;
			}

			if (ContainsSearchTerm(_localization.Get(gig.NameKey), searchTerm) ||
				ContainsSearchTerm(gig.Id.Value, searchTerm) ||
				ContainsSearchTerm(_localization.Get(gig.RequiredRankNameKey), searchTerm))
			{
				return true;
			}

			return !string.IsNullOrWhiteSpace(gig.RequiredSoftwareNameKey) &&
				ContainsSearchTerm(_localization.Get(gig.RequiredSoftwareNameKey), searchTerm);
		}

		private static bool ContainsSearchTerm(string value, string searchTerm)
		{
			return !string.IsNullOrEmpty(value) &&
				value.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private VisualElement CreateGigCard(CareerGigProjection gig)
		{
			VisualElement card = new VisualElement();
			card.name = GigCardPrefix + gig.Id.Value;
			card.AddToClassList("career-work-section");
			card.AddToClassList("career-work-gig-card");
			SharedUiComponents.AddCardBanner(card, "gig");
			card.AddToClassList("layout-column");

			Label title = CreateLabel(card.name + "-title", "text-title");
			title.text = _localization.Get(gig.NameKey);
			title.AddToClassList("career-work-gig-title");
			card.Add(title);
			CultureInfo culture = GetCulture(_locale);
			AddDetail(card, card.name + "-reward", "career.work.order.reward", FormatMoney(gig.RewardMinor, culture));
			AddDetail(card, card.name + "-xp", "career.work.order.xp", gig.RewardXp.ToString("N0", culture));
			AddDetail(card, card.name + "-duration", "career.work.order.duration", gig.DurationMinutes.ToString("N0", culture));
			AddDetail(card, card.name + "-energy", "career.work.order.energy", gig.EnergyCost.ToString("N0", culture));
			AddDetail(card, card.name + "-rank", "career.work.order.required-rank", _localization.Get(gig.RequiredRankNameKey));
			AddDetail(card, card.name + "-pc", "career.work.order.required-pc", gig.MinPcRating.ToString("N0", culture));

			if (!string.IsNullOrWhiteSpace(gig.RequiredSoftwareNameKey))
			{
				AddDetail(
					card,
					card.name + "-software",
					"career.work.order.required-software",
					_localization.Get(gig.RequiredSoftwareNameKey));
			}

			if (!gig.IsAvailable)
			{
				AddRequirementProgress(card, gig, culture);
			}

			Label status = CreateLabel(card.name + "-status", gig.IsAvailable ? "text-positive" : "text-warning");
			status.text = gig.IsAvailable
				? _localization.Get("career.work.status.available")
				: _localization.Get(ActionCardView.GetFailureKey(gig.Failure));
			card.Add(status);
			string solutionKey = GetSolutionKey(gig.Failure);

			if (!gig.IsAvailable && solutionKey != null)
			{
				Button solution = new Button(() => OnSolutionClicked(gig.Failure));
				solution.name = card.name + GigSolutionSuffix;
				solution.AddToClassList("button");
				solution.AddToClassList("button-secondary");
				solution.text = _localization.Get(solutionKey);
				card.Add(solution);
			}

			SharedUiComponents.ArrangeAsRow(card);

			return card;
		}

		private void AddRequirementProgress(VisualElement card, CareerGigProjection gig, CultureInfo culture)
		{
			switch (gig.Failure)
			{
				case RequirementFailure.RankTooLow:
					AddDetail(
						card,
						card.name + "-rank-progress",
						"career.work.order.rank-progress",
						_localization.Get(gig.CurrentRankNameKey),
						_localization.Get(gig.RequiredRankNameKey));
					break;
				case RequirementFailure.PcRatingTooLow:
					AddDetail(
						card,
						card.name + "-pc-progress",
						"career.work.order.pc-progress",
						gig.CurrentPcRating.ToString("N0", culture),
						gig.MinPcRating.ToString("N0", culture));
					break;
				case RequirementFailure.SoftwareMissing:
					if (!string.IsNullOrWhiteSpace(gig.RequiredSoftwareNameKey))
					{
						AddDetail(
							card,
						card.name + "-software-progress",
						"career.work.order.software-progress",
						_localization.Get(gig.RequiredSoftwareNameKey));
					}

					break;
				case RequirementFailure.EnergyTooLow:
					AddDetail(
						card,
						card.name + "-energy-progress",
						"career.work.order.energy-progress",
						gig.CurrentEnergy.ToString("N0", culture),
						gig.EnergyCost.ToString("N0", culture));
					break;
			}
		}

		private static string GetSolutionKey(RequirementFailure failure)
		{
			switch (failure)
			{
				case RequirementFailure.RankTooLow:
					return "career.work.solution.rank";
				case RequirementFailure.CourseMissing:
					return "career.work.solution.course";
				case RequirementFailure.PcRatingTooLow:
					return "career.work.solution.pc";
				case RequirementFailure.SoftwareMissing:
					return "career.work.solution.software";
				case RequirementFailure.EnergyTooLow:
				case RequirementFailure.SatietyTooLow:
				case RequirementFailure.SatietyTooHigh:
					return "career.work.solution.needs";
				default:
					return null;
			}
		}

		private void OnCourseSolutionClicked(ContentId courseId)
		{
			if (!_disposed && courseId.IsValid)
			{
				CourseRouteRequested?.Invoke(courseId);
			}
		}

		private void OnSolutionClicked(RequirementFailure failure)
		{
			if (_disposed)
			{
				return;
			}

			if (failure == RequirementFailure.RankTooLow || failure == RequirementFailure.CourseMissing)
			{
				ScrollView careerScroll = _root.parent as ScrollView;

				if (careerScroll != null)
				{
					careerScroll.ScrollTo(_nextRequirements);
				}

				return;
			}

			string routeId = GetSolutionRoute(failure);

			if (!string.IsNullOrWhiteSpace(routeId))
			{
				SolutionRouteRequested?.Invoke(routeId);
			}
		}

		private static string GetSolutionRoute(RequirementFailure failure)
		{
			switch (failure)
			{
				case RequirementFailure.PcRatingTooLow:
					return "classic.pc";
				case RequirementFailure.SoftwareMissing:
					return "classic.software";
				case RequirementFailure.EnergyTooLow:
				case RequirementFailure.SatietyTooLow:
				case RequirementFailure.SatietyTooHigh:
					return "classic.life";
				default:
					return null;
			}
		}

		private void AddDetail(VisualElement parent, string name, string key, string value)
		{
			Label detail = CreateLabel(name, "text-secondary");
			detail.AddToClassList("career-work-detail");
			detail.text = _localization.Get(key, value);
			parent.Add(detail);
		}

		private void AddDetail(VisualElement parent, string name, string key, string firstValue, string secondValue)
		{
			Label detail = CreateLabel(name, "text-secondary");
			detail.AddToClassList("career-work-detail");
			detail.text = _localization.Get(key, firstValue, secondValue);
			parent.Add(detail);
		}

		private void OnFilterClicked()
		{
			if (_disposed || _projection == null)
			{
				return;
			}

			_showAvailableOnly = !_showAvailableOnly;
			RefreshContent();
		}

		private void OnSearchChanged(ChangeEvent<string> change)
		{
			if (_disposed || _projection == null || change.target != _search)
			{
				return;
			}

			_searchTerm = change.newValue ?? string.Empty;
			RefreshGigList();
		}

		private string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return ((decimal)minorUnits / 100m).ToString("C2", numberFormat);
		}
	}
}