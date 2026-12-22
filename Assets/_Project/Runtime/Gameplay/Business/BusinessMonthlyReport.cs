using System;

namespace CareerXP
{
	public sealed class BusinessMonthlyReport
	{
		internal BusinessMonthlyReport(
			long monthStartMinute,
			long monthCloseMinute,
			int businessCount,
			long grossIncomeMinor,
			long operatingExpensesMinor)
		{
			if (monthStartMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(monthStartMinute), monthStartMinute, "monthStartMinute must not be negative");
			}

			if (monthCloseMinute <= monthStartMinute)
			{
				throw new ArgumentOutOfRangeException(nameof(monthCloseMinute), monthCloseMinute, "monthCloseMinute must be after monthStartMinute");
			}

			if (businessCount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(businessCount), businessCount, "businessCount must not be negative");
			}

			if (grossIncomeMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(grossIncomeMinor), grossIncomeMinor, "grossIncomeMinor must not be negative");
			}

			if (operatingExpensesMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(operatingExpensesMinor), operatingExpensesMinor, "operatingExpensesMinor must not be negative");
			}

			MonthStartMinute = monthStartMinute;
			MonthCloseMinute = monthCloseMinute;
			BusinessCount = businessCount;
			GrossIncomeMinor = grossIncomeMinor;
			OperatingExpensesMinor = operatingExpensesMinor;
			NetIncomeMinor = grossIncomeMinor - operatingExpensesMinor;
		}

		public long MonthStartMinute { get; }

		public long MonthCloseMinute { get; }

		public int BusinessCount { get; }

		public long GrossIncomeMinor { get; }

		public long OperatingExpensesMinor { get; }

		public long NetIncomeMinor { get; }
	}
}