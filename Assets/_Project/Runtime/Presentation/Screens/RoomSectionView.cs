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

		private const string SceneClassPrefix = "room-section-scene--";
		private const float DockClearance = 88f;

		private readonly ILocalizationService _localization;
		private readonly Action<RoomOption> _submitted;
		private readonly Action<RoomSection, RoomOptionKind> _solutionRequested;
		private readonly Action<RoomOptionKind> _kindSelected;
		private readonly Action<RoomOptionKind> _moreRequested;
		private readonly VisualElement _scene;
		private readonly VisualElement _sheet;
		private readonly DustMotesView _motes;
		private readonly Label _title;
		private readonly VisualElement _tabs;
		private readonly ScrollView _options;
		private readonly List<Button> _actions = new List<Button>();
		private GameSessionProjection _projection;
		private RoomOptionKind _kind;
		private string _sceneClass;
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
			_motes = new DustMotesView();
			_scene.Add(_motes);
			_sheet = RoomElements.CreateElement(this, "room-sheet");
			_sheet.pickingMode = PickingMode.Position;
			_title = RoomElements.CreateLabel(_sheet, TitleName, "room-sheet-title");
			_tabs = RoomElements.CreateElement(_sheet, "room-tabs");
			_options = new ScrollView(ScrollViewMode.Vertical);
			_options.AddToClassList("room-options");
			_options.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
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
			bool isSale = option.Kind == RoomOptionKind.HousingSale || option.Kind == RoomOptionKind.TransportSale;

			return OptionPrefix + option.Id.Value + (isSale ? "-sell" : string.Empty);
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
			style.display = DisplayStyle.Flex;
			_options.scrollOffset = Vector2.zero;
			Display(projection);
		}

		public void Close()
		{
			IsOpen = false;
			style.display = DisplayStyle.None;
			_actions.Clear();
			_options.Clear();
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
			Vector2 scrollOffset = _options.scrollOffset;
			_actions.Clear();
			_options.Clear();

			foreach (RoomOption option in RoomSectionMap.GetOptions(projection, _kind))
			{
				_options.Add(CreateOption(option, culture));
			}

			if (_kind != RoomOptionKind.Food && _kind != RoomOptionKind.Rest && _kind != RoomOptionKind.Deposit)
			{
				RoomOptionKind kind = _kind;
				RoomElements.CreateButton(_options.contentContainer, MoreButtonName, "room-more", () => _moreRequested(kind)).text =
					_localization.Get("room.more");
			}

			_options.scrollOffset = scrollOffset;
			SetBusy(_busy);

			if (!string.IsNullOrEmpty(focusedName)
				&& (focusedName.StartsWith(OptionPrefix, StringComparison.Ordinal) || focusedName.StartsWith(TabPrefix, StringComparison.Ordinal)))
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

		private VisualElement CreateOption(RoomOption option, CultureInfo culture)
		{
			string optionName = OptionName(option);
			VisualElement row = new VisualElement();
			row.name = optionName + "-row";
			row.AddToClassList("room-option");
			row.EnableInClassList("room-option--locked", !option.IsAvailable);
			AddPicture(row, option.Picture);
			VisualElement info = RoomElements.CreateElement(row, "room-option-info");
			RoomElements.CreateLabel(info, optionName + "-title", "room-option-title").text =
				option.Kind == RoomOptionKind.Deposit && option.NameKey == "room.bank.put"
					? _localization.Get(option.NameKey, RoomText.FormatMoney(-option.MoneyDeltaMinor, culture))
					: _localization.Get(option.NameKey);
			VisualElement facts = RoomElements.CreateElement(info, "room-option-facts");

			if (option.IsAvailable)
			{
				AddFacts(info, facts, option, culture);
				Button action = RoomElements.CreateButton(row, optionName, "room-option-action", () => Submit(option));
				action.text = GetActionText(option, culture);
				_actions.Add(action);

				return row;
			}

			string reasonKey = option.ReasonKey ?? RoomText.GetReasonKey(option.Failure);
			string reason = GetReason(option, reasonKey, culture);

			if (!RoomSectionMap.TryGetSolution(reasonKey, out RoomSection section, out RoomOptionKind kind)
				|| (section != RoomSection.Home && kind == _kind))
			{
				RoomElements.CreateLabel(facts, optionName + "-reason", "room-option-reason").text = reason;

				return row;
			}

			AddFacts(info, facts, option, culture);
			Button solution = RoomElements.CreateButton(
				row,
				optionName,
				"room-option-action",
				() => _solutionRequested(section, kind));
			solution.AddToClassList("room-option-action--locked");
			solution.text = reason;

			return row;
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

			long shortage = -option.MoneyDeltaMinor - _projection.Snapshot.MoneyMinor;

			return reasonKey == "room.need.money" && option.MoneyDeltaMinor < 0 && shortage > 0
				? _localization.Get("room.need.money.value", RoomText.FormatMoney(shortage, culture))
				: _localization.Get(reasonKey);
		}

		private string GetActionText(RoomOption option, CultureInfo culture)
		{
			switch (option.Kind)
			{
				case RoomOptionKind.HousingSale:
				case RoomOptionKind.TransportSale:
					return _localization.Get("room.sell");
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

			string money = RoomText.FormatMoney(Math.Abs(option.MoneyDeltaMinor), culture);

			return option.MoneyDeltaMinor > 0 ? "+" + money : money;
		}

		private void AddFacts(VisualElement info, VisualElement facts, RoomOption option, CultureInfo culture)
		{
			if (option.Kind >= RoomOptionKind.Deposit)
			{
				AddCityFacts(facts, option, culture);

				return;
			}

			if (option.IsTemporary)
			{
				AddFact(facts, null, _localization.Get("room.vacancy"), true);
			}

			if (option.DemandBps != RewardCalculator.NeutralMultiplierBps)
			{
				AddFact(
					facts,
					null,
					_localization.Get("room.demand", RoomText.FormatDemand(option.DemandBps, culture)),
					option.DemandBps > RewardCalculator.NeutralMultiplierBps);
			}

			if (!option.IsAvailable && option.MoneyDeltaMinor != 0)
			{
				string sign = option.MoneyDeltaMinor > 0 ? "+" : string.Empty;
				AddFact(facts, null, sign + RoomText.FormatMoney(Math.Abs(option.MoneyDeltaMinor), culture), false);
			}

			if (option.Kind == RoomOptionKind.Part)
			{
				AddFact(facts, null, _localization.Get("room.rating", option.RatingBefore, option.RatingAfter), true);
			}

			if (option.SatietyDelta > 0)
			{
				AddFact(facts, "food", "+" + option.SatietyDelta.ToString("N0", culture), true);
			}

			if (option.EnergyDelta > 0)
			{
				AddFact(facts, "energy", "+" + option.EnergyDelta.ToString("N0", culture), true);
			}

			if (option.DurationMinutes > 0)
			{
				AddFact(facts, "clock", RoomText.FormatDuration(_localization, option.DurationMinutes), false);
			}

			if (option.EnergyDelta < 0)
			{
				AddFact(facts, "energy", "−" + (-option.EnergyDelta).ToString("N0", culture), false);
			}

			if (option.IsAvailable && option.Xp > 0)
			{
				AddFact(facts, null, _localization.Get("room.xp", option.Xp.ToString("N0", culture)), false);
			}

			if (option.Progress >= 0f)
			{
				VisualElement track = RoomElements.CreateElement(info, "room-option-track");
				VisualElement fill = RoomElements.CreateElement(track, "room-goal-fill");
				fill.style.width = Length.Percent(100f * Mathf.Clamp01(option.Progress));
			}
		}

		private void AddCityFacts(VisualElement facts, RoomOption option, CultureInfo culture)
		{
			if (option.Kind == RoomOptionKind.Deposit || option.Kind == RoomOptionKind.Withdraw)
			{
				long deposit = _projection.Bank.DepositBalance.Cents;
				AddFact(
					facts,
					null,
					_localization.Get(
						"room.bank.change",
						RoomText.FormatMoney(deposit, culture),
						RoomText.FormatMoney(deposit - option.MoneyDeltaMinor, culture)),
					option.Kind == RoomOptionKind.Deposit);

				return;
			}

			if (option.MoneyDeltaMinor > 0)
			{
				AddFact(facts, null, "+" + RoomText.FormatMoney(option.MoneyDeltaMinor, culture), true);
			}
			else if (option.MoneyDeltaMinor < 0 && !option.IsAvailable)
			{
				AddFact(facts, null, RoomText.FormatMoney(-option.MoneyDeltaMinor, culture), false);
			}

			if (option.MonthlyMinor != 0 && option.Kind != RoomOptionKind.TransportSale)
			{
				string sign = option.MonthlyMinor > 0 ? "+" : "−";
				bool isBusiness = option.Kind == RoomOptionKind.Business || option.Kind == RoomOptionKind.BusinessUpgrade;
				AddFact(
					facts,
					null,
					_localization.Get(isBusiness ? "room.per_minute" : "room.per_month", sign + RoomText.FormatMoney(Math.Abs(option.MonthlyMinor), culture)),
					option.MonthlyMinor > 0);
			}

			if (option.EffectBps > 0 && option.Kind != RoomOptionKind.TransportSale)
			{
				string key = option.Kind == RoomOptionKind.Housing ? "room.rest_bonus" : "room.travel_bonus";
				AddFact(facts, null, _localization.Get(key, (option.EffectBps / 100m).ToString("0.##", culture)), true);
			}

			if (option.Level > 0)
			{
				AddFact(facts, null, _localization.Get("finance.business.level", option.Level, option.MaxLevel), false);
			}
		}

		private static void AddPicture(VisualElement row, string picture)
		{
			if (!picture.StartsWith(RoomOptionBuilder.ProgramPicturePrefix, StringComparison.Ordinal))
			{
				RoomElements.CreateElement(row, "room-option-picture").AddToClassList("room-item--" + picture);

				return;
			}

			ProgramPreviewView preview = new ProgramPreviewView();
			preview.AddToClassList("room-option-picture");
			preview.SetStyleIndex(int.Parse(
				picture.Substring(RoomOptionBuilder.ProgramPicturePrefix.Length),
				CultureInfo.InvariantCulture));
			row.Add(preview);
		}

		private static void AddFact(VisualElement parent, string icon, string text, bool isGain)
		{
			VisualElement fact = RoomElements.CreateElement(parent, "room-fact");
			fact.EnableInClassList("room-fact--gain", isGain);

			if (icon != null)
			{
				RoomElements.AddIcon(fact, icon);
			}

			RoomElements.CreateLabel(fact, null, "room-fact-text").text = text;
		}

		private static string GetTitleKey(RoomOptionKind kind)
		{
			switch (kind)
			{
				case RoomOptionKind.Food:
					return "room.food";
				case RoomOptionKind.Rest:
					return "room.rest";
				case RoomOptionKind.Course:
					return "room.study";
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
