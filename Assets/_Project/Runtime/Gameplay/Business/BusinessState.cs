using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class BusinessState
	{
		private BusinessSnapshot _snapshot;

		public BusinessState(BusinessSnapshot snapshot = null)
		{
			_snapshot = snapshot ?? BusinessSnapshot.Empty;
		}

		public IReadOnlyList<BusinessOwnershipSnapshot> OwnedBusinesses
		{
			get { return _snapshot.OwnedBusinesses; }
		}

		public bool Owns(ContentId businessId)
		{
			return _snapshot.Owns(businessId);
		}

		public bool TryGet(ContentId businessId, out BusinessOwnershipSnapshot business)
		{
			return _snapshot.TryGet(businessId, out business);
		}

		public BusinessSnapshot Capture()
		{
			return _snapshot;
		}

		public void Restore(BusinessSnapshot snapshot)
		{
			_snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
		}

		public bool TryPurchase(ContentId businessId, ContentId ownerId, long acquiredAtMinute)
		{
			if (Owns(businessId))
			{
				return false;
			}

			List<BusinessOwnershipSnapshot> ownedBusinesses = new List<BusinessOwnershipSnapshot>(_snapshot.OwnedBusinesses)
			{
				new BusinessOwnershipSnapshot(businessId, 1, ownerId, acquiredAtMinute)
			};
			_snapshot = new BusinessSnapshot(ownedBusinesses);

			return true;
		}

		public bool TryUpgrade(ContentId businessId, int maxLevel)
		{
			if (maxLevel <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "maxLevel must be positive");
			}

			if (!TryGet(businessId, out BusinessOwnershipSnapshot current) || current.Level >= maxLevel)
			{
				return false;
			}

			List<BusinessOwnershipSnapshot> ownedBusinesses = new List<BusinessOwnershipSnapshot>(_snapshot.OwnedBusinesses.Count);

			for (int index = 0; index < _snapshot.OwnedBusinesses.Count; index++)
			{
				BusinessOwnershipSnapshot business = _snapshot.OwnedBusinesses[index];
				ownedBusinesses.Add(business.BusinessId == businessId
					? new BusinessOwnershipSnapshot(business.BusinessId, checked(business.Level + 1), business.OwnerId, business.AcquiredAtMinute)
					: business);
			}

			_snapshot = new BusinessSnapshot(ownedBusinesses);

			return true;
		}
	}
}