using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class SoftwarePanelView : IDisposable
	{
		public const string RootName = "software-panel";
		public const string TitleName = "software-panel-title";
		public const string BalanceName = "software-panel-balance";
		public const string PurchaseStatusName = "software-panel-purchase-status";
		public const string RetryButtonName = "software-panel-retry";
		public const string LicenseListName = "software-license-list";
		public const string LicensePrefix = "software-license-";
		public const string PurchaseButtonPrefix = "software-purchase-";
		public const string OrderPrefix = "software-order-";
		public const string PreviewName = "software-preview";
		public const string PickerPrefix = "software-pick-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _balance;
		private readonly Label _emptyMessage;
		private readonly Label _purchaseStatus;
		private readonly Button _retryButton;
		private readonly VisualElement _licenseList;
		private readonly VisualElement _stage;
		private readonly VisualElement _picker;
		private readonly ProgramPreviewView _preview;
		private readonly Dictionary<string, VisualElement> _cards = new Dictionary<string, VisualElement>();
		private readonly Dictionary<string, Button> _picks = new Dictionary<string, Button>();
		private readonly Dictionary<string, int> _styles = new Dictionary<string, int>();
		private string _selectedId;
		private SoftwareProjection _projection;
		private string _locale = "en";
		private string _purchaseStatusKey;
		private bool _purchaseBusy;
		private bool _showRetry;
		private bool _disposed;

		public SoftwarePanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_locale = localization.CurrentLocale;
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("software-panel");
			_title = CreateLabel(TitleName, "text-title");
			_balance = CreateLabel(BalanceName, "text-secondary");
			_emptyMessage = CreateLabel("software-panel-empty", "text-secondary");
			_purchaseStatus = CreateLabel(PurchaseStatusName, "text-warning");
			_purchaseStatus.AddToClassList("software-panel-status");
			_retryButton = new Button(OnRetryClicked);
			_retryButton.name = RetryButtonName;
			_retryButton.AddToClassList("button");
			_retryButton.AddToClassList("button-secondary");
			_retryButton.AddToClassList("software-panel-retry");
			_licenseList = new VisualElement();
			_licenseList.name = LicenseListName;
			_licenseList.AddToClassList("software-license-list");
			_root.Add(_title);
			_root.Add(_balance);
			_root.Add(_emptyMessage);
			_root.Add(_purchaseStatus);
			_root.Add(_retryButton);
			_stage = new VisualElement();
			_stage.AddToClassList("software-stage");
			_preview = new ProgramPreviewView();
			_preview.name = PreviewName;
			_stage.Add(_preview);
			_stage.Add(_licenseList);
			_root.Add(_stage);
			_picker = new VisualElement();
			_picker.AddToClassList("software-picker");
			_root.Add(_picker);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public event Action<ContentId> PurchaseSubmitted;

		public event Action RetryRequested;

		public void Display(SoftwareProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			_selectedId = null;
			_purchaseBusy = false;
			_purchaseStatusKey = null;
			_showRetry = false;
			RefreshContent();
		}

		public void SetPurchaseBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_purchaseBusy = busy;
			RefreshContent();
		}

		public void ShowPurchaseResult(AutoSaveCommandResult result)
		{
			if (_disposed)
			{
				return;
			}

			if (result.CommandResult.Succeeded)
			{
				_purchaseStatusKey = result.HasSaveWarning
					? result.SaveStatus == SaveStatus.QuotaExceeded
						? "software.panel.status.save-quota"
						: "software.panel.status.save-failed"
					: null;
				_showRetry = false;
			}
			else
			{
				_purchaseStatusKey = GetPurchaseStatusKey(result.CommandResult.Status);
				_showRetry = result.CommandResult.Status != CommandStatus.Busy;
			}

			RefreshContent();
		}

		public void ShowPurchaseError()
		{
			if (_disposed)
			{
				return;
			}

			_purchaseStatusKey = "software.panel.status.failed";
			_showRetry = true;
			RefreshContent();
		}

		public void ClearPurchaseStatus()
		{
			if (_disposed)
			{
				return;
			}

			_purchaseStatusKey = null;
			_showRetry = false;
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
			PurchaseSubmitted = null;
			RetryRequested = null;
			_root.RemoveFromHierarchy();
		}

		private void RefreshContent()
		{
			_title.text = _localization.Get("software.panel.title");
			_purchaseStatus.text = _purchaseStatusKey == null ? string.Empty : _localization.Get(_purchaseStatusKey);
			_purchaseStatus.style.display = _purchaseStatusKey == null ? DisplayStyle.None : DisplayStyle.Flex;
			_retryButton.text = _localization.Get("software.panel.retry");
			_retryButton.style.display = _showRetry ? DisplayStyle.Flex : DisplayStyle.None;
			_retryButton.SetEnabled(_showRetry && !_purchaseBusy);
			_licenseList.Clear();
			_picker.Clear();
			_cards.Clear();
			_picks.Clear();
			_styles.Clear();
			_stage.style.display = DisplayStyle.None;

			if (_projection == null)
			{
				_balance.style.display = DisplayStyle.None;
				_emptyMessage.style.display = DisplayStyle.Flex;
				_emptyMessage.text = _localization.Get("software.panel.unavailable");

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_balance.style.display = StyleKeyword.Null;
			_balance.text = _localization.Get("software.panel.balance", FormatMoney(_projection.BalanceMinor, culture));

			if (_projection.Licenses.Count == 0)
			{
				_emptyMessage.style.display = DisplayStyle.Flex;
				_emptyMessage.text = _localization.Get("software.panel.empty");

				return;
			}

			_emptyMessage.style.display = DisplayStyle.None;

			_stage.style.display = DisplayStyle.Flex;
			string firstUnowned = null;

			foreach (SoftwareLicenseProjection license in _projection.Licenses)
			{
				VisualElement card = CreateLicense(license, culture);
				_licenseList.Add(card);
				_cards.Add(license.Id.Value, card);
				CreatePick(license, culture);
				firstUnowned = firstUnowned ?? (license.IsOwned ? null : license.Id.Value);
			}

			Select(_selectedId != null && _cards.ContainsKey(_selectedId)
				? _selectedId
				: firstUnowned ?? _projection.Licenses[0].Id.Value);
		}

		private void CreatePick(SoftwareLicenseProjection license, CultureInfo culture)
		{
			string id = license.Id.Value;
			int styleIndex = _picks.Count;
			Button pick = new Button(() => Select(id));
			pick.name = PickerPrefix + id;
			pick.AddToClassList("software-pick");
			pick.EnableInClassList("software-pick--owned", license.IsOwned);

			ProgramPreviewView thumbnail = new ProgramPreviewView();
			thumbnail.SetStyleIndex(styleIndex);
			pick.Add(thumbnail);

			Label name = new Label(_localization.Get(license.NameKey));
			name.AddToClassList("software-pick-name");
			pick.Add(name);

			Label price = new Label(license.IsOwned
				? _localization.Get("software.panel.license-owned")
				: FormatMoney(license.PriceMinor, culture));
			price.AddToClassList("software-pick-price");
			pick.Add(price);

			_picker.Add(pick);
			_picks.Add(id, pick);
			_styles.Add(id, styleIndex);
		}

		private void Select(string softwareId)
		{
			_selectedId = softwareId;
			_preview.SetStyleIndex(_styles[softwareId]);

			foreach (KeyValuePair<string, VisualElement> card in _cards)
			{
				card.Value.style.display = card.Key == softwareId ? DisplayStyle.Flex : DisplayStyle.None;
			}

			foreach (KeyValuePair<string, Button> pick in _picks)
			{
				pick.Value.EnableInClassList("software-pick--selected", pick.Key == softwareId);
			}
		}

		private VisualElement CreateLicense(SoftwareLicenseProjection license, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = LicensePrefix + license.Id.Value;
			card.AddToClassList("software-license");
			SharedUiComponents.AddCardBanner(card, "software");

			Label name = CreateLabel(card.name + "-name", "text-primary");
			name.text = _localization.Get(license.NameKey);
			Label status = CreateLabel(card.name + "-status", "text-secondary");
			status.text = _localization.Get(license.IsOwned ? "software.panel.license-owned" : "software.panel.license-unowned");
			SharedUiComponents.SetVisible(status, license.IsOwned);
			Label price = CreateLabel(card.name + "-price", "text-secondary");
			price.text = _localization.Get("software.panel.price", FormatMoney(license.PriceMinor, culture));
			Button purchase = new Button();
			purchase.name = PurchaseButtonPrefix + license.Id.Value;
			purchase.AddToClassList("button");
			purchase.AddToClassList("button-secondary");
			purchase.AddToClassList("software-purchase");
			bool enabled = !_purchaseBusy && license.CanPurchase;
			purchase.text = _localization.Get(GetPurchaseKey(license));
			purchase.SetEnabled(enabled);
			purchase.clicked += () => OnPurchaseClicked(license.Id);
			card.Add(name);
			card.Add(status);
			card.Add(price);
			card.Add(purchase);
			card.Add(CreateRelatedOrders(license));

			return card;
		}

		private VisualElement CreateRelatedOrders(SoftwareLicenseProjection license)
		{
			VisualElement orders = new VisualElement();
			orders.name = LicensePrefix + license.Id.Value + "-orders";
			orders.AddToClassList("software-orders");

			Label heading = CreateLabel(orders.name + "-title", "text-title");
			heading.text = _localization.Get("software.panel.orders");
			orders.Add(heading);

			if (license.RelatedGigs.Count == 0)
			{
				Label empty = CreateLabel(orders.name + "-empty", "text-secondary");
				empty.text = _localization.Get("software.panel.no-orders");
				orders.Add(empty);

				return orders;
			}

			foreach (SoftwareGigProjection gig in license.RelatedGigs)
			{
				VisualElement order = new VisualElement();
				order.name = OrderPrefix + gig.Id.Value;
				order.AddToClassList("software-order");
				RoomElements.CreateElement(order, "software-order-picture")
					.AddToClassList("room-item--" + RoomOptionBuilder.GetPicture("gig", gig.Id));
				Label name = CreateLabel(order.name + "-name", "software-order-name");
				name.text = _localization.Get(gig.NameKey);
				Label availability = CreateLabel(order.name + "-status", "text-secondary");
				availability.AddToClassList("software-order-status");
				availability.text = _localization.Get(
					gig.IsAvailable ? "software.panel.order-available" : RoomText.GetReasonKey(gig.Failure));
				availability.EnableInClassList("software-order-status--available", gig.IsAvailable);
				order.Add(name);
				order.Add(availability);
				orders.Add(order);
			}

			return orders;
		}

		private string GetPurchaseKey(SoftwareLicenseProjection license)
		{
			if (_purchaseBusy)
			{
				return "software.panel.busy";
			}

			if (license.IsOwned)
			{
				return "software.panel.license-owned";
			}

			return license.CanPurchase ? "software.panel.purchase" : "software.panel.unaffordable";
		}

		private void OnPurchaseClicked(ContentId softwareId)
		{
			if (!_disposed && !_purchaseBusy)
			{
				_purchaseStatusKey = null;
				_showRetry = false;
				RefreshContent();
				PurchaseSubmitted?.Invoke(softwareId);
			}
		}

		private void OnRetryClicked()
		{
			if (!_disposed && !_purchaseBusy && _showRetry)
			{
				RetryRequested?.Invoke();
			}
		}

		private static string GetPurchaseStatusKey(CommandStatus status)
		{
			switch (status)
			{
				case CommandStatus.Busy:
					return "software.panel.status.busy";
				case CommandStatus.InsufficientFunds:
					return "software.panel.status.insufficient-funds";
				case CommandStatus.SoftwareAlreadyOwned:
				case CommandStatus.UnknownSoftware:
					return "software.panel.status.stale";
				default:
					return "software.panel.status.failed";
			}
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);
			label.AddToClassList("software-detail");

			return label;
		}

		private static string FormatMoney(long minorUnits, CultureInfo culture)
		{
			return RoomText.FormatMoney(minorUnits, culture);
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