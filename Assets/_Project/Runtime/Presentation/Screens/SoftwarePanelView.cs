using System;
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
		public const string LicenseListName = "software-license-list";
		public const string LicensePrefix = "software-license-";
		public const string PurchaseButtonPrefix = "software-purchase-";
		public const string OrderPrefix = "software-order-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _balance;
		private readonly Label _emptyMessage;
		private readonly VisualElement _licenseList;
		private SoftwareProjection _projection;
		private string _locale = "en";
		private bool _purchaseBusy;
		private bool _disposed;

		public SoftwarePanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("software-panel");
			_title = CreateLabel(TitleName, "text-title");
			_balance = CreateLabel(BalanceName, "text-secondary");
			_emptyMessage = CreateLabel("software-panel-empty", "text-secondary");
			_licenseList = new VisualElement();
			_licenseList.name = LicenseListName;
			_licenseList.AddToClassList("software-license-list");
			_root.Add(_title);
			_root.Add(_balance);
			_root.Add(_emptyMessage);
			_root.Add(_licenseList);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public event Action<ContentId> PurchaseSubmitted;

		public void Display(SoftwareProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			_purchaseBusy = false;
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
			_root.RemoveFromHierarchy();
		}

		private void RefreshContent()
		{
			_title.text = _localization.Get("software.panel.title");
			_licenseList.Clear();

			if (_projection == null)
			{
				_balance.style.display = DisplayStyle.None;
				_emptyMessage.style.display = DisplayStyle.Flex;
				_emptyMessage.text = _localization.Get("software.panel.unavailable");

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_balance.style.display = DisplayStyle.Flex;
			_emptyMessage.style.display = DisplayStyle.None;
			_balance.text = _localization.Get("software.panel.balance", FormatMoney(_projection.BalanceMinor, culture));

			foreach (SoftwareLicenseProjection license in _projection.Licenses)
			{
				_licenseList.Add(CreateLicense(license, culture));
			}
		}

		private VisualElement CreateLicense(SoftwareLicenseProjection license, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = LicensePrefix + license.Id.Value;
			card.AddToClassList("software-license");

			Label name = CreateLabel(card.name + "-name", "text-primary");
			name.text = _localization.Get(license.NameKey);
			Label status = CreateLabel(card.name + "-status", "text-secondary");
			status.text = _localization.Get(license.IsOwned ? "software.panel.license-owned" : "software.panel.license-unowned");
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
				Label name = CreateLabel(order.name + "-name", "text-body");
				name.text = _localization.Get(gig.NameKey);
				Label availability = CreateLabel(order.name + "-status", "text-secondary");
				availability.AddToClassList("software-order-status");
				availability.text = _localization.Get(
					gig.IsAvailable ? "software.panel.order-available" : "software.panel.order-locked");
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
				PurchaseSubmitted?.Invoke(softwareId);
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