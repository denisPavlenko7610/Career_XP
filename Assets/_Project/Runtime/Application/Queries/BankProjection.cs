using System;

namespace CareerXP
{
	public sealed class BankProjection
	{
		internal BankProjection(
			Money walletBalance,
			Money depositBalance,
			Money minimumBalanceThisMonth,
			Money projectedInterest,
			long nextInterestMonth)
		{
			if (minimumBalanceThisMonth > depositBalance)
			{
				throw new ArgumentOutOfRangeException(nameof(minimumBalanceThisMonth), minimumBalanceThisMonth, "minimum balance cannot exceed deposit balance");
			}

			if (nextInterestMonth < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(nextInterestMonth), nextInterestMonth, "next interest month must be positive");
			}

			WalletBalance = walletBalance;
			DepositBalance = depositBalance;
			MinimumBalanceThisMonth = minimumBalanceThisMonth;
			ProjectedInterest = projectedInterest;
			NextInterestMonth = nextInterestMonth;
		}

		public Money WalletBalance { get; }

		public Money DepositBalance { get; }

		public Money MinimumBalanceThisMonth { get; }

		public Money ProjectedInterest { get; }

		public long NextInterestMonth { get; }
	}
}