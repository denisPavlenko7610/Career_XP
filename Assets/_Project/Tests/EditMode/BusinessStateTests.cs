using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessStateTests
	{
		private static BusinessState CreateState(ContentId businessId, int level, ContentId ownerId, long acquiredAtMinute)
		{
			BusinessSnapshot snapshot = new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(businessId, level, ownerId, acquiredAtMinute)
			});

			return new BusinessState(snapshot);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void TryUpgrade_NonPositiveMaxLevel_ThrowsArgumentOutOfRangeException(int maxLevel)
		{
			ContentId businessId = ContentId.Create("classic.business.01");
			BusinessState state = new BusinessState();

			Assert.Throws<ArgumentOutOfRangeException>(() => state.TryUpgrade(businessId, maxLevel));
		}

		[Test]
		public void TryUpgrade_OwnedBusinessBelowMaxLevel_IncrementsLevelAndPreservesOwnership()
		{
			ContentId businessId = ContentId.Create("classic.business.01");
			ContentId ownerId = BusinessSnapshot.PlayerOwnerId;
			BusinessState state = CreateState(businessId, 1, ownerId, 123);

			bool upgraded = state.TryUpgrade(businessId, 2);

			Assert.IsTrue(upgraded);
			Assert.IsTrue(state.TryGet(businessId, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(2, ownership.Level);
			Assert.AreEqual(ownerId, ownership.OwnerId);
			Assert.AreEqual(123, ownership.AcquiredAtMinute);
		}

		[Test]
		public void TryUpgrade_AlreadyAtMaxLevel_ReturnsFalseWithoutChangingSnapshot()
		{
			ContentId businessId = ContentId.Create("classic.business.01");
			BusinessSnapshot snapshot = new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(businessId, 2, BusinessSnapshot.PlayerOwnerId, 123)
			});
			BusinessState state = new BusinessState(snapshot);

			bool upgraded = state.TryUpgrade(businessId, 2);

			Assert.IsFalse(upgraded);
			Assert.AreSame(snapshot, state.Capture());
			Assert.IsTrue(state.TryGet(businessId, out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(2, ownership.Level);
		}
	}
}