using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class LifeRecoveryPanelView : IDisposable
	{
		public const string RootName = "life-recovery-panel";
		public const string FoodListName = "life-recovery-food-list";
		public const string RestListName = "life-recovery-rest-list";
		public const string TitleName = "life-recovery-title";
		public const string FoodTitleName = "life-recovery-food-title";
		public const string RestTitleName = "life-recovery-rest-title";
		public const string CardPrefix = "life-recovery-card-";
		public const string ButtonPrefix = "life-recovery-action-";
		public const string FailureSuffix = "-failure";
		public const string SatietySuffix = "-satiety";
		public const string EnergySuffix = "-energy";
		public const string CostSuffix = "-cost";
		public const string TimeSuffix = "-time";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly VisualElement _foodList;
		private readonly VisualElement _restList;
		private readonly Label _title;
		private readonly Label _foodTitle;
		private readonly Label _restTitle;
		private readonly Dictionary<string, Button> _buttons = new Dictionary<string, Button>();
		private readonly Dictionary<string, bool> _buttonAvailability = new Dictionary<string, bool>();
		private readonly Dictionary<string, string> _buttonLocalizationKeys = new Dictionary<string, string>();
		private FoodRestProjection _projection;
		private string _locale = "en";
		private bool _isBusy;
		private bool _disposed;

		public LifeRecoveryPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("life-recovery-panel");
			_root.AddToClassList("layout-column");
			_title = CreateLabel(TitleName, "text-title");
			_root.Add(_title);

			VisualElement foodSection = CreateSection("life-recovery-food-section");
			_foodTitle = CreateLabel(FoodTitleName, "text-title");
			_foodList = CreateList(FoodListName);
			foodSection.Add(_foodTitle);
			foodSection.Add(_foodList);
			_root.Add(foodSection);

			VisualElement restSection = CreateSection("life-recovery-rest-section");
			_restTitle = CreateLabel(RestTitleName, "text-title");
			_restList = CreateList(RestListName);
			restSection.Add(_restTitle);
			restSection.Add(_restList);
			_root.Add(restSection);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public static string CardName(ContentId id)
		{
			return CardPrefix + id.Value;
		}

		public static string ButtonName(ContentId id)
		{
			return ButtonPrefix + id.Value;
		}

		public static string FailureName(ContentId id)
		{
			return CardName(id) + FailureSuffix;
		}

		public static string SatietyName(ContentId id)
		{
			return CardName(id) + SatietySuffix;
		}

		public static string EnergyName(ContentId id)
		{
			return CardName(id) + EnergySuffix;
		}

		public static string CostName(ContentId id)
		{
			return CardName(id) + CostSuffix;
		}

		public static string TimeName(ContentId id)
		{
			return CardName(id) + TimeSuffix;
		}

		public void Display(FoodRestProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshOptions();
		}

		public void Clear()
		{
			_projection = null;
			_isBusy = false;
			RefreshOptions();
		}

		public void SetBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_isBusy = busy;
			RefreshButtonStates();
		}

		public void SetLocale(string locale)
		{
			_locale = string.IsNullOrWhiteSpace(locale) ? "en" : locale;
			RefreshLocalizedText();
		}

		public void RefreshLocalizedText()
		{
			_title.text = _localization.Get("life.recovery.title");
			_foodTitle.text = _localization.Get("life.recovery.food.title");
			_restTitle.text = _localization.Get("life.recovery.rest.title");

			if (_projection != null)
			{
				RefreshOptions();
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_foodList.Clear();
			_restList.Clear();
			_buttons.Clear();
			_buttonAvailability.Clear();
			_buttonLocalizationKeys.Clear();
			_root.RemoveFromHierarchy();
			ActionSubmitted = null;
		}

		private static VisualElement CreateSection(string name)
		{
			VisualElement section = new VisualElement();
			section.name = name;
			section.AddToClassList("life-recovery-section");
			section.AddToClassList("layout-column");

			return section;
		}

		private static VisualElement CreateList(string name)
		{
			VisualElement list = new VisualElement();
			list.name = name;
			list.AddToClassList("life-recovery-list");
			list.AddToClassList("layout-column");

			return list;
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);
			label.AddToClassList("life-recovery-detail");

			return label;
		}

		private void RefreshOptions()
		{
			_foodList.Clear();
			_restList.Clear();
			_buttons.Clear();
			_buttonAvailability.Clear();
			_buttonLocalizationKeys.Clear();

			if (_projection == null)
			{
				return;
			}

			foreach (FoodRestOptionProjection option in _projection.Food)
			{
				AddOption(_foodList, option, true);
			}

			foreach (FoodRestOptionProjection option in _projection.Rest)
			{
				AddOption(_restList, option, false);
			}
		}

		private void AddOption(VisualElement parent, FoodRestOptionProjection option, bool isFood)
		{
			CultureInfo culture = GetCulture(_locale);
			VisualElement card = new VisualElement();
			card.name = CardName(option.Id);
			card.AddToClassList("life-recovery-card");
			card.AddToClassList("layout-column");
			card.AddToClassList("surface");
			card.AddToClassList("padding-4");

			Label title = CreateLabel(card.name + "-title", "text-title");
			title.text = _localization.Get(option.NameKey);
			card.Add(title);

			Label cost = CreateLabel(CostName(option.Id), "text-body");
			cost.text = _localization.Get("life.recovery.cost", FormatMoney(option.CostMinor, culture));
			card.Add(cost);

			Label time = CreateLabel(TimeName(option.Id), "text-body");
			time.text = _localization.Get("life.recovery.time", option.DurationMinutes.ToString("N0", culture));
			card.Add(time);

			Label satiety = CreateLabel(SatietyName(option.Id), "text-body");
			satiety.text = _localization.Get(
				"life.recovery.satiety",
				option.SatietyBefore.ToString("N0", culture),
				option.SatietyAfter.ToString("N0", culture));
			card.Add(satiety);

			Label energy = CreateLabel(EnergyName(option.Id), "text-body");
			energy.text = _localization.Get(
				"life.recovery.energy",
				option.EnergyBefore.ToString("N0", culture),
				option.EnergyAfter.ToString("N0", culture));
			card.Add(energy);

			Label failure = CreateLabel(FailureName(option.Id), "text-warning");
			failure.text = option.IsAvailable ? string.Empty : _localization.Get(ActionCardView.GetFailureKey(option.Failure));
			failure.style.display = option.IsAvailable ? DisplayStyle.None : DisplayStyle.Flex;
			card.Add(failure);

			Button button = new Button();
			button.name = ButtonName(option.Id);
			button.AddToClassList("button");
			button.AddToClassList("button-primary");
			button.AddToClassList("life-recovery-action");
			string buttonLocalizationKey = isFood ? "life.recovery.action.food" : "life.recovery.action.rest";
			button.text = _localization.Get(_isBusy ? "life.recovery.action.busy" : buttonLocalizationKey);
			button.clicked += () => OnActionClicked(option);
			card.Add(button);
			parent.Add(card);
			_buttons.Add(option.Id.Value, button);
			_buttonAvailability.Add(option.Id.Value, option.IsAvailable);
			_buttonLocalizationKeys.Add(option.Id.Value, buttonLocalizationKey);
			button.SetEnabled(!_isBusy && option.IsAvailable);
		}

		private void OnActionClicked(FoodRestOptionProjection option)
		{
			if (_disposed || _isBusy || !option.IsAvailable)
			{
				return;
			}

			SetBusy(true);
			PerformActionCommand command = new PerformActionCommand(option.Id, option.DurationMinutes, Guid.NewGuid());

			try
			{
				ActionSubmitted?.Invoke(command);
			}
			catch
			{
				SetBusy(false);

				throw;
			}
		}

		private void RefreshButtonStates()
		{
			foreach (KeyValuePair<string, Button> button in _buttons)
			{
				button.Value.text = _localization.Get(_isBusy ? "life.recovery.action.busy" : _buttonLocalizationKeys[button.Key]);
				button.Value.SetEnabled(!_isBusy && _buttonAvailability[button.Key]);
			}
		}

		private static string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return ((decimal)minorUnits / 100m).ToString("C2", numberFormat);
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