using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class HousingState
	{
		private HousingSnapshot _snapshot;

		public HousingState(HousingSnapshot snapshot = null)
		{
			_snapshot = snapshot ?? HousingSnapshot.Starting;
		}

		public ContentId ActiveHousingId
		{
			get { return _snapshot.ActiveHousingId; }
		}

		public long MonthlyRentMinor
		{
			get { return _snapshot.MonthlyRentMinor; }
		}

		public long NextRentPaymentMinute
		{
			get { return _snapshot.NextRentPaymentMinute; }
		}

		public bool HasRental
		{
			get { return _snapshot.HasRental; }
		}

		public IReadOnlyList<ContentId> OwnedHousingIds
		{
			get { return _snapshot.OwnedHousingIds; }
		}

		public bool Owns(ContentId housingId)
		{
			return _snapshot.Owns(housingId);
		}

		public HousingSnapshot Capture()
		{
			return _snapshot;
		}

		public void Restore(HousingSnapshot snapshot)
		{
			_snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
		}

		public void SetAddress(ContentId housingId, long monthlyRentMinor, long nextRentPaymentMinute)
		{
			_snapshot = new HousingSnapshot(housingId, monthlyRentMinor, nextRentPaymentMinute, _snapshot.OwnedHousingIds);
		}

		public bool Purchase(ContentId housingId)
		{
			if (!housingId.IsValid || Owns(housingId))
			{
				return false;
			}

			List<ContentId> ownedHousingIds = new List<ContentId>(_snapshot.OwnedHousingIds)
			{
				housingId
			};
			_snapshot = new HousingSnapshot(housingId, 0, 0, ownedHousingIds);

			return true;
		}

		public bool Sell(ContentId housingId)
		{
			if (!Owns(housingId))
			{
				return false;
			}

			List<ContentId> ownedHousingIds = new List<ContentId>(_snapshot.OwnedHousingIds);
			ownedHousingIds.Remove(housingId);

			if (_snapshot.ActiveHousingId == housingId)
			{
				_snapshot = new HousingSnapshot(HousingSnapshot.Starting.ActiveHousingId, 0, 0, ownedHousingIds);
			}
			else
			{
				_snapshot = new HousingSnapshot(
					_snapshot.ActiveHousingId,
					_snapshot.MonthlyRentMinor,
					_snapshot.NextRentPaymentMinute,
					ownedHousingIds);
			}

			return true;
		}

		public void MoveToBasicHousing()
		{
			_snapshot = new HousingSnapshot(HousingSnapshot.Starting.ActiveHousingId, 0, 0, _snapshot.OwnedHousingIds);
		}
	}
}