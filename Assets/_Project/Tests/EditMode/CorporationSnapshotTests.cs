using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CorporationSnapshotTests
	{
		[Test]
		public void CorporationSnapshot_CreatedWithNegativeMinute_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new CorporationSnapshot(true, -1));
		}

		[Test]
		public void CorporationSnapshot_NotCreatedWithMinuteOtherThanMinusOne_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new CorporationSnapshot(false, 0));
		}
	}
}