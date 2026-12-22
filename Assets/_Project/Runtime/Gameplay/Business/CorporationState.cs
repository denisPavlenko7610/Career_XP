using System;

namespace CareerXP
{
	public sealed class CorporationState
	{
		private CorporationSnapshot _snapshot;

		public CorporationState(CorporationSnapshot snapshot = null)
		{
			_snapshot = snapshot ?? CorporationSnapshot.Empty;
		}

		public bool IsCreated
		{
			get { return _snapshot.IsCreated; }
		}

		public long CreatedAtMinute
		{
			get { return _snapshot.CreatedAtMinute; }
		}

		public CorporationSnapshot Capture()
		{
			return _snapshot;
		}

		public void Restore(CorporationSnapshot snapshot)
		{
			_snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
		}

		public bool TryCreate(long minute)
		{
			if (minute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minute), minute, "minute must not be negative");
			}

			if (IsCreated)
			{
				return false;
			}

			_snapshot = new CorporationSnapshot(true, minute);

			return true;
		}
	}
}