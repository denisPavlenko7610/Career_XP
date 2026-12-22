using System;

namespace CareerXP
{
	public static class BusinessMonthlyPeriodProcessor
	{
		public static bool TryProcess(
			GameCalendar calendar,
			long monthCloseMinute,
			BusinessSnapshot businesses,
			ContentCatalog<BusinessDefinition> catalog,
			Wallet wallet,
			out BusinessMonthlyReport report)
		{
			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			report = BusinessMonthlyReportCalculator.Calculate(calendar, monthCloseMinute, businesses, catalog);

			if (report.NetIncomeMinor > 0)
			{
				if (!wallet.Balance.TryAdd(Money.FromCents(report.NetIncomeMinor), out Money depositBalance))
				{
					return false;
				}

				wallet.Restore(depositBalance);

				return true;
			}

			if (report.NetIncomeMinor < 0)
			{
				Money expenses = Money.FromCents(checked(-report.NetIncomeMinor));

				if (!wallet.Balance.TrySubtract(expenses, out Money withdrawalBalance))
				{
					return false;
				}

				wallet.Restore(withdrawalBalance);
			}

			return true;
		}
	}
}