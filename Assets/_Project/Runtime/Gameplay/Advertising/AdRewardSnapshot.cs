using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class AdRewardSnapshot
	{
		public AdRewardSnapshot(long utcDay, int count, IReadOnlyList<Guid> claimIds)
		{
			if (utcDay < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(utcDay), utcDay, "utcDay must not be negative");
			}

			if (count < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(count), count, "count must not be negative");
			}

			UtcDay = utcDay;
			Count = count;
			ClaimIds = claimIds != null ? new List<Guid>(claimIds).AsReadOnly() : new List<Guid>().AsReadOnly();
		}

		public static AdRewardSnapshot Empty
		{
			get { return new AdRewardSnapshot(0, 0, null); }
		}

		public long UtcDay { get; }

		public int Count { get; }

		public IReadOnlyList<Guid> ClaimIds { get; }
	}
}
