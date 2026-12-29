using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GoodsProjection
	{
		internal GoodsProjection(IEnumerable<GoodsItemProjection> items, int totalCount, int ownedCount, int restBonusBps)
		{
			if (items == null)
			{
				throw new ArgumentNullException(nameof(items));
			}

			Items = new List<GoodsItemProjection>(items).AsReadOnly();
			TotalCount = totalCount;
			OwnedCount = ownedCount;
			RestBonusBps = restBonusBps;
		}

		public IReadOnlyList<GoodsItemProjection> Items { get; }

		public int TotalCount { get; }

		public int OwnedCount { get; }

		public int RestBonusBps { get; }
	}

	public sealed class GoodsItemProjection
	{
		internal GoodsItemProjection(GoodsDefinition definition, bool isOwned, bool isReleased, bool canPurchase)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			IsOwned = isOwned;
			IsReleased = isReleased;
			CanPurchase = canPurchase;
		}

		public GoodsDefinition Definition { get; }

		public bool IsOwned { get; }

		public bool IsReleased { get; }

		public bool CanPurchase { get; }

		public int RestBonusBps
		{
			get { return Definition.Comfort * GoodsState.BasisPointsPerComfortPoint; }
		}
	}
}
