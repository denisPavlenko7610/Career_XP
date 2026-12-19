using System;
using System.Collections.Generic;

namespace CareerXP
{
	public enum PcEquipmentChangeResult
	{
		Equipped,
		Replaced,
		AlreadyEquipped,
		NotOwned,
		WrongSlot
	}

	public enum PcEquipmentPresetResult
	{
		Applied,
		AlreadyApplied,
		NotOwned,
		InvalidPreset
	}

	public enum PcEquipmentTradeResult
	{
		Purchased,
		Sold,
		AlreadyOwned,
		NotOwned,
		InsufficientFunds,
		WalletLimitExceeded,
		InvalidPreset
	}

	public sealed class PcEquipmentState
	{
		private readonly Dictionary<ContentId, PcEquipmentDefinition> _availableItems = new Dictionary<ContentId, PcEquipmentDefinition>();
		private readonly Dictionary<ContentId, PcEquipmentDefinition> _ownedItems = new Dictionary<ContentId, PcEquipmentDefinition>();
		private Dictionary<PcEquipmentSlot, ContentId> _equippedItems = new Dictionary<PcEquipmentSlot, ContentId>();

		public PcEquipmentState()
		{
		}

		public PcEquipmentState(IEnumerable<PcEquipmentDefinition> availableItems)
		{
			if (availableItems == null)
			{
				throw new ArgumentNullException(nameof(availableItems));
			}

			foreach (PcEquipmentDefinition item in availableItems)
			{
				if (item == null)
				{
					throw new ArgumentException("Available equipment contains a null definition", nameof(availableItems));
				}

				_availableItems.Add(item.Id, item);
			}
		}

		public int OwnedItemCount
		{
			get { return _ownedItems.Count; }
		}

		public int EquippedItemCount
		{
			get { return _equippedItems.Count; }
		}

		public decimal RatingPoints
		{
			get
			{
				decimal ratingPoints = 0m;

				foreach (KeyValuePair<PcEquipmentSlot, ContentId> equippedItem in _equippedItems)
				{
					ratingPoints += _ownedItems[equippedItem.Value].RatingPoints;
				}

				return ratingPoints;
			}
		}

		public int Rating
		{
			get { return PcRatingCalculator.Calculate(RatingPoints); }
		}

		public bool TryAddOwnedItem(PcEquipmentDefinition item)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			if (_ownedItems.ContainsKey(item.Id))
			{
				return false;
			}

			_availableItems[item.Id] = item;
			_ownedItems.Add(item.Id, item);

			return true;
		}

		public PcEquipmentTradeResult Purchase(PcEquipmentDefinition item, Wallet wallet, out long moneyDeltaMinor)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			moneyDeltaMinor = 0;

			if (_ownedItems.ContainsKey(item.Id))
			{
				return PcEquipmentTradeResult.AlreadyOwned;
			}

			Money startingBalance = wallet.Balance;

			if (!startingBalance.TrySubtract(Money.FromCents(item.PriceMinor), out Money balanceAfterPurchase))
			{
				return PcEquipmentTradeResult.InsufficientFunds;
			}

			ContentId replacedItemId = default;
			Money salePrice = Money.Zero;

			if (_equippedItems.TryGetValue(item.Slot, out replacedItemId))
			{
				PcEquipmentDefinition replacedItem = _ownedItems[replacedItemId];
				salePrice = Money.FromCents(replacedItem.PriceMinor).ScaleByBasisPoints(4000);
			}

			if (!balanceAfterPurchase.TryAdd(salePrice, out Money finalBalance))
			{
				return PcEquipmentTradeResult.WalletLimitExceeded;
			}

			_availableItems[item.Id] = item;
			_ownedItems.Add(item.Id, item);

			if (replacedItemId.IsValid)
			{
				_ownedItems.Remove(replacedItemId);
			}

			_equippedItems[item.Slot] = item.Id;
			wallet.Restore(finalBalance);
			moneyDeltaMinor = finalBalance.Cents - startingBalance.Cents;

			return PcEquipmentTradeResult.Purchased;
		}

		public PcEquipmentTradeResult Sell(ContentId itemId, Wallet wallet, out long moneyDeltaMinor)
		{
			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			moneyDeltaMinor = 0;

			if (!_ownedItems.TryGetValue(itemId, out PcEquipmentDefinition item))
			{
				return PcEquipmentTradeResult.NotOwned;
			}

			Money salePrice = Money.FromCents(item.PriceMinor).ScaleByBasisPoints(4000);
			Money startingBalance = wallet.Balance;

			if (!startingBalance.TryAdd(salePrice, out Money finalBalance))
			{
				return PcEquipmentTradeResult.WalletLimitExceeded;
			}

			_ownedItems.Remove(itemId);

			if (_equippedItems.TryGetValue(item.Slot, out ContentId equippedItemId) && equippedItemId == itemId)
			{
				_equippedItems.Remove(item.Slot);
			}

			wallet.Restore(finalBalance);
			moneyDeltaMinor = finalBalance.Cents - startingBalance.Cents;

			return PcEquipmentTradeResult.Sold;
		}

		public PcEquipmentTradeResult PurchasePreset(PcPresetDefinition preset, Wallet wallet, out long moneyDeltaMinor)
		{
			if (preset == null)
			{
				throw new ArgumentNullException(nameof(preset));
			}

			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			moneyDeltaMinor = 0;
			int slotCount = Enum.GetValues(typeof(PcEquipmentSlot)).Length;

			if (preset.EquipmentIds.Count != slotCount)
			{
				return PcEquipmentTradeResult.InvalidPreset;
			}

			Dictionary<PcEquipmentSlot, ContentId> replacement = new Dictionary<PcEquipmentSlot, ContentId>();
			long priceMinor = 0;
			decimal ratingPoints = 0m;

			foreach (ContentId equipmentId in preset.EquipmentIds)
			{
				if (!_availableItems.TryGetValue(equipmentId, out PcEquipmentDefinition item))
				{
					return PcEquipmentTradeResult.InvalidPreset;
				}

				if (item.Tier != preset.Tier || replacement.ContainsKey(item.Slot))
				{
					return PcEquipmentTradeResult.InvalidPreset;
				}

				if (_ownedItems.ContainsKey(item.Id))
				{
					return PcEquipmentTradeResult.AlreadyOwned;
				}

				if (item.PriceMinor > long.MaxValue - priceMinor || item.RatingPoints > decimal.MaxValue - ratingPoints)
				{
					return PcEquipmentTradeResult.InvalidPreset;
				}

				priceMinor += item.PriceMinor;
				ratingPoints += item.RatingPoints;
				replacement.Add(item.Slot, item.Id);
			}

			if (replacement.Count != slotCount
				|| priceMinor != preset.ExpectedPriceMinor
				|| PcRatingCalculator.Calculate(ratingPoints) != preset.ExpectedRating)
			{
				return PcEquipmentTradeResult.InvalidPreset;
			}

			Money startingBalance = wallet.Balance;

			if (!startingBalance.TrySubtract(Money.FromCents(preset.ExpectedPriceMinor), out Money balanceAfterPurchase))
			{
				return PcEquipmentTradeResult.InsufficientFunds;
			}

			Money replacementSalePrice = Money.Zero;

			foreach (ContentId equippedItemId in _equippedItems.Values)
			{
				PcEquipmentDefinition equippedItem = _ownedItems[equippedItemId];
				Money itemSalePrice = Money.FromCents(equippedItem.PriceMinor).ScaleByBasisPoints(4000);

				if (!replacementSalePrice.TryAdd(itemSalePrice, out Money totalReplacementSalePrice))
				{
					return PcEquipmentTradeResult.WalletLimitExceeded;
				}

				replacementSalePrice = totalReplacementSalePrice;
			}

			if (!balanceAfterPurchase.TryAdd(replacementSalePrice, out Money finalBalance))
			{
				return PcEquipmentTradeResult.WalletLimitExceeded;
			}

			foreach (ContentId equippedItemId in _equippedItems.Values)
			{
				_ownedItems.Remove(equippedItemId);
			}

			foreach (KeyValuePair<PcEquipmentSlot, ContentId> item in replacement)
			{
				_ownedItems.Add(item.Value, _availableItems[item.Value]);
			}

			_equippedItems = replacement;
			wallet.Restore(finalBalance);
			moneyDeltaMinor = finalBalance.Cents - startingBalance.Cents;

			return PcEquipmentTradeResult.Purchased;
		}

		public bool IsOwned(ContentId itemId)
		{
			return _ownedItems.ContainsKey(itemId);
		}

		public PcEquipmentSnapshot Capture()
		{
			List<ContentId> ownedItemIds = new List<ContentId>(_ownedItems.Keys);
			List<ContentId> equippedItemIds = new List<ContentId>(_equippedItems.Values);
			ownedItemIds.Sort((left, right) => string.CompareOrdinal(left.Value, right.Value));
			equippedItemIds.Sort((left, right) => string.CompareOrdinal(left.Value, right.Value));

			return new PcEquipmentSnapshot(ownedItemIds, equippedItemIds);
		}

		public void Restore(PcEquipmentSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			Dictionary<ContentId, PcEquipmentDefinition> ownedItems = new Dictionary<ContentId, PcEquipmentDefinition>();

			foreach (ContentId itemId in snapshot.OwnedItemIds)
			{
				if (!_availableItems.TryGetValue(itemId, out PcEquipmentDefinition item))
				{
					throw new InvalidOperationException("Saved equipment item is missing from the catalog: " + itemId.Value);
				}

				ownedItems.Add(itemId, item);
			}

			Dictionary<PcEquipmentSlot, ContentId> equippedItems = new Dictionary<PcEquipmentSlot, ContentId>();

			foreach (ContentId itemId in snapshot.EquippedItemIds)
			{
				if (!ownedItems.TryGetValue(itemId, out PcEquipmentDefinition item) || equippedItems.ContainsKey(item.Slot))
				{
					throw new InvalidOperationException("Saved equipment loadout is invalid: " + itemId.Value);
				}

				equippedItems.Add(item.Slot, itemId);
			}

			_ownedItems.Clear();

			foreach (KeyValuePair<ContentId, PcEquipmentDefinition> item in ownedItems)
			{
				_ownedItems.Add(item.Key, item.Value);
			}

			_equippedItems = equippedItems;
		}

		public PcEquipmentChangeResult Equip(PcEquipmentSlot slot, ContentId itemId)
		{
			ValidateSlot(slot);

			if (!_ownedItems.TryGetValue(itemId, out PcEquipmentDefinition item))
			{
				return PcEquipmentChangeResult.NotOwned;
			}

			if (item.Slot != slot)
			{
				return PcEquipmentChangeResult.WrongSlot;
			}

			if (_equippedItems.TryGetValue(slot, out ContentId currentItemId) && currentItemId == itemId)
			{
				return PcEquipmentChangeResult.AlreadyEquipped;
			}

			PcEquipmentChangeResult result = _equippedItems.ContainsKey(slot)
				? PcEquipmentChangeResult.Replaced
				: PcEquipmentChangeResult.Equipped;
			_equippedItems[slot] = itemId;

			return result;
		}

		public PcEquipmentPresetResult ApplyPreset(PcPresetDefinition preset)
		{
			if (preset == null)
			{
				throw new ArgumentNullException(nameof(preset));
			}

			int slotCount = Enum.GetValues(typeof(PcEquipmentSlot)).Length;

			if (preset.EquipmentIds.Count != slotCount)
			{
				return PcEquipmentPresetResult.InvalidPreset;
			}

			Dictionary<PcEquipmentSlot, ContentId> replacement = new Dictionary<PcEquipmentSlot, ContentId>();
			long priceMinor = 0;
			decimal ratingPoints = 0m;

			foreach (ContentId equipmentId in preset.EquipmentIds)
			{
				if (!_ownedItems.TryGetValue(equipmentId, out PcEquipmentDefinition item))
				{
					return PcEquipmentPresetResult.NotOwned;
				}

				if (item.Tier != preset.Tier || replacement.ContainsKey(item.Slot))
				{
					return PcEquipmentPresetResult.InvalidPreset;
				}

				if (item.PriceMinor > long.MaxValue - priceMinor || item.RatingPoints > decimal.MaxValue - ratingPoints)
				{
					return PcEquipmentPresetResult.InvalidPreset;
				}

				priceMinor += item.PriceMinor;
				ratingPoints += item.RatingPoints;
				replacement.Add(item.Slot, item.Id);
			}

			if (replacement.Count != slotCount
				|| priceMinor != preset.ExpectedPriceMinor
				|| PcRatingCalculator.Calculate(ratingPoints) != preset.ExpectedRating)
			{
				return PcEquipmentPresetResult.InvalidPreset;
			}

			if (_equippedItems.Count == replacement.Count)
			{
				bool matches = true;

				foreach (KeyValuePair<PcEquipmentSlot, ContentId> item in replacement)
				{
					if (!_equippedItems.TryGetValue(item.Key, out ContentId equippedId) || equippedId != item.Value)
					{
						matches = false;

						break;
					}
				}

				if (matches)
				{
					return PcEquipmentPresetResult.AlreadyApplied;
				}
			}

			_equippedItems = replacement;

			return PcEquipmentPresetResult.Applied;
		}

		public bool TryGetEquippedItem(PcEquipmentSlot slot, out ContentId itemId)
		{
			ValidateSlot(slot);

			return _equippedItems.TryGetValue(slot, out itemId);
		}

		private static void ValidateSlot(PcEquipmentSlot slot)
		{
			if (!Enum.IsDefined(typeof(PcEquipmentSlot), slot))
			{
				throw new ArgumentOutOfRangeException(nameof(slot), slot, "slot must be a defined PC equipment slot");
			}
		}
	}
}