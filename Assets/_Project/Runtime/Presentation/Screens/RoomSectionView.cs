using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomSectionView : VisualElement
	{
		public const string RootName = "room-section";
		public const string SceneName = "room-section-scene";
		public const string TitleName = "room-section-title";
		public const string TabPrefix = "room-tab-";
		public const string MoreButtonName = "room-more";
		public const string OptionPrefix = "room-option-";
		public const string FilterPrefix = "room-filter-";
		public const string FilterAllName = FilterPrefix + "all";
		public const string SummaryName = "room-summary";

		private const string SceneClassPrefix = "room-section-scene--";
		private const float DockClearance = 88f;

		private readonly ILocalizationService _localization;
		private readonly Action<RoomOption> _submitted;
		private readonly Action<RoomSection, RoomOptionKind> _solutionRequested;
		private readonly Action<RoomOptionKind> _kindSelected;
		private readonly Action<RoomOptionKind> _moreRequested;
		private readonly VisualElement _scene;
		private readonly VisualElement _shade;
		private readonly VisualElement _sheet;
		private readonly DustMotesView _motes;
		private readonly Label _title;
		private readonly VisualElement _tabs;
		private readonly VisualElement _summary;
		private readonly Label _summaryText;
		private readonly Label _summaryValue;
		private readonly VisualElement _summaryTrack;
		private readonly VisualElement _summaryFill;
		private readonly ScrollView _options;
		private readonly ScrollView _filters;
		private readonly List<Button> _actions = new List<Button>();
		private GameSessionProjection _projection;
		private RoomOptionKind _kind;
		private string _sceneClass;
		private string _shadeClass;
		private string _groupKey;
		private ContentId? _bestJobId;
		private bool _busy;

		public RoomSectionView(
			ILocalizationService localization,
			Action<RoomOption> submitted,
			Action<RoomOptionKind> kindSelected,
			Action<RoomSection, RoomOptionKind> solutionRequested,
			Action<RoomOptionKind> moreRequested)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_submitted = submitted ?? throw new ArgumentNullException(nameof(submitted));
			_kindSelected = kindSelected ?? throw new ArgumentNullException(nameof(kindSelected));
			_solutionRequested = solutionRequested ?? throw new ArgumentNullException(nameof(solutionRequested));
			_moreRequested = moreRequested ?? throw new ArgumentNullException(nameof(moreRequested));
			name = RootName;
			AddToClassList("room-section");
			_scene = RoomElements.CreateElement(this, "room-section-scene");
			_scene.name = SceneName;
			_shade = RoomLayers.Fill(_scene, "room-section-shade");
			_motes = new DustMotesView();
			_scene.Add(_motes);
			_sheet = RoomElements.CreateElement(this, "room-sheet");
			_sheet.pickingMode = PickingMode.Position;
			_title = RoomElements.CreateLabel(_sheet, TitleName, "room-sheet-title");
			_tabs = RoomElements.CreateElement(_sheet, "room-tabs");
			_summary = RoomElements.CreateElement(_sheet, "room-summary");
			_summary.name = SummaryName;
			VisualElement summaryLine = RoomElements.CreateElement(_summary, "room-summary-line");
			_summaryText = RoomElements.CreateLabel(summaryLine, null, "room-summary-text");
			_summaryValue = RoomElements.CreateLabel(summaryLine, null, "room-summary-value");
			_summaryTrack = RoomElements.CreateElement(_summary, "room-option-track");
			_summaryFill = RoomElements.CreateElement(_summaryTrack, "room-goal-fill");
			_filters = new ScrollView(ScrollViewMode.Horizontal);
			_filters.AddToClassList("room-filters");
			_filters.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			_filters.verticalScrollerVisibility = ScrollerVisibility.Hidden;
			_sheet.Add(_filters);
			_options = new ScrollView(ScrollViewMode.Vertical);
			_options.AddToClassList("room-options");
			_options.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			_options.verticalScrollerVisibility = ScrollerVisibility.Hidden;
			_sheet.Add(_options);
			style.display = DisplayStyle.None;
		}

		public bool IsOpen { get; private set; }

		public static string TabName(RoomOptionKind kind)
		{
			return TabPrefix + kind.ToString().ToLowerInvariant();
		}

		public static string OptionName(RoomOption option)
		{
			return OptionPrefix + option.Id.Value + (IsSale(option) ? "-sell" : string.Empty);
		}

		public void SetMotionEnabled(bool enabled)
		{
			_motes.SetMotionEnabled(enabled);
		}

		public void SetSafeBottom(float inset)
		{
			_sheet.style.paddingBottom = DockClearance + inset;
		}

		public void Open(GameSessionProjection projection, RoomOptionKind kind)
		{
			IsOpen = true;
			_kind = RoomSectionMap.GetListKind(kind);
			_groupKey = null;
			_filters.scrollOffset = Vector2.zero;
			style.display = DisplayStyle.Flex;
			_options.scrollOffset = Vector2.zero;
			Display(projection);
		}

		public void SetPhase(string phase)
		{
			string shadeClass = "room-shade--" + phase;
			if (_shadeClass == shadeClass)
			{
				return;
			}

			if (_shadeClass != null)
			{
				_shade.RemoveFromClassList(_shadeClass);
			}

			_shadeClass = shadeClass;
			_shade.AddToClassList(_shadeClass);
		}

		public void Close()
		{
			IsOpen = false;
			style.display = DisplayStyle.None;
			_actions.Clear();
			_options.Clear();
			_filters.Clear();
			_tabs.Clear();
		}

		public void Display(GameSessionProjection projection)
		{
			if (!IsOpen)
			{
				return;
			}

			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			string focusedName = (panel?.focusController?.focusedElement as VisualElement)?.name;
			CultureInfo culture = RoomText.GetCulture(_localization.CurrentLocale);
			SetScene();
			RefreshTabs();
			RefreshSummary(culture);
			RefreshFilters();
			Vector2 scrollOffset = _options.scrollOffset;
			_actions.Clear();
			_options.Clear();

			_bestJobId = _kind == RoomOptionKind.Work ? RoomOptionBuilder.GetBestJob(projection)?.Id : null;

			if (RoomSectionMap.IsShop(_kind))
			{
				AddCards(RoomSectionMap.GetOptions(projection, _kind, _groupKey), culture);
			}
			else
			{
				foreach (RoomOption option in RoomSectionMap.GetOptions(projection, _kind))
				{
					_options.Add(CreateRow(option, culture));
				}
			}

			if (RoomSectionMap.TryGetMoreKey(_kind, out string moreKey))
			{
				RoomOptionKind kind = _kind;
				RoomElements.CreateButton(_options.contentContainer, MoreButtonName, "room-more", () => _moreRequested(kind)).text =
					_localization.Get(moreKey);
			}

			_options.scrollOffset = scrollOffset;
			SetBusy(_busy);

			if (!string.IsNullOrEmpty(focusedName)
				&& (focusedName.StartsWith(OptionPrefix, StringComparison.Ordinal) || focusedName.StartsWith(TabPrefix, StringComparison.Ordinal)
					|| focusedName.StartsWith(FilterPrefix, StringComparison.Ordinal)))
			{
				this.Q<Button>(focusedName)?.Focus();
			}
		}

		public void SetBusy(bool isBusy)
		{
			_busy = isBusy;

			foreach (Button action in _actions)
			{
				action.SetEnabled(!isBusy);
			}
		}

		private void SetScene()
		{
			string sceneClass = SceneClassPrefix + _kind.ToString().ToLowerInvariant();

			if (_sceneClass == sceneClass)
			{
				return;
			}

			if (_sceneClass != null)
			{
				_scene.RemoveFromClassList(_sceneClass);
			}

			_sceneClass = sceneClass;
			_scene.AddToClassList(sceneClass);
		}

		private void RefreshTabs()
		{
			IReadOnlyList<RoomOptionKind> kinds = RoomSectionMap.GetKinds(RoomSectionMap.GetSection(_kind));
			bool hasTabs = kinds.Count > 1;
			_title.style.display = hasTabs ? DisplayStyle.None : DisplayStyle.Flex;
			_title.text = _localization.Get(GetTitleKey(_kind));
			_tabs.style.display = hasTabs ? DisplayStyle.Flex : DisplayStyle.None;
			_tabs.Clear();

			if (!hasTabs)
			{
				return;
			}

			foreach (RoomOptionKind kind in kinds)
			{
				Button tab = RoomElements.CreateButton(_tabs, TabName(kind), "room-tab", () => _kindSelected(kind));
				tab.text = _localization.Get(GetTitleKey(kind));
				tab.EnableInClassList("room-tab--selected", kind == _kind);
			}
		}

		private void RefreshSummary(CultureInfo culture)
		{
			RoomSummary summary = RoomSummaryBuilder.Get(_localization, _projection, _kind, culture);
			_summary.style.display = summary == null ? DisplayStyle.None : DisplayStyle.Flex;

			if (summary == null)
			{
				return;
			}

			_summaryText.text = summary.Text;
			_summaryValue.text = summary.Value;
			_summaryTrack.style.display = summary.Progress < 0f ? DisplayStyle.None : DisplayStyle.Flex;
			_summaryFill.style.width = Length.Percent(100f * Mathf.Clamp01(summary.Progress));
		}

		private void RefreshFilters()
		{
			Vector2 scrollOffset = _filters.scrollOffset;
			IReadOnlyList<string> groups = RoomSectionMap.GetGroupKeys(_kind);
			_filters.style.display = groups.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
			_filters.Clear();

			if (groups.Count == 0)
			{
				return;
			}

			AddFilter(FilterAllName, null, _localization.Get("room.filter.all"), null);

			foreach (string group in groups)
			{
				string suffix = group.Substring(group.LastIndexOf('.') + 1);
				AddFilter(FilterPrefix + suffix, group, _localization.Get(group), RoomSectionMap.GetGroupPicture(group));
			}

			_filters.scrollOffset = scrollOffset;

			if (_groupKey != null)
			{
				_filters.schedule.Execute(ScrollToSelectedFilter);
			}
		}

		private void ScrollToSelectedFilter()
		{
			Button selected = _filters.Q<Button>(className: "room-filter--selected");

			if (selected != null)
			{
				_filters.ScrollTo(selected);
			}
		}

		private void AddFilter(string filterName, string groupKey, string text, string picture)
		{
			Button filter = RoomElements.CreateButton(_filters.contentContainer, filterName, "room-filter", () => SelectGroup(groupKey));
			filter.EnableInClassList("room-filter--selected", groupKey == _groupKey);

			if (picture != null)
			{
				RoomElements.CreateElement(filter, "room-filter-picture").AddToClassList("room-item--" + picture);
			}

			RoomElements.CreateLabel(filter, null, "room-filter-text").text = text;
		}

		private void SelectGroup(string groupKey)
		{
			if (_groupKey == groupKey)
			{
				return;
			}

			_groupKey = groupKey;
			_options.scrollOffset = Vector2.zero;
			Display(_projection);
		}

		private void AddCards(IReadOnlyList<RoomOption> options, CultureInfo culture)
		{
			VisualElement grid = RoomElements.CreateElement(_options.contentContainer, "room-cards");
			Dictionary<ContentId, RoomCardView> cards = new Dictionary<ContentId, RoomCardView>();
			List<RoomOption> sales = new List<RoomOption>();

			foreach (RoomOption option in options)
			{
				if (IsSale(option))
				{
					sales.Add(option);

					continue;
				}

				RoomCardView card = CreateCard(option, culture);
				cards.Add(option.Id, card);
				grid.Add(card);
			}

			for (int index = 0; index < sales.Count; index++)
			{
				RoomOption sale = sales[index];

				if (!cards.TryGetValue(sale.Id, out RoomCardView card))
				{
					card = CreateCard(sale, culture);
					grid.Insert(0, card);
				}
				else
				{
					AddSale(card, sale, culture);
				}
			}
		}

		private RoomCardView CreateCard(RoomOption option, CultureInfo culture)
		{
			string optionName = OptionName(option);
			bool isSale = IsSale(option);
			RoomCardView card = new RoomCardView(optionName, option.Picture, GetTitle(option, culture));
			card.SetState(option.IsAvailable, option.IsOwned && (isSale || !option.IsAvailable));

			if (option.Tier > 0)
			{
				card.SetTier(option.Tier);
			}

			RoomOptionFact badge = RoomOptionFactBuilder.GetBadge(_localization, option, culture);

			if (badge != null)
			{
				card.SetBadge(badge);
			}

			foreach (RoomOptionFact fact in RoomOptionFactBuilder.GetCardFacts(_localization, option, culture))
			{
				card.AddFact(fact);
			}

			if (option.Progress >= 0f)
			{
				card.SetProgress(option.Progress);
			}

			if (isSale)
			{
				AddSale(card, option, culture);

				return card;
			}

			if (option.IsAvailable)
			{
				_actions.Add(card.AddAction(optionName, GetActionText(option, culture), () => Submit(option)));

				return card;
			}

			if (!option.IsOwned && option.MoneyDeltaMinor < 0)
			{
				card.SetPrice(RoomText.FormatPrice(-option.MoneyDeltaMinor, culture));
			}

			string reasonKey = option.ReasonKey ?? RoomText.GetReasonKey(option.Failure);
			string reason = GetReason(option, reasonKey, culture);

			if (!HasSolution(reasonKey, out RoomSection section, out RoomOptionKind kind))
			{
				card.SetReason(optionName + "-reason", reason);

				return card;
			}

			card.AddAction(optionName, reason, () => _solutionRequested(section, kind)).AddToClassList("room-option-action--locked");

			return card;
		}

		private void AddSale(RoomCardView card, RoomOption sale, CultureInfo culture)
		{
			Button action = card.AddAction(OptionName(sale), GetActionText(sale, culture), () => Submit(sale));
			action.AddToClassList("room-card-action--sell");
			_actions.Add(action);
		}

		private bool HasSolution(string reasonKey, out RoomSection section, out RoomOptionKind kind)
		{
			return RoomSectionMap.TryGetSolution(reasonKey, out section, out kind)
				&& (section == RoomSection.Home || kind != _kind);
		}

		private static bool IsSale(RoomOption option)
		{
			return option.Kind == RoomOptionKind.HousingSale || option.Kind == RoomOptionKind.TransportSale;
		}

		private VisualElement CreateRow(RoomOption option, CultureInfo culture)
		{
			string optionName = OptionName(option);
			VisualElement row = new VisualElement();
			row.name = optionName + "-row";
			row.AddToClassList("room-option");
			row.EnableInClassList("room-option--promotion", option.Kind == RoomOptionKind.Promotion);
			row.EnableInClassList("room-option--locked", !option.IsAvailable);
			RoomElements.CreateElement(row, "room-option-picture").AddToClassList("room-item--" + option.Picture);
			VisualElement info = RoomElements.CreateElement(row, "room-option-info");
			AddTags(info, option, culture);
			RoomElements.CreateLabel(info, optionName + "-title", "room-option-title").text = GetTitle(option, culture);
			VisualElement facts = RoomElements.CreateElement(info, "room-option-facts");

			if (option.IsAvailable)
			{
				AddFacts(facts, option, culture);
				Button action = RoomElements.CreateButton(row, optionName, "room-option-action", () => Submit(option));
				action.text = GetActionText(option, culture);
				_actions.Add(action);

				return row;
			}

			string reasonKey = option.ReasonKey ?? RoomText.GetReasonKey(option.Failure);
			string reason = GetReason(option, reasonKey, culture);

			if (!HasSolution(reasonKey, out RoomSection section, out RoomOptionKind kind))
			{
				RoomElements.CreateLabel(facts, optionName + "-reason", "room-option-reason").text = reason;

				return row;
			}

			AddFacts(facts, option, culture);
			Button solution = RoomElements.CreateButton(
				row,
				optionName,
				"room-option-action",
				() => _solutionRequested(section, kind));
			solution.AddToClassList("room-option-action--locked");
			solution.text = reason;

			return row;
		}

		private string GetTitle(RoomOption option, CultureInfo culture)
		{
			if (option.Kind == RoomOptionKind.Promotion)
			{
				return _localization.Get("room.promote", _localization.Get(option.NameKey));
			}

			return option.Kind == RoomOptionKind.Deposit && option.NameKey == "room.bank.put"
				? _localization.Get(option.NameKey, RoomText.FormatMoney(-option.MoneyDeltaMinor, culture))
				: _localization.Get(option.NameKey);
		}

		private void Submit(RoomOption option)
		{
			if (!_busy)
			{
				_submitted(option);
			}
		}

		private string GetReason(RoomOption option, string reasonKey, CultureInfo culture)
		{
			if (reasonKey == "room.need.pc" && option.RequiredRating > 0)
			{
				return _localization.Get("room.need.pc.value", option.RequiredRating);
			}

			if (option.FromYear > 0 && reasonKey == "room.goods.year")
			{
				return _localization.Get(reasonKey, option.FromYear);
			}

			long shortage = -option.MoneyDeltaMinor - _projection.Snapshot.MoneyMinor;

			return reasonKey == "room.need.money" && option.MoneyDeltaMinor < 0 && shortage > 0
				? _localization.Get("room.need.money.value", RoomText.FormatPrice(shortage, culture))
				: _localization.Get(reasonKey);
		}

		private string GetActionText(RoomOption option, CultureInfo culture)
		{
			switch (option.Kind)
			{
				case RoomOptionKind.HousingSale:
				case RoomOptionKind.TransportSale:
					return _localization.Get("room.sell") + "\n+" + RoomText.FormatMoney(option.MoneyDeltaMinor, culture);
				case RoomOptionKind.Deposit:
					return _localization.Get("room.act.put");
				case RoomOptionKind.Withdraw:
					return _localization.Get("room.act.take");
				case RoomOptionKind.Tournament:
					return _localization.Get(option.ActionKey);
				case RoomOptionKind.BusinessUpgrade:
					return _localization.Get("room.act.upgrade") + "\n" + RoomText.FormatPrice(-option.MoneyDeltaMinor, culture);
				case RoomOptionKind.Promotion:
					return _localization.Get(option.ActionKey);
				case RoomOptionKind.Work:
				case RoomOptionKind.Gig:
					return _localization.Get(option.ActionKey) + "\n+" + RoomText.FormatMoney(option.MoneyDeltaMinor, culture);
				case RoomOptionKind.Course:
					return _localization.Get("room.act.study");
				case RoomOptionKind.CourseBuy when option.MoneyDeltaMinor == 0:
					return _localization.Get("room.act.start");
				case RoomOptionKind.Rest when option.MoneyDeltaMinor == 0:
					return _localization.Get("room.act.rest");
				case RoomOptionKind.Housing when option.MoneyDeltaMinor == 0:
					return _localization.Get(option.ActionKey);
			}

			if (option.MoneyDeltaMinor == 0)
			{
				return _localization.Get("room.free");
			}

			return option.MoneyDeltaMinor > 0
				? "+" + RoomText.FormatMoney(option.MoneyDeltaMinor, culture)
				: RoomText.FormatPrice(-option.MoneyDeltaMinor, culture);
		}

		private void AddTags(VisualElement info, RoomOption option, CultureInfo culture)
		{
			bool isRecommended = option.IsAvailable && _bestJobId.HasValue && option.Id == _bestJobId.Value;
			bool hasDemand = option.DemandBps != RewardCalculator.NeutralMultiplierBps;

			if (!isRecommended && !option.IsTemporary && !hasDemand)
			{
				return;
			}

			VisualElement tags = RoomElements.CreateElement(info, "room-tags");

			if (isRecommended)
			{
				AddTag(tags, _localization.Get("room.recommended"), "room-tag--best");
			}

			if (option.IsTemporary)
			{
				AddTag(tags, _localization.Get("room.vacancy"), "room-tag--temporary");
			}

			if (hasDemand)
			{
				AddTag(
					tags,
					_localization.Get("room.demand", RoomText.FormatDemand(option.DemandBps, culture)),
					option.DemandBps > RewardCalculator.NeutralMultiplierBps ? "room-tag--up" : "room-tag--down");
			}
		}

		private void AddFacts(VisualElement facts, RoomOption option, CultureInfo culture)
		{
			if (option.Kind == RoomOptionKind.Deposit || option.Kind == RoomOptionKind.Withdraw)
			{
				if (option.NameKey != "room.bank.put" && option.MoneyDeltaMinor != 0)
				{
					RoomElements.AddFact(
						facts,
						new RoomOptionFact(null, RoomText.FormatMoney(Math.Abs(option.MoneyDeltaMinor), culture), false));
				}

				return;
			}

			foreach (RoomOptionFact fact in RoomOptionFactBuilder.GetWorkFacts(_localization, option, culture))
			{
				RoomElements.AddFact(facts, fact);
			}
		}

		private static void AddTag(VisualElement parent, string text, string className)
		{
			Label tag = RoomElements.CreateLabel(parent, null, "room-tag");
			tag.AddToClassList(className);
			tag.text = text;
		}

		private static string GetTitleKey(RoomOptionKind kind)
		{
			switch (kind)
			{
				case RoomOptionKind.Food:
					return "room.food";
				case RoomOptionKind.Rest:
					return "room.rest";
				case RoomOptionKind.Goods:
					return "room.goods";
				case RoomOptionKind.Tournament:
					return "room.goal.tournament";
				case RoomOptionKind.Course:
					return "room.courses";
				case RoomOptionKind.Part:
					return "room.hardware";
				case RoomOptionKind.Software:
					return "room.software";
				case RoomOptionKind.Deposit:
					return "room.bank";
				case RoomOptionKind.Housing:
					return "room.housing";
				case RoomOptionKind.Transport:
					return "room.transport";
				case RoomOptionKind.Business:
					return "room.business";
				default:
					return "room.work";
			}
		}
	}
}
