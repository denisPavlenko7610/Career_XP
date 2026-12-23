using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessMonthlyPeriodProcessorTests
	{
		[Test]
		public void TryProcess_NullWallet_ThrowsArgumentNullException()
		{
			GameCalendar calendar = new GameCalendar(30);
			ContentCatalog<BusinessDefinition> catalog = new ContentCatalog<BusinessDefinition>(new BusinessDefinition[0]);

			Assert.Throws<ArgumentNullException>(() => BusinessMonthlyPeriodProcessor.TryProcess(
				calendar,
				calendar.MinutesPerMonth,
				BusinessSnapshot.Empty,
				catalog,
				null,
				out BusinessMonthlyReport report));
		}
	}
}