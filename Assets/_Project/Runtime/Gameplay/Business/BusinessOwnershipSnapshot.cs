using System;

namespace CareerXP
{
	public readonly struct BusinessOwnershipSnapshot
	{
		public BusinessOwnershipSnapshot(ContentId businessId, int level, ContentId ownerId, long acquiredAtMinute)
		{
			if (!businessId.IsValid)
			{
				throw new ArgumentException("businessId must be valid", nameof(businessId));
			}

			if (level < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(level), level, "level must be positive");
			}

			if (!ownerId.IsValid)
			{
				throw new ArgumentException("ownerId must be valid", nameof(ownerId));
			}

			if (acquiredAtMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(acquiredAtMinute), acquiredAtMinute, "acquiredAtMinute must not be negative");
			}

			BusinessId = businessId;
			Level = level;
			OwnerId = ownerId;
			AcquiredAtMinute = acquiredAtMinute;
		}

		public ContentId BusinessId { get; }

		public int Level { get; }

		public ContentId OwnerId { get; }

		public long AcquiredAtMinute { get; }
	}
}