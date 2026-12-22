using System;

namespace CareerXP
{
	public sealed class CorporationSnapshot
	{
		public CorporationSnapshot(bool isCreated = false, long createdAtMinute = -1)
		{
			if (isCreated && createdAtMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(createdAtMinute), createdAtMinute, "createdAtMinute must not be negative when the corporation is created");
			}

			if (!isCreated && createdAtMinute != -1)
			{
				throw new ArgumentOutOfRangeException(nameof(createdAtMinute), createdAtMinute, "createdAtMinute must be -1 when the corporation is not created");
			}

			IsCreated = isCreated;
			CreatedAtMinute = createdAtMinute;
		}

		public bool IsCreated { get; }

		public long CreatedAtMinute { get; }

		public static CorporationSnapshot Empty
		{
			get { return new CorporationSnapshot(); }
		}
	}
}