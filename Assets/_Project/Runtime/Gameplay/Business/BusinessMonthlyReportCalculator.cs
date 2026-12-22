using System;

namespace CareerXP
{
	public static class BusinessMonthlyReportCalculator
	{
		public static BusinessMonthlyReport Calculate(
			GameCalendar calendar,
			long monthCloseMinute,
			BusinessSnapshot businesses,
			ContentCatalog<BusinessDefinition> catalog)
		{
			if (calendar == null)
			{
				throw new ArgumentNullException(nameof(calendar));
			}

			if (businesses == null)
			{
				throw new ArgumentNullException(nameof(businesses));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			if (monthCloseMinute <= 0 || monthCloseMinute % calendar.MinutesPerMonth != 0)
			{
				throw new ArgumentOutOfRangeException(nameof(monthCloseMinute), monthCloseMinute, "monthCloseMinute must be a positive month boundary");
			}

			long monthStartMinute = monthCloseMinute - calendar.MinutesPerMonth;
			long grossIncomeMinor = 0;
			long operatingExpensesMinor = 0;
			int businessCount = 0;

			for (int index = 0; index < businesses.OwnedBusinesses.Count; index++)
			{
				BusinessOwnershipSnapshot ownership = businesses.OwnedBusinesses[index];

				if (ownership.OwnerId != BusinessSnapshot.PlayerOwnerId || ownership.AcquiredAtMinute >= monthCloseMinute)
				{
					continue;
				}

				if (!catalog.TryGet(ownership.BusinessId, out BusinessDefinition definition))
				{
					throw new InvalidOperationException("Owned business " + ownership.BusinessId.Value + " is missing from the catalog");
				}

				long ownershipStartMinute = Math.Max(monthStartMinute, ownership.AcquiredAtMinute);
				long ownedMinutes = monthCloseMinute - ownershipStartMinute;
				definition.GetMonthlyAmounts(ownership.Level, out long monthlyGrossIncomeMinor, out long monthlyUpkeepMinor);
				long grossIncomeMinorForBusiness = Prorate(monthlyGrossIncomeMinor, ownedMinutes, calendar.MinutesPerMonth);
				long operatingExpensesMinorForBusiness = Prorate(monthlyUpkeepMinor, ownedMinutes, calendar.MinutesPerMonth);

				grossIncomeMinor = checked(grossIncomeMinor + grossIncomeMinorForBusiness);
				operatingExpensesMinor = checked(operatingExpensesMinor + operatingExpensesMinorForBusiness);
				businessCount = checked(businessCount + 1);
			}

			return new BusinessMonthlyReport(
				monthStartMinute,
				monthCloseMinute,
				businessCount,
				grossIncomeMinor,
				operatingExpensesMinor);
		}

		private static long Prorate(long monthlyAmountMinor, long ownedMinutes, long minutesPerMonth)
		{
			long wholeUnits = monthlyAmountMinor / minutesPerMonth;
			long wholeAmountMinor = checked(wholeUnits * ownedMinutes);
			long remainder = monthlyAmountMinor % minutesPerMonth;
			decimal fractionalAmountMinor = (decimal)remainder * ownedMinutes / minutesPerMonth;
			long roundedFractionalAmountMinor = checked((long)Math.Round(fractionalAmountMinor, MidpointRounding.AwayFromZero));

			return checked(wholeAmountMinor + roundedFractionalAmountMinor);
		}
	}
}