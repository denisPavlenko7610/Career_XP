using System;

namespace CareerXP
{
	public sealed class BankAccountSnapshot
	{
		public BankAccountSnapshot(Money depositBalance, Money minimumBalanceThisMonth, long lastInterestMonth = 0)
		{
			if (lastInterestMonth < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(lastInterestMonth), lastInterestMonth, "last interest month must not be negative");
			}

			if (minimumBalanceThisMonth > depositBalance)
			{
				throw new ArgumentOutOfRangeException(nameof(minimumBalanceThisMonth), minimumBalanceThisMonth, "minimum balance cannot exceed deposit balance");
			}

			DepositBalance = depositBalance;
			MinimumBalanceThisMonth = minimumBalanceThisMonth;
			LastInterestMonth = lastInterestMonth;
		}

		public Money DepositBalance { get; }

		public Money MinimumBalanceThisMonth { get; }

		public long LastInterestMonth { get; }
	}
}