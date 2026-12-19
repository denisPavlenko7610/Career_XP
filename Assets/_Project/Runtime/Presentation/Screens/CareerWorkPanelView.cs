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
		public const string FilterName = "career-work-filter";
		public const string GigListName = "career-work-gig-list";
		public const string GigCardPrefix = "career-work-gig-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _currentRank;
		private readonly Label _currentXp;
		private readonly Label _currentPay;
		private readonly Label _nextRank;
		private readonly VisualElement _nextRequirements;
		private readonly Label _promotionStatus;
		private readonly Label _ordersTitle;
		private readonly Button _filter;
		private readonly VisualElement _gigList;
		private CareerWorkProjection _projection;
		private string _locale = "en";
		private bool _showAvailableOnly;
		private bool _disposed;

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
			rankSection.Add(_title);
			rankSection.Add(_currentRank);
			rankSection.Add(_currentXp);
			rankSection.Add(_currentPay);
			rankSection.Add(_nextRank);
			rankSection.Add(_nextRequirements);
			rankSection.Add(_promotionStatus);
			_root.Add(rankSection);

			VisualElement ordersSection = CreateSection("career-work-orders-section");
			_ordersTitle = CreateLabel("career-work-orders-title", "text-title");
			_ordersTitle.AddToClassList("career-work-title");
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

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_filter.clicked -= OnFilterClicked;
			_root.RemoveFromHierarchy();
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
			_ordersTitle.text = _localization.Get("career.work.orders.title");
			_filter.text = _localization.Get(_showAvailableOnly
				? "career.work.orders.filter-all"
				: "career.work.orders.filter-available");
			_filter.SetEnabled(_projection != null && !_disposed);

			if (_projection == null)
			{
				string unavailable = _localization.Get("profile.value.unavailable");
				_currentRank.text = _localization.Get("career.work.current-rank", unavailable);
				_currentXp.text = _localization.Get("career.work.current-xp", unavailable);
				_currentPay.text = _localization.Get("career.work.current-pay", unavailable);
				_nextRank.text = unavailable;
				_nextRequirements.Clear();
				_promotionStatus.text = string.Empty;
				RefreshGigList();

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_currentRank.text = _localization.Get("career.work.current-rank", _localization.Get(_projection.CurrentRank.NameKey));
			_currentXp.text = _localization.Get("career.work.current-xp", _projection.CurrentXp.ToString("N0", culture));
			_currentPay.text = _localization.Get("career.work.current-pay", FormatMoney(_projection.CurrentRank.PayMinorPerHour, culture));
			RefreshNextRank(culture);
			RefreshGigList();
		}

		private void RefreshNextRank(CultureInfo culture)
		{
			_nextRequirements.Clear();

			if (_projection.NextRank == null)
			{
				_nextRank.text = _localization.Get("career.work.highest-rank");
				_promotionStatus.text = string.Empty;
				_promotionStatus.RemoveFromClassList("text-positive");
				_promotionStatus.RemoveFromClassList("text-warning");

				return;
			}

			CareerRankProjection nextRank = _projection.NextRank;
			_nextRank.text = _localization.Get("career.work.next-rank", _localization.Get(nextRank.NameKey));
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
			}

			_promotionStatus.text = nextRank.IsAvailable
				? _localization.Get("career.work.status.promotion-ready")
				: _localization.Get(ActionCardView.GetFailureKey(nextRank.Failure));
			_promotionStatus.EnableInClassList("text-positive", nextRank.IsAvailable);
			_promotionStatus.EnableInClassList("text-warning", !nextRank.IsAvailable);
		}

		private void RefreshGigList()
		{
			_gigList.Clear();

			if (_projection == null)
			{
				Label empty = CreateLabel("career-work-orders-empty", "text-secondary");
				empty.text = _localization.Get("career.work.orders.empty");
				_gigList.Add(empty);

				return;
			}

			foreach (CareerGigProjection gig in _projection.Gigs)
			{
				if (_showAvailableOnly && !gig.IsAvailable)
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

		private VisualElement CreateGigCard(CareerGigProjection gig)
		{
			VisualElement card = new VisualElement();
			card.name = GigCardPrefix + gig.Id.Value;
			card.AddToClassList("career-work-section");
			card.AddToClassList("career-work-gig-card");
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

			Label status = CreateLabel(card.name + "-status", gig.IsAvailable ? "text-positive" : "text-warning");
			status.text = gig.IsAvailable
				? _localization.Get("career.work.status.available")
				: _localization.Get(ActionCardView.GetFailureKey(gig.Failure));
			status.AddToClassList("career-work-status");
			card.Add(status);

			return card;
		}

		private void AddDetail(VisualElement parent, string name, string key, string value)
		{
			Label detail = CreateLabel(name, "text-secondary");
			detail.AddToClassList("career-work-detail");
			detail.text = _localization.Get(key, value);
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

		private string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return ((decimal)minorUnits / 100m).ToString("C2", numberFormat);
		}
	}
}