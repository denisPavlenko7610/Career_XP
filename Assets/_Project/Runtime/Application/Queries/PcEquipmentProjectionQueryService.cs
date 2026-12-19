using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class PcEquipmentProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<PcEquipmentDefinition> _equipment;

		public PcEquipmentProjectionQueryService(GameState state, ContentCatalog<PcEquipmentDefinition> equipment)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
		}

		public PcEquipmentProjection GetProjection()
		{
			if (_state.Equipment == null)
			{
				throw new InvalidOperationException("The game state has no PC equipment state");
			}

			List<PcEquipmentSlotProjection> slots = new List<PcEquipmentSlotProjection>();
			decimal totalRatingPoints = _state.Equipment.RatingPoints;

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
						item.NameKey,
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

				string currentItemNameKey = currentItem == null ? null : currentItem.NameKey;
				slots.Add(new PcEquipmentSlotProjection(slot, currentItemId, currentItemNameKey, currentRatingPoints, items));
			}

			return new PcEquipmentProjection(_state.Equipment.Rating, _state.Character.MoneyMinor, slots);
		}
	}
}