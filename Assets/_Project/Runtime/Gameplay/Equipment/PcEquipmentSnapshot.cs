using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class PcEquipmentSnapshot
	{
		private readonly ReadOnlyCollection<ContentId> _ownedItemIds;
		private readonly ReadOnlyCollection<ContentId> _equippedItemIds;

		public PcEquipmentSnapshot(IEnumerable<ContentId> ownedItemIds, IEnumerable<ContentId> equippedItemIds)
		{
			if (ownedItemIds == null)
			{
				throw new ArgumentNullException(nameof(ownedItemIds));
			}

			if (equippedItemIds == null)
			{
				throw new ArgumentNullException(nameof(equippedItemIds));
			}

			List<ContentId> owned = new List<ContentId>();
			HashSet<ContentId> ownedSet = new HashSet<ContentId>();

			foreach (ContentId itemId in ownedItemIds)
			{
				if (!itemId.IsValid || !ownedSet.Add(itemId))
				{
					throw new ArgumentException("Owned equipment ids must be unique valid ids", nameof(ownedItemIds));
				}

				owned.Add(itemId);
			}

			List<ContentId> equipped = new List<ContentId>();
			HashSet<ContentId> equippedSet = new HashSet<ContentId>();

			foreach (ContentId itemId in equippedItemIds)
			{
				if (!itemId.IsValid || !ownedSet.Contains(itemId) || !equippedSet.Add(itemId))
				{
					throw new ArgumentException("Equipped equipment ids must be unique owned ids", nameof(equippedItemIds));
				}

				equipped.Add(itemId);
			}

			_ownedItemIds = owned.AsReadOnly();
			_equippedItemIds = equipped.AsReadOnly();
		}

		public IReadOnlyList<ContentId> OwnedItemIds
		{
			get { return _ownedItemIds; }
		}

		public IReadOnlyList<ContentId> EquippedItemIds
		{
			get { return _equippedItemIds; }
		}
	}
}