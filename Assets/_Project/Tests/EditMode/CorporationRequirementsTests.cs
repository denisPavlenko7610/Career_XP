using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CorporationRequirementsTests
	{
		[TestCase(0)]
		[TestCase(-1)]
		public void CorporationRequirements_NonPositiveMinimumBusinessCount_ThrowsArgumentOutOfRangeException(int minimumBusinessCount)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new CorporationRequirements(minimumBusinessCount, 1));
		}

		[TestCase(0L)]
		[TestCase(-1L)]
		public void CorporationRequirements_NonPositiveMinimumCapital_ThrowsArgumentOutOfRangeException(long minimumCapitalMinor)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new CorporationRequirements(1, minimumCapitalMinor));
		}

		[Test]
		public void CorporationRequirements_MinimumPositiveValues_AreAccepted()
		{
			CorporationRequirements requirements = new CorporationRequirements(1, 1);

			Assert.AreEqual(1, requirements.MinimumBusinessCount);
			Assert.AreEqual(1, requirements.MinimumCapitalMinor);
		}
	}
}