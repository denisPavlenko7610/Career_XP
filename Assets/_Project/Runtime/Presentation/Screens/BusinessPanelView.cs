using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public enum BusinessPanelActionType
	{
		Purchase,
		Upgrade
	}

	public readonly struct BusinessPanelAction
	{
		public BusinessPanelAction(BusinessPanelActionType type, ContentId businessId)
		{
			Type = type;
			BusinessId = businessId;
		}

		public BusinessPanelActionType Type { get; }

		public ContentId BusinessId { get; }
	}

	public sealed class BusinessPanelView : IDisposable
	{
		public const string RootName = "business-panel";
		public const string TitleName = "business-title";
		public const string SummaryName = "business-income-summary";
		public const string ActiveTimeNoteName = "business-active-time-note";
		public const string OwnedListName = "business-owned-list";
		public const string AvailableListName = "business-available-list";
		public const string ConfirmationRootName = "business-confirmation";
		public const string ConfirmationMessageName = "business-confirmation-message";
		public const string ConfirmButtonName = "business-confirm";
		public const string CancelButtonName = "business-cancel";
		public const string StatusName = "business-status";
		private const string CardPrefix = "business-card-";
		private const string ActionPrefix = "business-action-";
		private const string PricePrefix = "business-price-";
		private const string GrossPrefix = "business-gross-";
		private const string UpkeepPrefix = "business-upkeep-";
		private const string NetPrefix = "business-net-";
		private const string LevelPrefix = "business-level-";
		private const string PaybackPrefix = "business-payback-";
		private const string RequirementPrefix = "business-requirement-";
		private const string UpgradeCostPrefix = "business-upgrade-cost-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _summary;
		private readonly Label _activeTimeNote;
		private readonly Label _ownedTitle;
		private readonly Label _availableTitle;
		private readonly VisualElement _ownedList;
		private readonly VisualElement _availableList;
		private readonly ConfirmationDialogView _confirmationDialog;
		private readonly Label _status;
		private BusinessProjection _projection;
		private BusinessPanelAction _pendingAction;
		private bool _hasPendingAction;
		private bool _disposed;
		private string _locale = "en";

		public BusinessPanelView(VisualElement parent, ILocalizationService localization)
			: this(parent, localization, parent)
		{
		}

		public BusinessPanelView(VisualElement parent, ILocalizationService localization, VisualElement dialogHost)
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
			_root.AddToClassList("business-panel");
			_title = CreateLabel(_root, TitleName, "business-title");
			_summary = CreateLabel(_root, SummaryName, "business-detail");
			_activeTimeNote = CreateLabel(_root, ActiveTimeNoteName, "business-active-time-note");
			_ownedTitle = CreateLabel(_root, "business-owned-title", "business-section-title");
			_ownedList = CreateList(_root, OwnedListName, "business-list");
			_availableTitle = CreateLabel(_root, "business-available-title", "business-section-title");
			_availableList = CreateList(_root, AvailableListName, "business-list");
			_confirmationDialog = new ConfirmationDialogView(
				dialogHost,
				_localization,
				ConfirmationRootName,
				"business-confirmation-title",
				ConfirmationMessageName,
				ConfirmButtonName,
				CancelButtonName);
			_status = CreateLabel(_root, StatusName, "business-status");
			_status.AddToClassList(SharedUiComponents.EmptyStatusClass);
			parent.Add(_root);
			RefreshLocalizedText();
		}

		public event Action<BusinessPanelAction> ActionSubmitted;

		public static string CardName(ContentId businessId)
		{
			return CardPrefix + businessId.Value;
		}

		public static string ActionButtonName(ContentId businessId)
		{
			return ActionPrefix + businessId.Value;
		}

		public static string PriceName(ContentId businessId)
		{
			return PricePrefix + businessId.Value;
		}

		public static string GrossName(ContentId businessId)
		{
			return GrossPrefix + businessId.Value;
		}

		public static string UpkeepName(ContentId businessId)
		{
			return UpkeepPrefix + businessId.Value;
		}

		public static string NetName(ContentId businessId)
		{
			return NetPrefix + businessId.Value;
		}

		public static string LevelName(ContentId businessId)
		{
			return LevelPrefix + businessId.Value;
		}

		public static string PaybackName(ContentId businessId)
		{
			return PaybackPrefix + businessId.Value;
		}

		public static string RequirementName(ContentId businessId)
		{
			return RequirementPrefix + businessId.Value;
		}

		public static string UpgradeCostName(ContentId businessId)
		{
			return UpgradeCostPrefix + businessId.Value;
		}

		public void Display(BusinessProjection projection)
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

		public void Request(BusinessPanelAction action)
		{
			if (_projection == null || _disposed)
			{
				return;
			}

			foreach (BusinessOptionProjection option in _projection.Businesses)
			{
				if (option.Definition.Id != action.BusinessId)
				{
					continue;
				}

				bool isUpgrade = action.Type == BusinessPanelActionType.Upgrade;
				RequestConfirmation(
					action,
					isUpgrade ? "finance.business.confirm.upgrade" : "finance.business.confirm.purchase",
					option.Definition,
					isUpgrade ? option.NextUpgradeCostMinor : option.Definition.SetupCostMinor);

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
				? _localization.Get("finance.business.status.completed")
				: _localization.Get("finance.business.status.action_failed"));
		}

		public void ShowCommandError()
		{
			SharedUiComponents.SetStatusText(_status, _localization.Get("finance.business.status.action_failed"));
		}

		public void RefreshLocalizedText()
		{
			_title.text = _localization.Get("finance.business.title");
			_activeTimeNote.text = _localization.Get("finance.business.active_time_note");
			_ownedTitle.text = _localization.Get("finance.business.owned.title");
			_availableTitle.text = _localization.Get("finance.business.available.title");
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
			_ownedList.Clear();
			_availableList.Clear();

			if (_projection == null)
			{
				_summary.text = string.Empty;

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_summary.text = _localization.Get(
				"finance.business.income_summary",
				_projection.OwnedCount.ToString("N0", culture),
				FormatMoney(_projection.OwnedGrossPerMinuteMinor, culture),
				FormatMoney(_projection.OwnedUpkeepPerMinuteMinor, culture),
				FormatMoney(_projection.OwnedNetPerMinuteMinor, culture));

			foreach (BusinessOptionProjection option in _projection.Businesses)
			{
				BuildCard(option, culture);
			}
		}

		private void BuildCard(BusinessOptionProjection option, CultureInfo culture)
		{
			BusinessDefinition definition = option.Definition;
			VisualElement parent = option.IsOwnedByPlayer ? _ownedList : _availableList;
			VisualElement card = new VisualElement();
			card.name = CardName(definition.Id);
			card.AddToClassList("business-card");
			SharedUiComponents.AddCardBanner(card, "business");
			parent.Add(card);
			CreateLabel(card, "business-name-" + definition.Id.Value, "business-item-title").text = _localization.Get(definition.NameKey);
			CreateLabel(card, "business-state-" + definition.Id.Value, "business-detail").text = GetBusinessStatus(option);
			CreateLabel(card, PriceName(definition.Id), "business-detail").text = _localization.Get(
				"finance.business.entry_cost",
				FormatMoney(definition.SetupCostMinor, culture));
			CreateLabel(card, GrossName(definition.Id), "business-detail").text = _localization.Get(
				"finance.business.gross_per_minute",
				FormatMoney(option.GrossPerMinuteMinor, culture));
			CreateLabel(card, UpkeepName(definition.Id), "business-detail").text = _localization.Get(
				"finance.business.upkeep_per_minute",
				FormatMoney(option.UpkeepPerMinuteMinor, culture));
			CreateLabel(card, NetName(definition.Id), "business-detail").text = _localization.Get(
				"finance.business.net_per_minute",
				FormatMoney(option.NetPerMinuteMinor, culture));

			string levelText = option.IsOwnedByPlayer
				? _localization.Get("finance.business.level", option.CurrentLevel, definition.MaxLevel)
				: _localization.Get("finance.business.level.available", definition.MaxLevel);
			CreateLabel(card, LevelName(definition.Id), "business-detail").text = levelText;

			string paybackText = option.PaybackMinutes > 0
				? _localization.Get("finance.business.payback", option.PaybackMinutes.ToString("N0", culture))
				: _localization.Get("finance.business.payback.unavailable");
			CreateLabel(card, PaybackName(definition.Id), "business-detail").text = paybackText;
			CreateLabel(card, RequirementName(definition.Id), "business-detail").text = _localization.Get(
				"finance.business.requirement",
				_localization.Get(_projection.CurrentRankNameKey),
				_projection.CurrentRank.ToString("N0", culture),
				_localization.Get(option.RequiredRankNameKey),
				option.RequiredRank.ToString("N0", culture));

			if (option.IsOwnedByPlayer)
			{
				if (option.NextUpgradeCostMinor > 0)
				{
					CreateLabel(card, UpgradeCostName(definition.Id), "business-detail").text = _localization.Get(
						"finance.business.next_upgrade_cost",
						FormatMoney(option.NextUpgradeCostMinor, culture));
				}

				CreateUpgradeButton(card, option, culture);
			}
			else
			{
				CreatePurchaseButton(card, option);
			}
		}

		private string GetBusinessStatus(BusinessOptionProjection option)
		{
			if (option.IsOwnedByPlayer)
			{
				return _localization.Get("finance.business.status.owned");
			}

			if (option.IsUnavailable)
			{
				return _localization.Get("finance.business.status.unavailable");
			}

			if (!option.RankRequirementMet)
			{
				return _localization.Get("finance.business.status.rank_locked");
			}

			if (!option.CanPurchase)
			{
				return _localization.Get("finance.business.status.insufficient_funds");
			}

			return _localization.Get("finance.business.status.available");
		}

		private void CreatePurchaseButton(VisualElement card, BusinessOptionProjection option)
		{
			string buttonText;

			if (option.IsUnavailable)
			{
				buttonText = _localization.Get("finance.business.action.unavailable");
			}
			else if (!option.RankRequirementMet)
			{
				buttonText = _localization.Get("finance.business.action.rank_locked");
			}
			else if (!option.CanPurchase)
			{
				buttonText = _localization.Get("finance.business.action.insufficient_funds");
			}
			else
			{
				buttonText = _localization.Get("finance.business.action.buy");
			}

			Button button = CreateButton(
				card,
				ActionButtonName(option.Definition.Id),
				"business-action",
				() => RequestConfirmation(
					new BusinessPanelAction(BusinessPanelActionType.Purchase, option.Definition.Id),
					"finance.business.confirm.purchase",
					option.Definition,
					option.Definition.SetupCostMinor));
			button.text = buttonText;
			button.SetEnabled(option.CanPurchase);
		}

		private void CreateUpgradeButton(VisualElement card, BusinessOptionProjection option, CultureInfo culture)
		{
			bool isAtMaximumLevel = option.CurrentLevel >= option.Definition.MaxLevel;
			string buttonText;

			if (isAtMaximumLevel)
			{
				buttonText = _localization.Get("finance.business.action.maximum_level");
			}
			else if (option.CanUpgrade)
			{
				buttonText = _localization.Get(
					"finance.business.action.upgrade",
					FormatMoney(option.NextUpgradeCostMinor, culture));
			}
			else
			{
				buttonText = _localization.Get("finance.business.action.insufficient_funds");
			}

			Button button = CreateButton(
				card,
				ActionButtonName(option.Definition.Id),
				"business-action",
				() => RequestConfirmation(
					new BusinessPanelAction(BusinessPanelActionType.Upgrade, option.Definition.Id),
					"finance.business.confirm.upgrade",
					option.Definition,
					option.NextUpgradeCostMinor));
			button.text = buttonText;
			button.SetEnabled(option.CanUpgrade && !isAtMaximumLevel);
		}

		private void RequestConfirmation(
			BusinessPanelAction action,
			string messageKey,
			BusinessDefinition definition,
			long priceMinor)
		{
			if (_projection == null || _disposed)
			{
				return;
			}

			_pendingAction = action;
			_hasPendingAction = true;
			CultureInfo culture = GetCulture(_locale);
			_confirmationDialog.SetPicture("business");
			_confirmationDialog.Show(
				"ui.confirmation.title",
				messageKey,
				ConfirmPendingAction,
				CancelPendingAction,
				_localization.Get(definition.NameKey),
				FormatMoney(priceMinor, culture));
		}

		private void ConfirmPendingAction()
		{
			if (!_hasPendingAction)
			{
				return;
			}

			BusinessPanelAction action = _pendingAction;
			_hasPendingAction = false;
			ActionSubmitted?.Invoke(action);
		}

		private void CancelPendingAction()
		{
			_hasPendingAction = false;
		}

		private static string FormatMoney(long cents, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return (cents / 100m).ToString("C2", numberFormat);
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