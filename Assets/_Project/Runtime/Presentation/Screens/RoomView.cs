using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomView : IDisposable
	{
		public const string RootName = "room";
		public const string MoneyName = "room-money";
		public const string TimeName = "room-time";
		public const string SatietyName = "room-satiety";
		public const string EnergyName = "room-energy";
		public const string MenuButtonName = "room-menu";
		public const string WorkButtonName = "room-work";
		public const string FoodButtonName = "room-food";
		public const string RestButtonName = "room-rest";
		public const string CityButtonName = "room-city";
		public const string GoalButtonName = "room-goal";
		public const string PrimaryButtonName = "room-primary";
		public const string SheetName = "room-sheet";
		public const string SheetTitleName = "room-sheet-title";
		public const string SheetCloseName = "room-sheet-close";
		public const string SheetConfirmName = "room-sheet-confirm";
		public const string WorkTabName = "room-tab-work";
		public const string StudyTabName = "room-tab-study";
		public const string PcTabName = "room-tab-pc";
		public const string SoftwareTabName = "room-tab-software";
		public const string MoreButtonName = "room-more";
		public const string OptionPrefix = "room-option-";
		public const string BankButtonName = "city-bank";
		public const string HouseButtonName = "city-house";
		public const string ShopButtonName = "city-shop";
		public const string GarageButtonName = "city-garage";

		private const float TopInset = 72f;
		private const float BottomInset = 24f;

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly RoomSceneView _scene;
		private readonly CitySceneView _city;
		private readonly Button _goal;
		private readonly Label _money;
		private readonly Label _time;
		private readonly NeedRingView _satietyRing;
		private readonly NeedRingView _energyRing;
		private readonly Label _satiety;
		private readonly Label _energy;
		private readonly VisualElement _bottom;
		private readonly Label _goalTitle;
		private readonly Label _goalValue;
		private readonly VisualElement _goalFill;
		private readonly Button _primary;
		private readonly VisualElement _shade;
		private readonly VisualElement _sheet;
		private readonly Label _sheetTitle;
		private readonly VisualElement _tabs;
		private readonly Dictionary<RoomOptionKind, Button> _tabButtons = new Dictionary<RoomOptionKind, Button>();
		private readonly ScrollView _options;
		private readonly Button _confirm;
		private readonly Dictionary<Label, string> _localizedLabels = new Dictionary<Label, string>();
		private readonly Dictionary<Button, string> _localizedButtons = new Dictionary<Button, string>();
		private GameSessionProjection _projection;
		private RoomOption _recommended;
		private RoomOption _selected;
		private RoomOptionKind? _openKind;
		private Guid _operationId;
		private bool _commandBusy;
		private bool _disposed;

		public RoomView(ILocalizationService localization)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("room");
			_scene = new RoomSceneView();
			_root.Add(_scene);
			_city = new CitySceneView();
			_root.Add(_city);
			AddBuilding(BankButtonName, "bank", "room.bank", RoomOptionKind.Deposit, new Vector2(100f, 368f), new Vector2(190f, 560f));
			AddBuilding(HouseButtonName, "house", "room.housing", RoomOptionKind.Housing, new Vector2(292f, 368f), new Vector2(490f, 560f));
			AddBuilding(ShopButtonName, "shop", "room.business", RoomOptionKind.Business, new Vector2(100f, 594f), new Vector2(790f, 560f));
			AddBuilding(GarageButtonName, "garage", "room.transport", RoomOptionKind.Transport, new Vector2(292f, 594f), new Vector2(1090f, 560f));
			AddHotspot(CityButtonName, "city", "room.city", new Vector2(124f, 262f), new Vector2(626f, 316f), () => ShowCity(true));
			AddHotspot(FoodButtonName, "food", "room.food", new Vector2(66f, 350f), new Vector2(116f, 298f), () => OpenSheet(RoomOptionKind.Food));
			AddHotspot(WorkButtonName, "work", "room.work", new Vector2(322f, 368f), new Vector2(992f, 290f), () => OpenSheet(RoomOptionKind.Work));
			AddHotspot(RestButtonName, "rest", "room.rest", new Vector2(120f, 566f), new Vector2(430f, 430f), () => OpenSheet(RoomOptionKind.Rest));
			_scene.MakeInteractive("window", () => ShowCity(true));
			_scene.MakeInteractive("desk", () => OpenSheet(RoomOptionKind.Work));
			_scene.MakeInteractive("hero", () => OpenSheet(RoomOptionKind.Work));
			_scene.MakeInteractive("fridge", () => OpenSheet(RoomOptionKind.Food));
			_scene.MakeInteractive("bed", () => OpenSheet(RoomOptionKind.Rest));

			VisualElement top = CreateElement(_root, "room-top");
			VisualElement wallet = CreateElement(top, "room-wallet");
			_money = CreateLabel(wallet, MoneyName, "room-money");
			_time = CreateLabel(wallet, TimeName, "room-time");
			CreateElement(top, "room-top-spacer");
			_satietyRing = AddNeed(top, SatietyName, "food", new Color32(169, 226, 178, 255), RoomOptionKind.Food, out _satiety);
			_energyRing = AddNeed(top, EnergyName, "energy", new Color32(243, 189, 118, 255), RoomOptionKind.Rest, out _energy);
			Button menu = CreateButton(top, MenuButtonName, "room-menu", () => MenuRequested?.Invoke());
			AddIcon(menu, "settings");

			_bottom = CreateElement(_root, "room-bottom");
			_goal = CreateButton(_bottom, GoalButtonName, "room-goal", () => ProfileRequested?.Invoke());
			VisualElement goalRow = CreateElement(_goal, "room-goal-row");
			_goalTitle = CreateLabel(goalRow, "room-goal-title", "room-goal-title");
			_goalValue = CreateLabel(goalRow, "room-goal-value", "room-goal-value");
			_goalFill = CreateElement(CreateElement(_goal, "room-goal-track"), "room-goal-fill");
			_primary = CreateButton(_bottom, PrimaryButtonName, "room-cta", OnPrimaryClicked);
			_bottom.RegisterCallback<GeometryChangedEvent>(change => UpdateInsets());

			_shade = CreateElement(_root, "room-shade");
			_shade.pickingMode = PickingMode.Position;
			_shade.RegisterCallback<ClickEvent>(click => CloseSheet());
			_sheet = CreateElement(_root, "room-sheet");
			_sheet.name = SheetName;
			_sheet.pickingMode = PickingMode.Position;
			VisualElement sheetHeader = CreateElement(_sheet, "room-sheet-header");
			_sheetTitle = CreateLabel(sheetHeader, SheetTitleName, "room-sheet-title");
			Button close = CreateButton(sheetHeader, SheetCloseName, "room-sheet-close", () => CloseSheet());
			close.text = "×";
			_tabs = CreateElement(_sheet, "room-tabs");
			AddTab(WorkTabName, "room.work", RoomOptionKind.Work);
			AddTab(StudyTabName, "room.study", RoomOptionKind.Course);
			AddTab(PcTabName, "room.pc", RoomOptionKind.Part);
			AddTab(SoftwareTabName, "room.software", RoomOptionKind.Software);
			_options = new ScrollView(ScrollViewMode.Vertical);
			_options.AddToClassList("room-options");
			_options.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			_sheet.Add(_options);
			_confirm = CreateButton(_sheet, SheetConfirmName, "room-cta", OnConfirmClicked);
			CloseSheet();
			ShowCity(false);
			RefreshLocalizedText();
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public event Action<ContentId> GigSubmitted;

		public event Action<ContentId> PromotionSubmitted;

		public event Action<ContentId> CoursePurchaseSubmitted;

		public event Action<ContentId> CourseStudySubmitted;

		public event Action<ContentId> PartPurchaseSubmitted;

		public event Action<ContentId> SoftwarePurchaseSubmitted;

		public event Action MenuRequested;

		public event Action CityRequested;

		public event Action<BankTransferCommand> BankTransferSubmitted;

		public event Action<PropertyPanelAction> PropertyRequested;

		public event Action<BusinessPanelAction> BusinessRequested;

		public event Action ProfileRequested;

		public event Action StudyRequested;

		public event Action PcRequested;

		public event Action SoftwareRequested;

		public VisualElement Root
		{
			get { return _root; }
		}

		public bool IsSheetOpen
		{
			get { return _openKind.HasValue; }
		}

		public bool IsCityShown { get; private set; }

		public static string OptionName(ContentId id)
		{
			return OptionPrefix + id.Value;
		}

		public static string OptionName(RoomOption option)
		{
			bool isSale = option.Kind == RoomOptionKind.HousingSale || option.Kind == RoomOptionKind.TransportSale;

			return OptionName(option.Id) + (isSale ? "-sell" : string.Empty);
		}

		public void ShowCity(bool isShown)
		{
			CloseSheet();
			IsCityShown = isShown;
			_scene.style.display = isShown ? DisplayStyle.None : DisplayStyle.Flex;
			_city.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
			_goal.style.display = isShown ? DisplayStyle.None : DisplayStyle.Flex;
			_bottom.EnableInClassList("room-bottom--city", isShown);
			RefreshButtons();
		}

		public bool GoBack()
		{
			if (CloseSheet())
			{
				return true;
			}

			if (!IsCityShown)
			{
				return false;
			}

			ShowCity(false);

			return true;
		}

		public void Display(GameSessionProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			Refresh();
		}

		public void Clear()
		{
			_projection = null;
			_operationId = Guid.Empty;
			_commandBusy = false;
			ShowCity(false);
			Refresh();
		}

		public void SetBusy(Guid operationId, bool busy)
		{
			if (!busy && operationId != Guid.Empty && operationId == _operationId)
			{
				_operationId = Guid.Empty;
				RefreshButtons();
			}
		}

		public void SetCommandBusy(bool busy)
		{
			_commandBusy = busy;
			RefreshButtons();
		}

		public bool CloseSheet()
		{
			bool wasOpen = _openKind.HasValue;
			_openKind = null;
			_selected = null;
			_sheet.style.display = DisplayStyle.None;
			_shade.style.display = DisplayStyle.None;
			_bottom.style.display = DisplayStyle.Flex;

			return wasOpen;
		}

		public void OpenSheet(RoomOptionKind kind)
		{
			if (_disposed || _projection == null)
			{
				return;
			}

			_openKind = kind == RoomOptionKind.Gig
				? RoomOptionKind.Work
				: kind == RoomOptionKind.CourseBuy ? RoomOptionKind.Course : kind;
			_selected = null;
			_sheet.style.display = DisplayStyle.Flex;
			_shade.style.display = DisplayStyle.Flex;
			_bottom.style.display = DisplayStyle.None;
			_options.scrollOffset = Vector2.zero;
			RefreshSheet();
			_confirm.Focus();
		}

		public void RefreshLocalizedText()
		{
			foreach (KeyValuePair<Label, string> label in _localizedLabels)
			{
				label.Key.text = _localization.Get(label.Value);
			}

			foreach (KeyValuePair<Button, string> button in _localizedButtons)
			{
				button.Key.text = _localization.Get(button.Value);
			}

			Refresh();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			ActionSubmitted = null;
			GigSubmitted = null;
			PromotionSubmitted = null;
			CoursePurchaseSubmitted = null;
			CourseStudySubmitted = null;
			PartPurchaseSubmitted = null;
			SoftwarePurchaseSubmitted = null;
			MenuRequested = null;
			CityRequested = null;
			BankTransferSubmitted = null;
			PropertyRequested = null;
			BusinessRequested = null;
			ProfileRequested = null;
			StudyRequested = null;
			PcRequested = null;
			SoftwareRequested = null;
			_root.RemoveFromHierarchy();
		}

		private bool IsBusy
		{
			get { return _commandBusy || _operationId != Guid.Empty; }
		}

		private void Refresh()
		{
			if (_projection == null)
			{
				_recommended = null;
				_money.text = string.Empty;
				_time.text = string.Empty;
				_primary.text = string.Empty;
				_primary.SetEnabled(false);

				return;
			}

			CultureInfo culture = GetCulture(_localization.CurrentLocale);
			GameSnapshot snapshot = _projection.Snapshot;
			long day = snapshot.TotalMinutes / GameCalendar.MinutesPerDay + 1;
			int minuteOfDay = (int)(snapshot.TotalMinutes % GameCalendar.MinutesPerDay);
			int hour = minuteOfDay / GameCalendar.MinutesPerHour;
			_money.text = FormatMoney(snapshot.MoneyMinor, culture);
			_time.text = _localization.Get("room.time", day, hour, minuteOfDay % GameCalendar.MinutesPerHour);
			_scene.SetHour(hour);
			_scene.SetStage(RoomSceneView.GetStage(GetRankIndex()));
			_satietyRing.SetValue(snapshot.Satiety);
			_satiety.text = snapshot.Satiety.ToString("N0", culture);
			_energyRing.SetValue(snapshot.Energy);
			_energy.text = snapshot.Energy.ToString("N0", culture);
			_recommended = RoomOptionBuilder.GetRecommended(_projection);
			RefreshGoal(culture);

			if (_openKind.HasValue)
			{
				RefreshSheet();
			}

			RefreshButtons();
		}

		private int GetRankIndex()
		{
			CareerWorkProjection career = _projection.CareerWork;

			if (career == null)
			{
				return 0;
			}

			for (int index = 0; index < career.Ranks.Count; index++)
			{
				if (career.Ranks[index].Id == career.CurrentRank.Id)
				{
					return index;
				}
			}

			return 0;
		}

		private void RefreshGoal(CultureInfo culture)
		{
			CareerWorkProjection career = _projection.CareerWork;
			CareerRankProjection next = career?.NextRank;

			if (next == null)
			{
				_goalTitle.text = career == null ? string.Empty : _localization.Get(career.CurrentRank.NameKey);
				_goalValue.text = string.Empty;
				_goalFill.style.width = Length.Percent(100f);

				return;
			}

			long required = Math.Max(1L, next.XpRequired);
			_goalTitle.text = _localization.Get("room.goal", _localization.Get(next.NameKey));
			_goalValue.text = career.CurrentXp < required || next.IsAvailable
				? _localization.Get("shell.goal.xp", career.CurrentXp.ToString("N0", culture), required.ToString("N0", culture))
				: _localization.Get(GetReasonKey(next.Failure));
			_goalFill.style.width = Length.Percent(100f * Math.Min(1f, (float)career.CurrentXp / required));
		}

		private void RefreshSheet()
		{
			RoomOptionKind kind = _openKind.GetValueOrDefault();
			bool isDesk = _tabButtons.ContainsKey(kind);
			_sheetTitle.text = kind == RoomOptionKind.Deposit
				? _localization.Get("room.bank.title", FormatMoney(_projection.Bank.DepositBalance.Cents, GetCulture(_localization.CurrentLocale)))
				: _localization.Get(GetTitleKey(kind));
			_tabs.style.display = isDesk ? DisplayStyle.Flex : DisplayStyle.None;

			foreach (KeyValuePair<RoomOptionKind, Button> tab in _tabButtons)
			{
				tab.Value.EnableInClassList("room-tab--selected", tab.Key == kind);
			}

			IReadOnlyList<RoomOption> options = GetOptions(kind);
			RoomOption selected = null;

			foreach (RoomOption option in options)
			{
				if (_selected != null && OptionName(option) == OptionName(_selected))
				{
					selected = option;
				}
			}

			_selected = selected ?? GetDefaultOption(kind, options);
			CultureInfo culture = GetCulture(_localization.CurrentLocale);
			Vector2 scrollOffset = _options.scrollOffset;
			_options.Clear();

			foreach (RoomOption option in options)
			{
				_options.Add(CreateOption(option, culture));
			}

			if (kind != RoomOptionKind.Work && kind != RoomOptionKind.Food && kind != RoomOptionKind.Rest && kind != RoomOptionKind.Deposit)
			{
				Button more = new Button(OnMoreClicked);
				more.name = MoreButtonName;
				more.AddToClassList("room-more");
				more.text = _localization.Get("room.more");
				_options.Add(more);
			}

			_options.scrollOffset = scrollOffset;
			RefreshButtons();
		}

		private static RoomOption GetDefaultOption(RoomOptionKind kind, IReadOnlyList<RoomOption> options)
		{
			if (kind >= RoomOptionKind.Deposit)
			{
				foreach (RoomOption option in options)
				{
					if (option.IsAvailable)
					{
						return option;
					}
				}
			}

			return options.Count > 0 ? options[0] : null;
		}

		private IReadOnlyList<RoomOption> GetOptions(RoomOptionKind kind)
		{
			switch (kind)
			{
				case RoomOptionKind.Food:
					return RoomOptionBuilder.GetFood(_projection);
				case RoomOptionKind.Rest:
					return RoomOptionBuilder.GetRest(_projection);
				case RoomOptionKind.Course:
					return RoomOptionBuilder.GetStudy(_projection);
				case RoomOptionKind.Part:
					return RoomOptionBuilder.GetParts(_projection);
				case RoomOptionKind.Software:
					return RoomOptionBuilder.GetSoftware(_projection);
				case RoomOptionKind.Deposit:
					return RoomOptionBuilder.GetBank(_projection);
				case RoomOptionKind.Housing:
					return RoomOptionBuilder.GetHousing(_projection);
				case RoomOptionKind.Transport:
					return RoomOptionBuilder.GetTransport(_projection);
				case RoomOptionKind.Business:
					return RoomOptionBuilder.GetBusinesses(_projection);
				default:
					return RoomOptionBuilder.GetWork(_projection);
			}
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
					return "room.pc";
				case RoomOptionKind.Software:
					return "room.software";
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

		private void OnMoreClicked()
		{
			switch (_openKind.GetValueOrDefault())
			{
				case RoomOptionKind.Course:
					StudyRequested?.Invoke();

					break;
				case RoomOptionKind.Part:
					PcRequested?.Invoke();

					break;
				case RoomOptionKind.Software:
					SoftwareRequested?.Invoke();

					break;
				case RoomOptionKind.Housing:
				case RoomOptionKind.Transport:
				case RoomOptionKind.Business:
					CityRequested?.Invoke();

					break;
			}
		}

		private VisualElement CreateOption(RoomOption option, CultureInfo culture)
		{
			Button row = new Button(() => Select(option));
			row.name = OptionName(option);
			row.AddToClassList("room-option");
			row.EnableInClassList("room-option--selected", _selected != null && row.name == OptionName(_selected));
			row.EnableInClassList("room-option--locked", !option.IsAvailable);
			AddPicture(row, option.Picture);
			VisualElement info = CreateElement(row, "room-option-info");
			CreateLabel(info, row.name + "-title", "room-option-title").text =
				option.Kind == RoomOptionKind.Deposit && option.NameKey == "room.bank.put"
					? _localization.Get(option.NameKey, FormatMoney(-option.MoneyDeltaMinor, culture))
					: _localization.Get(option.NameKey);
			VisualElement facts = CreateElement(info, "room-option-facts");

			if (!option.IsAvailable)
			{
				CreateLabel(facts, row.name + "-reason", "room-option-reason").text =
					_localization.Get(option.ReasonKey ?? GetReasonKey(option.Failure));

				return row;
			}

			if (option.Kind >= RoomOptionKind.Deposit)
			{
				AddCityFacts(facts, option, culture);

				return row;
			}

			if (option.Kind >= RoomOptionKind.Course)
			{
				AddUpgradeFacts(info, facts, option, culture);

				return row;
			}

			if (option.SatietyDelta > 0)
			{
				AddFact(facts, "food", "+" + option.SatietyDelta.ToString("N0", culture), true);
			}

			if (option.EnergyDelta > 0)
			{
				AddFact(facts, "energy", "+" + option.EnergyDelta.ToString("N0", culture), true);
			}

			if (option.MoneyDeltaMinor > 0)
			{
				AddFact(facts, null, "+" + FormatMoney(option.MoneyDeltaMinor, culture), true);
			}
			else if (option.Kind == RoomOptionKind.Food || option.MoneyDeltaMinor < 0)
			{
				AddFact(
					facts,
					null,
					option.MoneyDeltaMinor == 0 ? _localization.Get("room.free") : FormatMoney(-option.MoneyDeltaMinor, culture),
					false);
			}

			AddFact(facts, "clock", FormatDuration(option.DurationMinutes), false);

			if (option.EnergyDelta < 0)
			{
				AddFact(facts, "energy", "−" + (-option.EnergyDelta).ToString("N0", culture), false);
			}

			return row;
		}

		private void AddUpgradeFacts(VisualElement info, VisualElement facts, RoomOption option, CultureInfo culture)
		{
			if (option.Kind == RoomOptionKind.Part)
			{
				AddFact(facts, null, _localization.Get("room.rating", option.RatingBefore, option.RatingAfter), true);
			}

			if (option.Kind == RoomOptionKind.Course || option.Kind == RoomOptionKind.CourseBuy)
			{
				AddFact(facts, null, "+" + option.Xp.ToString("N0", culture) + " XP", true);
				AddFact(facts, "clock", FormatDuration(option.DurationMinutes), false);
			}

			if (option.MoneyDeltaMinor < 0)
			{
				AddFact(facts, null, FormatMoney(-option.MoneyDeltaMinor, culture), false);
			}

			if (option.Kind == RoomOptionKind.CourseBuy && option.MoneyDeltaMinor == 0)
			{
				AddFact(facts, null, _localization.Get("room.free"), false);
			}

			if (option.Progress >= 0f)
			{
				VisualElement fill = CreateElement(CreateElement(info, "room-option-track"), "room-goal-fill");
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
					_localization.Get("room.bank.change", FormatMoney(deposit, culture), FormatMoney(deposit - option.MoneyDeltaMinor, culture)),
					option.Kind == RoomOptionKind.Deposit);

				return;
			}

			if (option.MoneyDeltaMinor > 0)
			{
				AddFact(facts, null, "+" + FormatMoney(option.MoneyDeltaMinor, culture), true);
			}
			else if (option.MoneyDeltaMinor < 0)
			{
				AddFact(facts, null, FormatMoney(-option.MoneyDeltaMinor, culture), false);
			}

			if (option.MonthlyMinor != 0 && option.Kind != RoomOptionKind.TransportSale)
			{
				string sign = option.MonthlyMinor > 0 ? "+" : "−";
				AddFact(
					facts,
					null,
					_localization.Get("room.per_month", sign + FormatMoney(Math.Abs(option.MonthlyMinor), culture)),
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
				CreateElement(row, "room-option-picture").AddToClassList("room-item--" + picture);

				return;
			}

			ProgramPreviewView preview = new ProgramPreviewView();
			preview.AddToClassList("room-option-picture");
			preview.SetStyleIndex(int.Parse(
				picture.Substring(RoomOptionBuilder.ProgramPicturePrefix.Length),
				CultureInfo.InvariantCulture));
			row.Add(preview);
		}

		private void Select(RoomOption option)
		{
			_selected = option;

			foreach (VisualElement row in _options.Children())
			{
				row.EnableInClassList("room-option--selected", row.name == OptionName(option));
			}

			RefreshButtons();
		}

		private void RefreshButtons()
		{
			if (_projection == null)
			{
				return;
			}

			CareerRankProjection next = _projection.CareerWork?.NextRank;
			bool canPromote = next != null && next.IsAvailable;
			_primary.text = canPromote
				? _localization.Get("room.promote", _localization.Get(next.NameKey))
				: _recommended == null
					? _localization.Get("room.work")
					: GetActionText(_recommended);
			_primary.SetEnabled(!IsBusy);

			if (IsCityShown)
			{
				_primary.text = _localization.Get("room.back");
				_primary.SetEnabled(true);
			}

			if (_selected != null)
			{
				_confirm.text = GetActionText(_selected);
			}

			_confirm.SetEnabled(!IsBusy && _selected != null && _selected.IsAvailable);
		}

		private string GetActionText(RoomOption option)
		{
			CultureInfo culture = GetCulture(_localization.CurrentLocale);

			if (option.ActionKey != null)
			{
				return _localization.Get(option.ActionKey, FormatMoney(Math.Abs(option.MoneyDeltaMinor), culture));
			}

			switch (option.Kind)
			{
				case RoomOptionKind.Food:
					return option.MoneyDeltaMinor == 0
						? _localization.Get("room.eat.free")
						: _localization.Get("room.eat", FormatMoney(-option.MoneyDeltaMinor, culture));
				case RoomOptionKind.Rest:
					return _localization.Get("room.relax", FormatDuration(option.DurationMinutes));
				case RoomOptionKind.Course:
					return _localization.Get("room.learn", FormatDuration(option.DurationMinutes));
				case RoomOptionKind.CourseBuy:
					return option.MoneyDeltaMinor == 0
						? _localization.Get("room.take.course")
						: _localization.Get("room.buy.course", FormatMoney(-option.MoneyDeltaMinor, culture));
				case RoomOptionKind.Part:
					return _localization.Get("room.upgrade", FormatMoney(-option.MoneyDeltaMinor, culture));
				case RoomOptionKind.Software:
					return _localization.Get("room.buy", FormatMoney(-option.MoneyDeltaMinor, culture));
				default:
					return _localization.Get("room.earn", FormatMoney(option.MoneyDeltaMinor, culture));
			}
		}

		private void OnPrimaryClicked()
		{
			if (IsCityShown)
			{
				ShowCity(false);

				return;
			}

			if (_projection == null || IsBusy)
			{
				return;
			}

			CareerRankProjection next = _projection.CareerWork?.NextRank;

			if (next != null && next.IsAvailable)
			{
				PromotionSubmitted?.Invoke(next.Id);

				return;
			}

			if (_recommended == null)
			{
				OpenSheet(RoomOptionKind.Work);

				return;
			}

			Submit(_recommended);
		}

		private void OnConfirmClicked()
		{
			if (_selected != null && _selected.IsAvailable && !IsBusy)
			{
				Submit(_selected);
			}
		}

		private void Submit(RoomOption option)
		{
			switch (option.Kind)
			{
				case RoomOptionKind.Deposit:
				case RoomOptionKind.Withdraw:
					SubmitTransfer(option);

					return;
				case RoomOptionKind.Housing:
					bool isPurchase = option.MoneyDeltaMinor < 0;
					PropertyRequested?.Invoke(new PropertyPanelAction(
						isPurchase ? PropertyPanelActionType.PurchaseHousing : PropertyPanelActionType.ChangeHousing,
						option.Id));

					return;
				case RoomOptionKind.HousingSale:
					PropertyRequested?.Invoke(new PropertyPanelAction(PropertyPanelActionType.SellHousing, option.Id));

					return;
				case RoomOptionKind.Transport:
					PropertyRequested?.Invoke(new PropertyPanelAction(PropertyPanelActionType.PurchaseTransport, option.Id));

					return;
				case RoomOptionKind.TransportSale:
					PropertyRequested?.Invoke(new PropertyPanelAction(PropertyPanelActionType.SellTransport, option.Id));

					return;
				case RoomOptionKind.Business:
					BusinessRequested?.Invoke(new BusinessPanelAction(BusinessPanelActionType.Purchase, option.Id));

					return;
				case RoomOptionKind.BusinessUpgrade:
					BusinessRequested?.Invoke(new BusinessPanelAction(BusinessPanelActionType.Upgrade, option.Id));

					return;
				case RoomOptionKind.Gig:
					GigSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Course:
					CourseStudySubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.CourseBuy:
					CoursePurchaseSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Part:
					PartPurchaseSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Software:
					SoftwarePurchaseSubmitted?.Invoke(option.Id);

					return;
			}

			PerformActionCommand command = new PerformActionCommand(option.Id, option.DurationMinutes, Guid.NewGuid());
			_operationId = command.OperationId;
			RefreshButtons();

			try
			{
				ActionSubmitted?.Invoke(command);
			}
			catch
			{
				SetBusy(command.OperationId, false);

				throw;
			}
		}

		private void SubmitTransfer(RoomOption option)
		{
			BankTransferDirection direction = option.Kind == RoomOptionKind.Deposit
				? BankTransferDirection.Deposit
				: BankTransferDirection.Withdraw;
			bool isAll = option.NameKey != "room.bank.put";
			BankTransferCommand command = isAll
				? BankTransferCommand.TransferAll(direction, Guid.NewGuid())
				: new BankTransferCommand(direction, Math.Abs(option.MoneyDeltaMinor).ToString(CultureInfo.InvariantCulture), Guid.NewGuid());
			BankTransferSubmitted?.Invoke(command);
		}

		private void UpdateInsets()
		{
			float height = _bottom.resolvedStyle.height;

			if (!float.IsNaN(height) && height > 0f)
			{
				_scene.SetInsets(TopInset, height + BottomInset);
				_city.SetInsets(TopInset, height + BottomInset);
			}
		}

		private void AddHotspot(string name, string icon, string key, Vector2 portrait, Vector2 landscape, Action clicked)
		{
			Button hotspot = new Button(clicked);
			hotspot.name = name;
			hotspot.AddToClassList("room-hotspot");
			VisualElement badge = CreateElement(hotspot, "room-hotspot-badge");
			AddIcon(badge, icon);
			Label label = CreateLabel(hotspot, name + "-label", "room-hotspot-label");
			_localizedLabels.Add(label, key);
			_scene.AddMarker(hotspot, portrait, landscape);
		}

		private void AddBuilding(
			string name,
			string part,
			string key,
			RoomOptionKind kind,
			Vector2 portrait,
			Vector2 landscape)
		{
			Button hotspot = new Button(() => OpenSheet(kind));
			hotspot.name = name;
			hotspot.AddToClassList("room-hotspot");
			hotspot.AddToClassList("room-hotspot--plain");
			Label label = CreateLabel(hotspot, name + "-label", "room-hotspot-label");
			_localizedLabels.Add(label, key);
			_city.AddMarker(hotspot, portrait, landscape);
			_city.MakeInteractive(part, () => OpenSheet(kind));
		}

		private NeedRingView AddNeed(
			VisualElement parent,
			string name,
			string icon,
			Color color,
			RoomOptionKind kind,
			out Label value)
		{
			Button need = CreateButton(parent, name, "room-need", () => OpenSheet(kind));
			NeedRingView ring = new NeedRingView(color);
			AddIcon(ring, icon);
			need.Add(ring);
			value = CreateLabel(need, name + "-value", "room-need-value");

			return ring;
		}

		private void AddTab(string name, string key, RoomOptionKind kind)
		{
			Button tab = CreateButton(_tabs, name, "room-tab", () => OpenSheet(kind));
			_localizedButtons.Add(tab, key);
			_tabButtons.Add(kind, tab);
		}

		private static void AddFact(VisualElement parent, string icon, string text, bool isGain)
		{
			VisualElement fact = CreateElement(parent, "room-fact");
			fact.EnableInClassList("room-fact--gain", isGain);

			if (icon != null)
			{
				AddIcon(fact, icon);
			}

			CreateLabel(fact, null, "room-fact-text").text = text;
		}

		private static void AddIcon(VisualElement parent, string icon)
		{
			VisualElement element = CreateElement(parent, "room-icon");
			element.AddToClassList("room-icon--" + icon);
		}

		private static VisualElement CreateElement(VisualElement parent, string className)
		{
			VisualElement element = new VisualElement();
			element.AddToClassList(className);
			element.pickingMode = PickingMode.Ignore;
			parent.Add(element);

			return element;
		}

		private static Button CreateButton(VisualElement parent, string name, string className, Action clicked)
		{
			Button button = new Button(clicked);
			button.name = name;
			button.AddToClassList(className);
			parent.Add(button);

			return button;
		}

		private static Label CreateLabel(VisualElement parent, string name, string className)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(className);
			label.pickingMode = PickingMode.Ignore;
			parent.Add(label);

			return label;
		}

		private static string GetReasonKey(RequirementFailure failure)
		{
			switch (failure)
			{
				case RequirementFailure.EnergyTooLow:
					return "room.need.energy";
				case RequirementFailure.SatietyTooLow:
					return "room.need.food";
				case RequirementFailure.SatietyTooHigh:
					return "room.need.hunger";
				case RequirementFailure.NotEnoughMoney:
					return "room.need.money";
				case RequirementFailure.RankTooLow:
					return "room.need.rank";
				case RequirementFailure.PcRatingTooLow:
					return "room.need.pc";
				case RequirementFailure.SoftwareMissing:
					return "room.need.software";
				case RequirementFailure.CourseMissing:
					return "room.need.course";
				case RequirementFailure.KarmaTooLow:
					return "room.need.karma";
				case RequirementFailure.TournamentWinsTooLow:
					return "room.need.tournament";
				case RequirementFailure.XpTooLow:
					return "room.need.xp";
				default:
					return "action.card.locked.unknown";
			}
		}

		private string FormatDuration(int minutes)
		{
			int hours = minutes / GameCalendar.MinutesPerHour;
			int rest = minutes % GameCalendar.MinutesPerHour;

			if (hours == 0)
			{
				return _localization.Get("room.duration.minutes", rest);
			}

			return rest == 0
				? _localization.Get("room.duration.hours", hours)
				: _localization.Get("room.duration.both", hours, rest);
		}

		private static string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyPositivePattern = 0;
			numberFormat.CurrencyNegativePattern = 1;

			return (minorUnits / 100m).ToString(minorUnits % 100 == 0 ? "C0" : "C2", numberFormat);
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
	}
}
