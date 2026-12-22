using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class AdRewardState
	{
		public const int DailyLimit = 3;
		public const int MaximumClaimIds = 16;

		private readonly List<Guid> _claimIds = new List<Guid>();
		private long _utcDay;
		private int _count;

		public bool CanClaim(long utcDay)
		{
			return utcDay > _utcDay || _count < DailyLimit;
		}

		public bool HasClaimed(Guid claimId)
		{
			return _claimIds.Contains(claimId);
		}

		public void Record(Guid claimId, long utcDay)
		{
			if (claimId == Guid.Empty || HasClaimed(claimId) || !CanClaim(utcDay))
			{
				throw new InvalidOperationException("The ad reward cannot be claimed");
			}

			if (utcDay > _utcDay)
			{
				_utcDay = utcDay;
				_count = 0;
			}

			_count++;
			_claimIds.Add(claimId);

			if (_claimIds.Count > MaximumClaimIds)
			{
				_claimIds.RemoveAt(0);
			}
		}

		public AdRewardSnapshot Capture()
		{
			return new AdRewardSnapshot(_utcDay, _count, _claimIds);
		}

		public void Restore(AdRewardSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			_utcDay = snapshot.UtcDay;
			_count = snapshot.Count;
			_claimIds.Clear();
			_claimIds.AddRange(snapshot.ClaimIds);
		}
	}
}
