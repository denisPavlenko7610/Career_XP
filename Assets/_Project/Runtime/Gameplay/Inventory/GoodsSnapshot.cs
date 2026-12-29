using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class GoodsSnapshot
	{
		private readonly ReadOnlyCollection<ContentId> _ownedGoodsIds;

		public GoodsSnapshot(IEnumerable<ContentId> ownedGoodsIds)
		{
			if (ownedGoodsIds == null)
			{
				throw new ArgumentNullException(nameof(ownedGoodsIds));
			}

			List<ContentId> owned = new List<ContentId>();
			HashSet<ContentId> unique = new HashSet<ContentId>();

			foreach (ContentId goodsId in ownedGoodsIds)
			{
				if (!goodsId.IsValid || !unique.Add(goodsId))
				{
					throw new ArgumentException("Owned goods ids must be unique valid ids", nameof(ownedGoodsIds));
				}

				owned.Add(goodsId);
			}

			_ownedGoodsIds = owned.AsReadOnly();
		}

		public static GoodsSnapshot Empty { get; } = new GoodsSnapshot(Array.Empty<ContentId>());

		public IReadOnlyList<ContentId> OwnedGoodsIds
		{
			get { return _ownedGoodsIds; }
		}
	}
}
