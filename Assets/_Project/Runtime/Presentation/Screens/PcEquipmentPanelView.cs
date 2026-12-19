using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class PcEquipmentPanelView : IDisposable
	{
		public const string RootName = "pc-equipment-panel";
		public const string TitleName = "pc-equipment-title";
		public const string RatingName = "pc-equipment-rating";
		public const string BalanceName = "pc-equipment-balance";
		public const string SlotListName = "pc-equipment-slots";
		public const string SlotPrefix = "pc-equipment-slot-";
		public const string ItemPrefix = "pc-equipment-item-";
		public const string PurchaseButtonPrefix = "pc-equipment-purchase-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _rating;
		private readonly Label _balance;
		private readonly Label _emptyMessage;
		private readonly VisualElement _slotList;
		private PcEquipmentProjection _projection;
		private string _locale = "en";
		private bool _purchaseBusy;
		private bool _disposed;

		public PcEquipmentPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("pc-equipment-panel");
			_title = CreateLabel(TitleName, "text-title");
			_rating = CreateLabel(RatingName, "text-primary");
			_balance = CreateLabel(BalanceName, "text-secondary");
			_emptyMessage = CreateLabel("pc-equipment-empty", "text-secondary");
			_slotList = new VisualElement();
			_slotList.name = SlotListName;
			_slotList.AddToClassList("pc-equipment-slots");
			_root.Add(_title);
			_root.Add(_rating);
			_root.Add(_balance);
			_root.Add(_emptyMessage);
			_root.Add(_slotList);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public event Action<ContentId> PurchaseSubmitted;

		public void Display(PcEquipmentProjection projection)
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
			_title.text = _localization.Get("pc.equipment.title");
			_slotList.Clear();

			if (_projection == null)
			{
				_rating.style.display = DisplayStyle.None;
				_balance.style.display = DisplayStyle.None;
				_emptyMessage.style.display = DisplayStyle.Flex;
				_emptyMessage.text = _localization.Get("pc.equipment.unavailable");

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_rating.style.display = DisplayStyle.Flex;
			_balance.style.display = DisplayStyle.Flex;
			_emptyMessage.style.display = DisplayStyle.None;
			_rating.text = _localization.Get("pc.equipment.rating", _projection.CurrentRating.ToString("N0", culture));
			_balance.text = _localization.Get("pc.equipment.balance", FormatMoney(_projection.BalanceMinor, culture));

			foreach (PcEquipmentSlotProjection slot in _projection.Slots)
			{
				_slotList.Add(CreateSlot(slot, culture));
			}
		}

		private VisualElement CreateSlot(PcEquipmentSlotProjection slot, CultureInfo culture)
		{
			string slotId = slot.Slot.ToString().ToLowerInvariant();
			VisualElement section = new VisualElement();
			section.name = SlotPrefix + slotId;
			section.AddToClassList("pc-equipment-section");

			Label heading = CreateLabel(section.name + "-title", "text-title");
			heading.text = _localization.Get("pc.equipment.slot." + slotId);
			section.Add(heading);

			Label current = CreateLabel(section.name + "-current", "text-body");
			current.text = slot.CurrentItemId.HasValue
				? _localization.Get(
					"pc.equipment.current",
					_localization.Get(slot.CurrentItemNameKey),
					FormatRating(slot.CurrentRatingPoints, culture))
				: _localization.Get("pc.equipment.empty-slot");
			section.Add(current);

			foreach (PcEquipmentItemProjection item in slot.Items)
			{
				if (!item.IsEquipped)
				{
					section.Add(CreateItem(item, culture));
				}
			}

			return section;
		}

		private VisualElement CreateItem(PcEquipmentItemProjection item, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = ItemPrefix + item.Id.Value;
			card.AddToClassList("pc-equipment-item");

			Label name = CreateLabel(card.name + "-name", "text-primary");
			name.text = _localization.Get(item.NameKey);
			Label comparison = CreateLabel(card.name + "-comparison", "text-secondary");
			comparison.text = _localization.Get(
				"pc.equipment.comparison",
				FormatRating(item.CurrentRatingPoints, culture),
				FormatRating(item.ItemRatingPoints, culture),
				item.CurrentPcRating.ToString("N0", culture),
				item.ProjectedPcRating.ToString("N0", culture));
			Label price = CreateLabel(card.name + "-price", "text-secondary");
			price.text = _localization.Get("pc.equipment.price", FormatMoney(item.PriceMinor, culture));
			Label refund = CreateLabel(card.name + "-refund", "text-secondary");
			refund.text = _localization.Get("pc.equipment.refund", FormatMoney(item.SaleRefundMinor, culture));
			Label net = CreateLabel(card.name + "-net", "text-secondary");
			net.text = _localization.Get("pc.equipment.net", FormatMoney(item.NetCostMinor, culture));
			Button purchase = new Button();
			purchase.name = PurchaseButtonPrefix + item.Id.Value;
			purchase.AddToClassList("button");
			purchase.AddToClassList("button-secondary");
			purchase.AddToClassList("pc-equipment-purchase");
			bool enabled = !_purchaseBusy && item.CanPurchase;
			purchase.text = _localization.Get(GetPurchaseKey(item, enabled));
			purchase.SetEnabled(enabled);
			purchase.clicked += () => OnPurchaseClicked(item.Id);
			card.Add(name);
			card.Add(comparison);
			card.Add(price);
			card.Add(refund);
			card.Add(net);
			card.Add(purchase);

			return card;
		}

		private string GetPurchaseKey(PcEquipmentItemProjection item, bool enabled)
		{
			if (_purchaseBusy)
			{
				return "pc.equipment.busy";
			}

			if (item.IsOwned)
			{
				return "pc.equipment.owned";
			}

			return enabled ? "pc.equipment.purchase" : "pc.equipment.unaffordable";
		}

		private void OnPurchaseClicked(ContentId equipmentId)
		{
			if (!_disposed && !_purchaseBusy)
			{
				PurchaseSubmitted?.Invoke(equipmentId);
			}
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);
			label.AddToClassList("pc-equipment-detail");

			return label;
		}

		private static string FormatRating(decimal rating, CultureInfo culture)
		{
			return rating.ToString("0.##", culture);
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