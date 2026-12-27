using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class BusinessSnapshot
	{
		public const string PlayerOwnerIdValue = "player.main";

		private readonly ReadOnlyCollection<BusinessOwnershipSnapshot> _ownedBusinesses;

		public BusinessSnapshot(IEnumerable<BusinessOwnershipSnapshot> ownedBusinesses = null)
		{
			List<BusinessOwnershipSnapshot> items = new List<BusinessOwnershipSnapshot>();
			HashSet<ContentId> businessIds = new HashSet<ContentId>();

			foreach (BusinessOwnershipSnapshot business in ownedBusinesses ?? new BusinessOwnershipSnapshot[0])
			{
				if (!business.BusinessId.IsValid
					|| business.Level < 1
					|| !business.OwnerId.IsValid
					|| business.AcquiredAtMinute < 0
					|| !businessIds.Add(business.BusinessId))
				{
					throw new ArgumentException("Owned businesses must have unique valid ids, positive levels, valid owners and non-negative acquisition minutes", nameof(ownedBusinesses));
				}

				items.Add(business);
			}

			items.Sort((left, right) => left.BusinessId.CompareTo(right.BusinessId));
			_ownedBusinesses = items.AsReadOnly();
		}

		public IReadOnlyList<BusinessOwnershipSnapshot> OwnedBusinesses
		{
			get { return _ownedBusinesses; }
		}

		public static ContentId PlayerOwnerId
		{
			get { return ContentId.Create(PlayerOwnerIdValue); }
		}

		public static BusinessSnapshot Empty
		{
			get { return new BusinessSnapshot(); }
		}

		public bool Owns(ContentId businessId)
		{

			return TryGet(businessId, out BusinessOwnershipSnapshot business);
		}

		public bool TryGet(ContentId businessId, out BusinessOwnershipSnapshot business)
		{
			for (int index = 0; index < _ownedBusinesses.Count; index++)
			{
				if (_ownedBusinesses[index].BusinessId == businessId)
				{
					business = _ownedBusinesses[index];

					return true;
				}

			}

			business = default;

			return false;
		}
	}
}