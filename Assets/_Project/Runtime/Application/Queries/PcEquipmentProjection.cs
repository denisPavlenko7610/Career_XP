using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class PcEquipmentProjection
	{
		private readonly IReadOnlyList<PcEquipmentSlotProjection> _slots;
		private readonly IReadOnlyList<PcPresetProjection> _presets;

		internal PcEquipmentProjection(
			int currentRating,
			long balanceMinor,
			IEnumerable<PcEquipmentSlotProjection> slots,
			IEnumerable<PcPresetProjection> presets)
		{
			if (currentRating < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentRating));
			}

			if (balanceMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(balanceMinor));
			}

			if (slots == null)
			{
				throw new ArgumentNullException(nameof(slots));
			}

			if (presets == null)
			{
				throw new ArgumentNullException(nameof(presets));
			}

			CurrentRating = currentRating;
			BalanceMinor = balanceMinor;
			_slots = new List<PcEquipmentSlotProjection>(slots).AsReadOnly();
			_presets = new List<PcPresetProjection>(presets).AsReadOnly();
		}

		public int CurrentRating { get; }

		public long BalanceMinor { get; }

		public IReadOnlyList<PcPresetProjection> Presets
		{
			get { return _presets; }
		}

		public IReadOnlyList<PcEquipmentSlotProjection> Slots
		{
			get { return _slots; }
		}
	}

	public sealed class PcPresetProjection
	{
		internal PcPresetProjection(
			ContentId id,
			string nameKey,
			int tier,
			long expectedPriceMinor,
			int expectedRating,
			bool isCurrentConfiguration)
		{
			if (!id.IsValid)
			{
				throw new ArgumentException("Preset id must be valid", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(nameKey))
			{
				throw new ArgumentException("Preset name key must not be empty", nameof(nameKey));
			}

			if (tier <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tier));
			}

			if (expectedPriceMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(expectedPriceMinor));
			}

			if (expectedRating < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(expectedRating));
			}

			Id = id;
			NameKey = nameKey;
			Tier = tier;
			ExpectedPriceMinor = expectedPriceMinor;
			ExpectedRating = expectedRating;
			IsCurrentConfiguration = isCurrentConfiguration;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Tier { get; }

		public long ExpectedPriceMinor { get; }

		public int ExpectedRating { get; }

		public bool IsCurrentConfiguration { get; }
	}

	public sealed class PcEquipmentSlotProjection
	{
		private readonly IReadOnlyList<PcEquipmentItemProjection> _items;

		internal PcEquipmentSlotProjection(
			PcEquipmentSlot slot,
			ContentId? currentItemId,
			string currentItemNameKey,
			int currentItemTier,
			decimal currentRatingPoints,
			IEnumerable<PcEquipmentItemProjection> items)
		{
			if (!Enum.IsDefined(typeof(PcEquipmentSlot), slot))
			{
				throw new ArgumentOutOfRangeException(nameof(slot));
			}

			if (currentRatingPoints < 0m)
			{
				throw new ArgumentOutOfRangeException(nameof(currentRatingPoints));
			}

			if (currentItemTier < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentItemTier));
			}

			if (items == null)
			{
				throw new ArgumentNullException(nameof(items));
			}

			if (currentItemId.HasValue != !string.IsNullOrWhiteSpace(currentItemNameKey)
				|| currentItemId.HasValue != (currentItemTier > 0))
			{
				throw new ArgumentException("Current item id, name key and tier must be provided together");
			}

			Slot = slot;
			CurrentItemId = currentItemId;
			CurrentItemNameKey = currentItemNameKey;
			CurrentItemTier = currentItemTier;
			CurrentRatingPoints = currentRatingPoints;
			_items = new List<PcEquipmentItemProjection>(items).AsReadOnly();
		}

		public PcEquipmentSlot Slot { get; }

		public ContentId? CurrentItemId { get; }

		public string CurrentItemNameKey { get; }

		public int CurrentItemTier { get; }

		public decimal CurrentRatingPoints { get; }

		public IReadOnlyList<PcEquipmentItemProjection> Items
		{
			get { return _items; }
		}
	}

	public sealed class PcEquipmentItemProjection
	{
		internal PcEquipmentItemProjection(
			ContentId id,
			string nameKey,
			int tier,
			decimal itemRatingPoints,
			decimal currentRatingPoints,
			int currentPcRating,
			int projectedPcRating,
			long priceMinor,
			long saleRefundMinor,
			long netCostMinor,
			bool isOwned,
			bool isEquipped,
			bool canPurchase)
		{
			Id = id;
			NameKey = nameKey;
			Tier = tier;
			ItemRatingPoints = itemRatingPoints;
			CurrentRatingPoints = currentRatingPoints;
			CurrentPcRating = currentPcRating;
			ProjectedPcRating = projectedPcRating;
			PriceMinor = priceMinor;
			SaleRefundMinor = saleRefundMinor;
			NetCostMinor = netCostMinor;
			IsOwned = isOwned;
			IsEquipped = isEquipped;
			CanPurchase = canPurchase;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Tier { get; }

		public decimal ItemRatingPoints { get; }

		public decimal CurrentRatingPoints { get; }

		public int CurrentPcRating { get; }

		public int ProjectedPcRating { get; }

		public long PriceMinor { get; }

		public long SaleRefundMinor { get; }

		public long NetCostMinor { get; }

		public bool IsOwned { get; }

		public bool IsEquipped { get; }

		public bool CanPurchase { get; }
	}
}