using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class PcEquipmentPanelView : IDisposable
	{
		public const string RootName = "pc-equipment-panel";
		public const string PartsTabName = "pc-equipment-parts-tab";
		public const string PresetsTabName = "pc-equipment-presets-tab";
		public const string PictureName = "pc-equipment-picture";
		public const string SlotTogglePrefix = "pc-equipment-toggle-";
		public const string TitleName = "pc-equipment-title";
		public const string RatingName = "pc-equipment-rating";
		public const string BalanceName = "pc-equipment-balance";
		public const string PresetSectionName = "pc-equipment-presets";
		public const string PresetListName = "pc-equipment-preset-list";
		public const string PresetPrefix = "pc-equipment-preset-";
		public const string SlotListName = "pc-equipment-slots";
		public const string SlotPrefix = "pc-equipment-slot-";
		public const string ItemPrefix = "pc-equipment-item-";
		public const string PurchaseButtonPrefix = "pc-equipment-purchase-";
		public const string ConfirmationRootName = "pc-equipment-confirmation";
		public const string ConfirmationTitleName = "pc-equipment-confirmation-title";
		public const string ConfirmationMessageName = "pc-equipment-confirmation-message";
		public const string ConfirmButtonName = "pc-equipment-confirmation-confirm";
		public const string CancelButtonName = "pc-equipment-confirmation-cancel";

		private readonly ILocalizationService _localization;
		private readonly ConfirmationDialogView _confirmationDialog;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _rating;
		private readonly Label _balance;
		private readonly Label _emptyMessage;
		private readonly VisualElement _presetSection;
		private readonly Label _presetHeading;
		private readonly VisualElement _presetList;
		private readonly VisualElement _slotList;
		private readonly Button _partsTab;
		private readonly Button _presetsTab;
		private readonly HashSet<string> _expandedSlots = new HashSet<string>();
		private bool _showPresets;
		private PcEquipmentProjection _projection;
		private string _locale = "en";
		private ContentId _pendingPurchaseId;
		private bool _hasPendingPurchase;
		private bool _purchaseBusy;
		private bool _disposed;

		public PcEquipmentPanelView(VisualElement parent, VisualElement dialogHost, ILocalizationService localization)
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
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("pc-equipment-panel");
			_title = CreateLabel(TitleName, "text-title");
			_rating = CreateLabel(RatingName, "text-primary");
			_balance = CreateLabel(BalanceName, "text-secondary");
			_emptyMessage = CreateLabel("pc-equipment-empty", "text-secondary");
			_presetSection = new VisualElement();
			_presetSection.name = PresetSectionName;
			_presetSection.AddToClassList("pc-equipment-section");
			_presetHeading = CreateLabel(PresetSectionName + "-title", "text-title");
			_presetList = new VisualElement();
			_presetList.name = PresetListName;
			_presetList.AddToClassList("pc-equipment-presets");
			_presetSection.Add(_presetHeading);
			_presetSection.Add(_presetList);
			_slotList = new VisualElement();
			_slotList.name = SlotListName;
			_slotList.AddToClassList("pc-equipment-slots");
			VisualElement content = SharedUiComponents.CreateSplit(_root, PictureName, out VisualElement picture);
			picture.AddToClassList("split-picture--pc");
			picture.Add(_rating);

			VisualElement tabs = new VisualElement();
			tabs.AddToClassList("sub-tabs");
			_partsTab = SharedUiComponents.CreateSubTab(tabs, PartsTabName, () => ShowPresets(false));
			_presetsTab = SharedUiComponents.CreateSubTab(tabs, PresetsTabName, () => ShowPresets(true));
			content.Add(_title);
			content.Add(tabs);
			content.Add(_balance);
			content.Add(_emptyMessage);
			content.Add(_presetSection);
			content.Add(_slotList);
			parent.Add(_root);
			_confirmationDialog = new ConfirmationDialogView(
				dialogHost,
				_localization,
				ConfirmationRootName,
				ConfirmationTitleName,
				ConfirmationMessageName,
				ConfirmButtonName,
				CancelButtonName);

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
			_pendingPurchaseId = default(ContentId);
			_hasPendingPurchase = false;
			_purchaseBusy = false;
			_confirmationDialog.Dismiss();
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
			_confirmationDialog.RefreshLocalizedText();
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
			_confirmationDialog.Dispose();
			_root.RemoveFromHierarchy();
		}

		private void RefreshContent()
		{
			_title.text = _localization.Get("pc.equipment.title");
			_partsTab.text = _localization.Get("pc.equipment.parts.title");
			_presetsTab.text = _localization.Get("pc.equipment.presets.title");
			_presetList.Clear();
			_slotList.Clear();

			if (_projection == null)
			{
				_presetSection.style.display = DisplayStyle.None;
				_rating.style.display = DisplayStyle.None;
				_balance.style.display = DisplayStyle.None;
				_emptyMessage.style.display = DisplayStyle.Flex;
				_emptyMessage.text = _localization.Get("pc.equipment.unavailable");

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_rating.style.display = DisplayStyle.Flex;
			_balance.style.display = DisplayStyle.Flex;
			ShowPresets(_showPresets);
			_emptyMessage.style.display = DisplayStyle.None;
			_rating.text = _localization.Get("pc.equipment.rating", _projection.CurrentRating.ToString("N0", culture));
			_balance.text = _localization.Get("pc.equipment.balance", FormatMoney(_projection.BalanceMinor, culture));
			_presetHeading.text = _localization.Get("pc.equipment.presets.title");

			foreach (PcPresetProjection preset in _projection.Presets)
			{
				_presetList.Add(CreatePreset(preset, culture));
			}

			foreach (PcEquipmentSlotProjection slot in _projection.Slots)
			{
				_slotList.Add(CreateSlot(slot, culture));
			}
		}

		private VisualElement CreatePreset(PcPresetProjection preset, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = PresetPrefix + preset.Id.Value;
			card.AddToClassList("pc-equipment-item");
			SharedUiComponents.AddCardBanner(card, "pc");

			Label name = CreateLabel(card.name + "-name", "text-primary");
			name.text = _localization.Get(preset.NameKey);
			Label details = CreateLabel(card.name + "-details", "text-secondary");
			details.text = _localization.Get(
				"pc.equipment.preset.details",
				preset.Tier.ToString("N0", culture),
				FormatMoney(preset.ExpectedPriceMinor, culture),
				preset.ExpectedRating.ToString("N0", culture));
			card.Add(name);
			card.Add(details);

			if (preset.IsCurrentConfiguration)
			{
				Label current = CreateLabel(card.name + "-current", "text-secondary");
				current.text = _localization.Get("pc.equipment.preset.current");
				card.Add(current);
			}

			SharedUiComponents.ArrangeAsRow(card);

			return card;
		}

		private VisualElement CreateSlot(PcEquipmentSlotProjection slot, CultureInfo culture)
		{
			string slotId = slot.Slot.ToString().ToLowerInvariant();
			VisualElement section = new VisualElement();
			section.name = SlotPrefix + slotId;
			section.AddToClassList("pc-equipment-section");
			section.AddToClassList("pc-equipment-slot");

			Label heading = CreateLabel(section.name + "-title", "text-title");
			heading.text = _localization.Get("pc.equipment.slot." + slotId);
			section.Add(heading);

			Label current = CreateLabel(section.name + "-current", "text-body");
			current.text = slot.CurrentItemId.HasValue
				? _localization.Get(
					"pc.equipment.current",
					_localization.Get(slot.CurrentItemNameKey),
					slot.CurrentItemTier.ToString("N0", culture),
					FormatRating(slot.CurrentRatingPoints, culture))
				: _localization.Get("pc.equipment.empty-slot");
			section.Add(current);

			bool isExpanded = _expandedSlots.Contains(slotId);
			bool hasNext = false;
			int otherCount = 0;

			foreach (PcEquipmentItemProjection item in slot.Items)
			{
				if (item.IsEquipped)
				{
					continue;
				}

				VisualElement card = CreateItem(item, culture);
				bool isNext = !hasNext && !item.IsOwned && item.ItemRatingPoints > slot.CurrentRatingPoints;
				hasNext = hasNext || isNext;
				otherCount += isNext ? 0 : 1;
				card.EnableInClassList("pc-equipment-item--next", isNext);
				card.style.display = isNext || isExpanded ? DisplayStyle.Flex : DisplayStyle.None;
				section.Add(card);
			}

			if (otherCount > 0)
			{
				Button toggle = new Button(() => ToggleSlot(slotId));
				toggle.name = SlotTogglePrefix + slotId;
				toggle.AddToClassList("pc-equipment-toggle");
				toggle.text = _localization.Get(isExpanded ? "pc.equipment.less" : "pc.equipment.more");
				section.Add(toggle);
			}

			return section;
		}

		private void ShowPresets(bool showPresets)
		{
			_showPresets = showPresets;
			_presetSection.style.display = showPresets ? DisplayStyle.Flex : DisplayStyle.None;
			_slotList.style.display = showPresets ? DisplayStyle.None : DisplayStyle.Flex;
			_partsTab.EnableInClassList("sub-tab--selected", !showPresets);
			_presetsTab.EnableInClassList("sub-tab--selected", showPresets);
		}

		private void ToggleSlot(string slotId)
		{
			if (!_expandedSlots.Remove(slotId))
			{
				_expandedSlots.Add(slotId);
			}

			RefreshContent();
		}

		private VisualElement CreateItem(PcEquipmentItemProjection item, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = ItemPrefix + item.Id.Value;
			card.AddToClassList("pc-equipment-item");
			SharedUiComponents.AddCardBanner(card, "pc");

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
			SharedUiComponents.ArrangeAsRow(card);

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
			if (_disposed || _purchaseBusy || _projection == null || _hasPendingPurchase)
			{
				return;
			}

			foreach (PcEquipmentSlotProjection slot in _projection.Slots)
			{
				foreach (PcEquipmentItemProjection item in slot.Items)
				{
					if (item.Id != equipmentId || !item.CanPurchase)
					{
						continue;
					}

					_pendingPurchaseId = equipmentId;
					_hasPendingPurchase = true;
					CultureInfo culture = GetCulture(_locale);
					_confirmationDialog.Show(
						"ui.confirmation.title",
						"pc.equipment.confirm.purchase",
						ConfirmPendingPurchase,
						CancelPendingPurchase,
						_localization.Get(item.NameKey),
						FormatMoney(item.PriceMinor, culture),
						FormatMoney(item.SaleRefundMinor, culture),
						FormatMoney(item.NetCostMinor, culture),
						item.CurrentPcRating.ToString("N0", culture),
						item.ProjectedPcRating.ToString("N0", culture));

					return;
				}
			}
		}

		private void ConfirmPendingPurchase()
		{
			if (!_hasPendingPurchase)
			{
				return;
			}

			ContentId equipmentId = _pendingPurchaseId;
			_pendingPurchaseId = default(ContentId);
			_hasPendingPurchase = false;
			PurchaseSubmitted?.Invoke(equipmentId);
		}

		private void CancelPendingPurchase()
		{
			_pendingPurchaseId = default(ContentId);
			_hasPendingPurchase = false;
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