using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class PcEquipmentProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<PcEquipmentDefinition> _equipment;
		private readonly ContentCatalog<PcPresetDefinition> _presets;
		private readonly WorldMarket _market;

		public PcEquipmentProjectionQueryService(
			GameState state,
			ContentCatalog<PcEquipmentDefinition> equipment,
			ContentCatalog<PcPresetDefinition> presets,
			WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
			_presets = presets ?? throw new ArgumentNullException(nameof(presets));
			_market = market;
		}

		public PcEquipmentProjection GetProjection()
		{
			if (_state.Equipment == null)
			{
				throw new InvalidOperationException("The game state has no PC equipment state");
			}

			List<PcEquipmentSlotProjection> slots = new List<PcEquipmentSlotProjection>();
			List<PcPresetProjection> presets = new List<PcPresetProjection>();
			long minute = _state.Clock.TotalMinutes;
			decimal totalRatingPoints = _state.Equipment.RatingPoints;

			foreach (PcPresetDefinition preset in _presets.All)
			{
				presets.Add(new PcPresetProjection(
					preset.Id,
					ItemEraNameResolver.Resolve(_market, preset.Id, preset.NameKey, minute),
					preset.Tier,
					preset.ExpectedPriceMinor,
					preset.ExpectedRating,
					IsCurrentConfiguration(preset)));
			}

			foreach (PcEquipmentSlot slot in Enum.GetValues(typeof(PcEquipmentSlot)))
			{
				ContentId? currentItemId = null;
				PcEquipmentDefinition currentItem = null;

				if (_state.Equipment.TryGetEquippedItem(slot, out ContentId equippedItemId))
				{
					currentItemId = equippedItemId;
					currentItem = _equipment.Get(equippedItemId);
				}

				decimal currentRatingPoints = currentItem == null ? 0m : currentItem.RatingPoints;
				long saleRefundMinor = currentItem == null
					? 0
					: Money.FromCents(currentItem.PriceMinor).ScaleByBasisPoints(4000).Cents;
				List<PcEquipmentItemProjection> items = new List<PcEquipmentItemProjection>();

				foreach (PcEquipmentDefinition item in _equipment.All)
				{
					if (item.Slot != slot)
					{
						continue;
					}

					bool isEquipped = currentItemId.HasValue && currentItemId.Value == item.Id;
					bool isOwned = _state.Equipment.IsOwned(item.Id);
					decimal projectedRatingPoints = totalRatingPoints - currentRatingPoints + item.RatingPoints;
					Money startingBalance = Money.FromCents(_state.Character.MoneyMinor);
					bool canPayFullPrice = startingBalance.TrySubtract(Money.FromCents(item.PriceMinor), out Money balanceAfterPurchase);
					bool canReceiveRefund = canPayFullPrice
						&& balanceAfterPurchase.TryAdd(Money.FromCents(saleRefundMinor), out Money finalBalance);
					bool canPurchase = !isOwned && canReceiveRefund;

					items.Add(new PcEquipmentItemProjection(
						item.Id,
						ItemEraNameResolver.Resolve(_market, item.Id, item.NameKey, minute),
						item.Tier,
						item.RatingPoints,
						currentRatingPoints,
						_state.Equipment.Rating,
						PcRatingCalculator.Calculate(projectedRatingPoints),
						item.PriceMinor,
						saleRefundMinor,
						item.PriceMinor - saleRefundMinor,
						isOwned,
						isEquipped,
						canPurchase));
				}

				string currentItemNameKey = currentItem == null
					? null
					: ItemEraNameResolver.Resolve(_market, currentItem.Id, currentItem.NameKey, minute);
				int currentItemTier = currentItem == null ? 0 : currentItem.Tier;
				slots.Add(new PcEquipmentSlotProjection(
					slot,
					currentItemId,
					currentItemNameKey,
					currentItemTier,
					currentRatingPoints,
					items));
			}

			return new PcEquipmentProjection(_state.Equipment.Rating, _state.Character.MoneyMinor, slots, presets);
		}

		private bool IsCurrentConfiguration(PcPresetDefinition preset)
		{
			int slotCount = Enum.GetValues(typeof(PcEquipmentSlot)).Length;

			if (preset.EquipmentIds.Count != slotCount || _state.Equipment.EquippedItemCount != slotCount)
			{
				return false;
			}

			HashSet<PcEquipmentSlot> matchedSlots = new HashSet<PcEquipmentSlot>();

			foreach (ContentId equipmentId in preset.EquipmentIds)
			{
				PcEquipmentDefinition item = _equipment.Get(equipmentId);

				if (!matchedSlots.Add(item.Slot)
					|| !_state.Equipment.TryGetEquippedItem(item.Slot, out ContentId equippedItemId)
					|| equippedItemId != equipmentId)
				{
					return false;
				}
			}

			return matchedSlots.Count == slotCount;
		}
	}
}