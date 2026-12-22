using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public enum PropertyPanelActionType
	{
		ChangeHousing,
		PurchaseHousing,
		SellHousing,
		PurchaseTransport,
		SellTransport
	}

	public readonly struct PropertyPanelAction
	{
		public PropertyPanelAction(PropertyPanelActionType type, ContentId assetId)
		{
			Type = type;
			AssetId = assetId;
		}

		public PropertyPanelActionType Type { get; }

		public ContentId AssetId { get; }
	}

	public sealed class PropertyPanelView : IDisposable
	{
		public const string RootName = "property-panel";
		public const string TitleName = "property-title";
		public const string CurrentMonthlyExpensesName = "property-current-monthly-expenses";
		public const string HousingListName = "property-housing-list";
		public const string TransportListName = "property-transport-list";
		public const string ConfirmationRootName = "property-confirmation";
		public const string ConfirmationMessageName = "property-confirmation-message";
		public const string ConfirmButtonName = "property-confirm";
		public const string CancelButtonName = "property-cancel";
		public const string StatusName = "property-status";
		public const string StreetName = "property-street";
		private const string StreetHousePrefix = "property-street-house-";
		private const string HousingActionPrefix = "property-housing-action-";
		private const string HousingSellPrefix = "property-housing-sell-";
		private const string HousingEffectPrefix = "property-housing-effect-";
		private const string HousingForecastPrefix = "property-housing-forecast-";
		private const string TransportActionPrefix = "property-transport-action-";
		private const string TransportSellPrefix = "property-transport-sell-";
		private const string TransportEffectPrefix = "property-transport-effect-";
		private const string TransportForecastPrefix = "property-transport-forecast-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _monthlyExpenses;
		private readonly Label _housingTitle;
		private readonly Label _transportTitle;
		private readonly VisualElement _housingList;
		private readonly ScrollView _street;
		private readonly Dictionary<string, VisualElement> _housingCards = new Dictionary<string, VisualElement>();
		private readonly Dictionary<string, Button> _houses = new Dictionary<string, Button>();
		private string _selectedHousingId;
		private readonly VisualElement _transportList;
		private readonly ConfirmationDialogView _confirmationDialog;
		private readonly Label _status;
		private PropertyProjection _projection;
		private PropertyPanelAction _pendingAction;
		private bool _hasPendingAction;
		private bool _disposed;
		private string _locale = "en";

		public PropertyPanelView(VisualElement parent, ILocalizationService localization)
			: this(parent, localization, parent)
		{
		}

		public PropertyPanelView(VisualElement parent, ILocalizationService localization, VisualElement dialogHost)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			if (dialogHost == null)
			{
				throw new ArgumentNullException(nameof(dialogHost));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_locale = localization.CurrentLocale;
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("property-panel");
			_title = CreateLabel(_root, TitleName, "property-title");
			_monthlyExpenses = CreateLabel(_root, CurrentMonthlyExpensesName, "property-detail");
			_housingTitle = CreateLabel(_root, "property-housing-title", "property-section-title");
			_housingList = CreateList(_root, HousingListName, "property-list");
			_street = new ScrollView(ScrollViewMode.Horizontal);
			_street.name = StreetName;
			_street.AddToClassList("property-street");
			_root.Add(_street);
			_transportTitle = CreateLabel(_root, "property-transport-title", "property-section-title");
			_transportList = CreateList(_root, TransportListName, "property-list");
			_confirmationDialog = new ConfirmationDialogView(
				dialogHost,
				_localization,
				ConfirmationRootName,
				"property-confirmation-title",
				ConfirmationMessageName,
				ConfirmButtonName,
				CancelButtonName);
			_status = CreateLabel(_root, StatusName, "property-status");
			_status.AddToClassList(SharedUiComponents.EmptyStatusClass);
			parent.Add(_root);
			RefreshLocalizedText();
		}

		public event Action<PropertyPanelAction> ActionSubmitted;

		public static string HousingActionName(ContentId housingId)
		{
			return HousingActionPrefix + housingId.Value;
		}

		public static string HousingSellName(ContentId housingId)
		{
			return HousingSellPrefix + housingId.Value;
		}

		public static string HousingEffectName(ContentId housingId)
		{
			return HousingEffectPrefix + housingId.Value;
		}

		public static string HousingForecastName(ContentId housingId)
		{
			return HousingForecastPrefix + housingId.Value;
		}

		public static string TransportActionName(ContentId transportId)
		{
			return TransportActionPrefix + transportId.Value;
		}

		public static string TransportSellName(ContentId transportId)
		{
			return TransportSellPrefix + transportId.Value;
		}

		public static string TransportEffectName(ContentId transportId)
		{
			return TransportEffectPrefix + transportId.Value;
		}

		public static string TransportForecastName(ContentId transportId)
		{
			return TransportForecastPrefix + transportId.Value;
		}

		public static string StreetHouseName(ContentId housingId)
		{
			return StreetHousePrefix + housingId.Value;
		}

		public void Display(PropertyProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			_hasPendingAction = false;
			_confirmationDialog.Dismiss();
			SharedUiComponents.SetStatusText(_status, string.Empty);
			RefreshContent();
		}

		public void Request(PropertyPanelAction action)
		{
			if (_projection == null || _disposed)
			{
				return;
			}

			foreach (HousingOptionProjection option in _projection.Housing)
			{
				if (option.Definition.Id != action.AssetId)
				{
					continue;
				}

				if (action.Type == PropertyPanelActionType.ChangeHousing)
				{
					ActionSubmitted?.Invoke(action);

					return;
				}

				string key = action.Type == PropertyPanelActionType.SellHousing
					? "finance.property.confirm.sell_housing"
					: "finance.property.confirm.purchase_housing";
				RequestConfirmation(action, key, _localization.Get(option.Definition.NameKey));

				return;
			}

			foreach (TransportOptionProjection option in _projection.Transport)
			{
				if (option.Definition.Id != action.AssetId)
				{
					continue;
				}

				string key = action.Type == PropertyPanelActionType.SellTransport
					? "finance.property.confirm.sell_transport"
					: "finance.property.confirm.purchase_transport";
				RequestConfirmation(action, key, _localization.Get(option.Definition.NameKey));

				return;
			}
		}

		public void SetLocale(string locale)
		{
			_locale = locale;
			RefreshLocalizedText();
		}

		public void SetBusy(bool busy)
		{
			if (!_disposed)
			{
				_root.SetEnabled(!busy);
			}
		}

		public void ShowCommandResult(CommandResult result)
		{
			SharedUiComponents.SetStatusText(_status, result.Succeeded
				? string.Empty
				: _localization.Get("finance.property.status.action_failed"));
		}

		public void ShowCommandError()
		{
			SharedUiComponents.SetStatusText(_status, _localization.Get("finance.property.status.action_failed"));
		}

		public void RefreshLocalizedText()
		{
			_title.text = _localization.Get("finance.property.title");
			_housingTitle.text = _localization.Get("finance.property.housing.title");
			_transportTitle.text = _localization.Get("finance.property.transport.title");
			_confirmationDialog.RefreshLocalizedText();
			RefreshContent();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			ActionSubmitted = null;
			_confirmationDialog.Dispose();
			_root.RemoveFromHierarchy();
		}

		private static Label CreateLabel(VisualElement parent, string name, string className)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(className);
			parent.Add(label);

			return label;
		}

		private static VisualElement CreateList(VisualElement parent, string name, string className)
		{
			VisualElement list = new VisualElement();
			list.name = name;
			list.AddToClassList(className);
			parent.Add(list);

			return list;
		}

		private static Button CreateButton(VisualElement parent, string name, string className, Action clicked)
		{
			Button button = new Button(clicked);
			button.name = name;
			button.AddToClassList(className);
			parent.Add(button);

			return button;
		}

		private void RefreshContent()
		{
			if (_projection == null)
			{
				_monthlyExpenses.text = string.Empty;
				_selectedHousingId = null;
				_housingList.Clear();
				_street.Clear();
				_transportList.Clear();

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_monthlyExpenses.text = _localization.Get(
				"finance.property.monthly_total",
				FormatMoney(_projection.CurrentMonthlyExpensesMinor, culture));
			_housingList.Clear();
			_transportList.Clear();
			_street.Clear();
			_housingCards.Clear();
			_houses.Clear();

			foreach (HousingOptionProjection option in _projection.Housing)
			{
				BuildHousingCard(option, culture);
				BuildHouse(option, culture);
			}

			SelectHousing(_selectedHousingId != null && _housingCards.ContainsKey(_selectedHousingId)
				? _selectedHousingId
				: GetDefaultHousingId());

			foreach (TransportOptionProjection option in _projection.Transport)
			{
				BuildTransportCard(option, culture);
			}
		}

		private void BuildHousingCard(HousingOptionProjection option, CultureInfo culture)
		{
			HousingDefinition definition = option.Definition;
			VisualElement card = CreateCard(_housingList, "property-housing-card-" + definition.Id.Value);
			CreateLabel(card, "property-housing-name-" + definition.Id.Value, "property-item-title").text = _localization.Get(definition.NameKey);
			CreateLabel(card, "property-housing-status-" + definition.Id.Value, "property-detail").text = GetHousingStatus(option);
			CreateLabel(card, "property-housing-price-" + definition.Id.Value, "property-detail").text = GetHousingPrice(option, culture);
			if (definition.OwnershipType == HousingOwnershipType.Purchase)
			{
				CreateLabel(card, "property-housing-resale-" + definition.Id.Value, "property-detail").text = _localization.Get(
					"finance.property.price.resale",
					FormatMoney(definition.GetResaleValueMinor(), culture));
			}

			CreateLabel(card, HousingEffectName(definition.Id), "property-detail").text = _localization.Get(
				"finance.property.housing.effect",
				FormatPercent(_projection.CurrentHousingEffectBps, culture),
				FormatPercent(option.EffectBps, culture));
			CreateLabel(card, "property-housing-cost-" + definition.Id.Value, "property-detail").text = GetHousingMonthlyCost(option, culture);
			CreateLabel(card, HousingForecastName(definition.Id), "property-detail").text = _localization.Get(
				"finance.property.comparison.monthly",
				FormatMoney(_projection.CurrentMonthlyExpensesMinor, culture),
				FormatMoney(option.ProjectedMonthlyExpensesMinor, culture));
			CreateHousingActionButton(card, option);

			if (option.CanSell)
			{
				Button sellButton = CreateButton(
					card,
					HousingSellName(definition.Id),
					"property-action",
					() => RequestConfirmation(new PropertyPanelAction(PropertyPanelActionType.SellHousing, definition.Id), "finance.property.confirm.sell_housing", _localization.Get(definition.NameKey)));
				sellButton.text = _localization.Get("finance.property.action.sell");
			}

			SharedUiComponents.ArrangeAsRow(card);
			_housingCards.Add(definition.Id.Value, card);
		}

		private void BuildHouse(HousingOptionProjection option, CultureInfo culture)
		{
			HousingDefinition definition = option.Definition;
			string id = definition.Id.Value;
			Button house = new Button(() => SelectHousing(id));
			house.name = StreetHouseName(definition.Id);
			house.AddToClassList("property-house");
			house.EnableInClassList("property-house--active", option.IsActive);
			house.Add(new HouseView(_houses.Count));

			Label title = new Label(_localization.Get(definition.NameKey));
			title.AddToClassList("property-house-name");
			house.Add(title);

			long priceMinor = definition.OwnershipType == HousingOwnershipType.Rental
				? definition.RentMinorMonthly
				: definition.PurchaseMinor;
			Label price = new Label(option.IsActive
				? _localization.Get("finance.property.here")
				: definition.OwnershipType == HousingOwnershipType.Free
					? _localization.Get("finance.property.free")
					: FormatMoney(priceMinor, culture));
			price.AddToClassList("property-house-price");
			house.Add(price);
			_street.Add(house);
			_houses.Add(id, house);
		}

		private string GetDefaultHousingId()
		{
			bool isAfterActive = false;
			string activeId = null;

			foreach (HousingOptionProjection option in _projection.Housing)
			{
				if (option.IsActive)
				{
					activeId = option.Definition.Id.Value;
					isAfterActive = true;
				}
				else if (isAfterActive)
				{
					return option.Definition.Id.Value;
				}
			}

			return activeId;
		}

		private void SelectHousing(string housingId)
		{
			_selectedHousingId = housingId;

			foreach (KeyValuePair<string, VisualElement> card in _housingCards)
			{
				card.Value.style.display = card.Key == housingId ? DisplayStyle.Flex : DisplayStyle.None;
			}

			foreach (KeyValuePair<string, Button> house in _houses)
			{
				house.Value.EnableInClassList("property-house--selected", house.Key == housingId);
			}
		}

		private void BuildTransportCard(TransportOptionProjection option, CultureInfo culture)
		{
			TransportDefinition definition = option.Definition;
			VisualElement card = CreateCard(_transportList, "property-transport-card-" + definition.Id.Value);
			CreateLabel(card, "property-transport-name-" + definition.Id.Value, "property-item-title").text = _localization.Get(definition.NameKey);
			CreateLabel(card, "property-transport-status-" + definition.Id.Value, "property-detail").text = GetTransportStatus(option);
			CreateLabel(card, "property-transport-price-" + definition.Id.Value, "property-detail").text = _localization.Get(
				"finance.property.price.purchase",
				FormatMoney(definition.PriceMinor, culture));
			CreateLabel(card, "property-transport-resale-" + definition.Id.Value, "property-detail").text = _localization.Get(
				"finance.property.price.resale",
				FormatMoney(definition.GetResaleValueMinor(), culture));
			CreateLabel(card, TransportEffectName(definition.Id), "property-detail").text = _localization.Get(
				"finance.property.transport.effect",
				FormatPercent(_projection.CurrentTransportEffectBps, culture),
				FormatPercent(definition.TravelTimeReductionBps, culture));
			CreateLabel(card, "property-transport-cost-" + definition.Id.Value, "property-detail").text = _localization.Get(
				"finance.property.cost.maintenance",
				FormatMoney(definition.MaintenanceMinorMonthly, culture));
			CreateLabel(card, TransportForecastName(definition.Id), "property-detail").text = _localization.Get(
				"finance.property.comparison.monthly",
				FormatMoney(_projection.CurrentMonthlyExpensesMinor, culture),
				FormatMoney(option.ProjectedMonthlyExpensesMinor, culture));
			CreateTransportActionButton(card, option);

			if (option.CanSell)
			{
				Button sellButton = CreateButton(
					card,
					TransportSellName(definition.Id),
					"property-action",
					() => RequestConfirmation(new PropertyPanelAction(PropertyPanelActionType.SellTransport, definition.Id), "finance.property.confirm.sell_transport", _localization.Get(definition.NameKey)));
				sellButton.text = _localization.Get("finance.property.action.sell");
			}

			SharedUiComponents.ArrangeAsRow(card);
		}

		private void CreateHousingActionButton(VisualElement card, HousingOptionProjection option)
		{
			HousingDefinition definition = option.Definition;
			string buttonText;
			bool isEnabled;

			if (option.IsActive)
			{
				buttonText = _localization.Get("finance.property.status.active");
				isEnabled = false;
			}
			else if (definition.OwnershipType == HousingOwnershipType.Purchase && !option.IsOwned)
			{
				buttonText = option.CanPurchase
					? _localization.Get("finance.property.action.buy")
					: _localization.Get("finance.property.action.insufficient_funds");
				isEnabled = option.CanPurchase;
			}
			else
			{
				buttonText = definition.OwnershipType == HousingOwnershipType.Rental
					? _localization.Get("finance.property.action.move_in")
					: _localization.Get("finance.property.action.activate");
				isEnabled = option.CanActivate;
			}

			Button actionButton = CreateButton(
				card,
				HousingActionName(definition.Id),
				"property-action",
				() => OnHousingAction(option));
			actionButton.text = buttonText;
			actionButton.SetEnabled(isEnabled);
		}

		private void CreateTransportActionButton(VisualElement card, TransportOptionProjection option)
		{
			string buttonText;
			bool isEnabled;

			if (option.IsActive)
			{
				buttonText = _localization.Get("finance.property.status.active");
				isEnabled = false;
			}
			else if (_projection.CurrentTransportEffectBps > 0)
			{
				buttonText = _localization.Get("finance.property.action.sell_transport_first");
				isEnabled = false;
			}
			else
			{
				buttonText = option.CanPurchase
					? _localization.Get("finance.property.action.buy")
					: _localization.Get("finance.property.action.insufficient_funds");
				isEnabled = option.CanPurchase;
			}

			Button actionButton = CreateButton(
				card,
				TransportActionName(option.Definition.Id),
				"property-action",
				() => RequestConfirmation(
					new PropertyPanelAction(PropertyPanelActionType.PurchaseTransport, option.Definition.Id),
					"finance.property.confirm.purchase_transport",
					_localization.Get(option.Definition.NameKey)));
			actionButton.text = buttonText;
			actionButton.SetEnabled(isEnabled);
		}

		private void OnHousingAction(HousingOptionProjection option)
		{
			if (option.Definition.OwnershipType == HousingOwnershipType.Purchase && !option.IsOwned)
			{
				RequestConfirmation(
					new PropertyPanelAction(PropertyPanelActionType.PurchaseHousing, option.Definition.Id),
					"finance.property.confirm.purchase_housing",
					_localization.Get(option.Definition.NameKey));

				return;
			}

			ActionSubmitted?.Invoke(new PropertyPanelAction(PropertyPanelActionType.ChangeHousing, option.Definition.Id));
		}

		private void RequestConfirmation(PropertyPanelAction action, string messageKey, string itemName)
		{
			_pendingAction = action;
			_hasPendingAction = true;
			_confirmationDialog.Show(
				"ui.confirmation.title",
				messageKey,
				ConfirmPendingAction,
				CancelPendingAction,
				itemName);
			ShowComparison(action);
		}

		private void ShowComparison(PropertyPanelAction action)
		{
			if (_projection == null)
			{
				return;
			}

			CultureInfo culture = GetCulture(_locale);

			foreach (HousingOptionProjection option in _projection.Housing)
			{
				if (option.Definition.Id != action.AssetId)
				{
					continue;
				}

				bool isSale = action.Type == PropertyPanelActionType.SellHousing;
				string before = GetExpensesText(_projection.CurrentMonthlyExpensesMinor, culture);
				string after = GetExpensesText(
					isSale ? option.ProjectedMonthlyExpensesAfterSaleMinor : option.ProjectedMonthlyExpensesMinor,
					culture);

				if (!isSale)
				{
					before += "\n" + GetRestText(_projection.CurrentHousingEffectBps, culture);
					after += "\n" + GetRestText(option.EffectBps, culture);
				}

				_confirmationDialog.SetPicture("rest");
				ShowColumns(before, after);

				return;
			}

			foreach (TransportOptionProjection option in _projection.Transport)
			{
				if (option.Definition.Id != action.AssetId)
				{
					continue;
				}

				bool isSale = action.Type == PropertyPanelActionType.SellTransport;
				_confirmationDialog.SetPicture("gig");
				ShowColumns(
					GetExpensesText(_projection.CurrentMonthlyExpensesMinor, culture),
					GetExpensesText(
						isSale ? option.ProjectedMonthlyExpensesAfterSaleMinor : option.ProjectedMonthlyExpensesMinor,
						culture));

				return;
			}
		}

		private void ShowColumns(string before, string after)
		{
			_confirmationDialog.ShowComparison(
				_localization.Get("finance.confirm.now"),
				before,
				_localization.Get("finance.confirm.after"),
				after);
		}

		private string GetExpensesText(long minorUnits, CultureInfo culture)
		{
			return _localization.Get("finance.confirm.expenses", FormatMoney(minorUnits, culture));
		}

		private string GetRestText(int bps, CultureInfo culture)
		{
			return _localization.Get("finance.confirm.rest", FormatPercent(bps, culture));
		}

		private void ConfirmPendingAction()
		{
			if (!_hasPendingAction)
			{
				return;
			}

			PropertyPanelAction action = _pendingAction;
			_hasPendingAction = false;
			ActionSubmitted?.Invoke(action);
		}

		private void CancelPendingAction()
		{
			_hasPendingAction = false;
		}

		private string GetHousingStatus(HousingOptionProjection option)
		{
			if (option.IsActive)
			{
				return _localization.Get("finance.property.status.active");
			}

			return _localization.Get(option.IsOwned ? "finance.property.status.owned" : "finance.property.status.available");
		}

		private string GetTransportStatus(TransportOptionProjection option)
		{
			return _localization.Get(option.IsActive ? "finance.property.status.active" : "finance.property.status.available");
		}

		private string GetHousingPrice(HousingOptionProjection option, CultureInfo culture)
		{
			HousingDefinition definition = option.Definition;

			switch (definition.OwnershipType)
			{
				case HousingOwnershipType.Rental:
					return _localization.Get("finance.property.price.rent", FormatMoney(definition.RentMinorMonthly, culture));
				case HousingOwnershipType.Purchase:
					return _localization.Get("finance.property.price.purchase", FormatMoney(definition.PurchaseMinor, culture));
				default:
					return _localization.Get("finance.property.price.free");
			}
		}

		private string GetHousingMonthlyCost(HousingOptionProjection option, CultureInfo culture)
		{
			if (option.Definition.OwnershipType == HousingOwnershipType.Free)
			{
				return _localization.Get("finance.property.cost.none");
			}

			string key = option.Definition.OwnershipType == HousingOwnershipType.Rental
				? "finance.property.cost.rent"
				: "finance.property.cost.maintenance";

			return _localization.Get(key, FormatMoney(option.MonthlyCostMinor, culture));
		}

		private static VisualElement CreateCard(VisualElement parent, string name)
		{
			VisualElement card = new VisualElement();
			card.name = name;
			card.AddToClassList("property-card");
			SharedUiComponents.AddCardBanner(card, "property");
			parent.Add(card);

			return card;
		}

		private static string FormatMoney(long cents, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return (cents / 100m).ToString("C2", numberFormat);
		}

		private static string FormatPercent(int basisPoints, CultureInfo culture)
		{
			decimal percent = basisPoints / 100m;

			return percent.ToString("0.##", culture) + "%";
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