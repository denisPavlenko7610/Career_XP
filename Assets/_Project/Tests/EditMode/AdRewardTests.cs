using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class AdRewardTests
	{
		[Test]
		public void Claim_FourthOnSameDay_IsRefused()
		{
			AdRewardState state = new AdRewardState();

			for (int index = 0; index < AdRewardState.DailyLimit; index++)
			{
				state.Record(Guid.NewGuid(), 100);
			}

			Assert.IsFalse(state.CanClaim(100), "The daily limit is three.");
			Assert.IsTrue(state.CanClaim(101), "A new UTC day resets the limit.");
		}

		[Test]
		public void Claim_WhenClockMovesBack_KeepsLimit()
		{
			AdRewardState state = new AdRewardState();

			for (int index = 0; index < AdRewardState.DailyLimit; index++)
			{
				state.Record(Guid.NewGuid(), 100);
			}

			Assert.IsFalse(state.CanClaim(99), "Turning the clock back must not reset the limit.");
		}

		[Test]
		public void Claim_SameIdTwice_Throws()
		{
			AdRewardState state = new AdRewardState();
			Guid claimId = Guid.NewGuid();
			state.Record(claimId, 100);

			Assert.Throws<InvalidOperationException>(() => state.Record(claimId, 100), "A repeated callback must not pay.");
		}

		[Test]
		public void Restore_RoundTripsCounter()
		{
			AdRewardState state = new AdRewardState();
			Guid claimId = Guid.NewGuid();
			state.Record(claimId, 100);
			AdRewardState restored = new AdRewardState();
			restored.Restore(state.Capture());

			Assert.IsTrue(restored.HasClaimed(claimId), "Claim ids survive a save.");
			Assert.AreEqual(1, restored.Capture().Count, "The counter survives a save.");
		}
	}
}
