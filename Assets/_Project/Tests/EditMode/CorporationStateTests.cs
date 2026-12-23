using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CorporationStateTests
	{
		[Test]
		public void TryCreate_NegativeMinute_ThrowsArgumentOutOfRangeException()
		{
			CorporationState state = new CorporationState();

			Assert.Throws<ArgumentOutOfRangeException>(() => state.TryCreate(-1));
			Assert.IsFalse(state.IsCreated);
			Assert.AreEqual(-1, state.CreatedAtMinute);
		}

		[Test]
		public void TryCreate_AtMinuteZero_CreatesCorporation()
		{
			CorporationState state = new CorporationState();

			bool created = state.TryCreate(0);

			Assert.IsTrue(created);
			Assert.IsTrue(state.IsCreated);
			Assert.AreEqual(0, state.CreatedAtMinute);
		}

		[Test]
		public void TryCreate_AtPositiveMinute_CreatesCorporation()
		{
			CorporationState state = new CorporationState();

			bool created = state.TryCreate(123);

			Assert.IsTrue(created);
			Assert.IsTrue(state.IsCreated);
			Assert.AreEqual(123, state.CreatedAtMinute);
		}

		[Test]
		public void TryCreate_AlreadyCreated_ReturnsFalseWithoutChangingSnapshot()
		{
			CorporationSnapshot snapshot = new CorporationSnapshot(true, 123);
			CorporationState state = new CorporationState(snapshot);

			bool created = state.TryCreate(456);

			Assert.IsFalse(created);
			Assert.AreSame(snapshot, state.Capture());
			Assert.AreEqual(123, state.CreatedAtMinute);
		}
	}
}