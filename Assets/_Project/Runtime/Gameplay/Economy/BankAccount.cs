using System;

namespace CareerXP
{
	public sealed class BankAccount
	{
		private readonly Wallet _wallet;
		private Money _depositBalance;
		private Money _minimumBalanceThisMonth;
		private long _lastInterestMonth;

		private const int InterestRateDenominator = 200;
		private const long MaximumMonthlyInterestCents = 100000;

		public BankAccount(Wallet wallet, Money openingDeposit = default)
		{
			_wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
			_depositBalance = openingDeposit;
			_minimumBalanceThisMonth = openingDeposit;
		}

		public Money DepositBalance
		{
			get { return _depositBalance; }
		}

		public Money MinimumBalanceThisMonth
		{
			get { return _minimumBalanceThisMonth; }
		}

		public long LastInterestMonth
		{
			get { return _lastInterestMonth; }
		}

		public bool TryDeposit(Money amount)
		{
			if (amount.IsZero || !_wallet.Balance.TrySubtract(amount, out Money walletBalance))
			{
				return false;
			}

			if (!_depositBalance.TryAdd(amount, out Money depositBalance))
			{
				return false;
			}

			_wallet.Restore(walletBalance);
			_depositBalance = depositBalance;

			return true;
		}

		public bool TryWithdraw(Money amount)
		{
			if (amount.IsZero
				|| !_wallet.Balance.TryAdd(amount, out Money walletBalance)
				|| !TryDebitDeposit(amount))
			{
				return false;
			}

			_wallet.Restore(walletBalance);

			return true;
		}

		internal bool TryDebitDeposit(Money amount)
		{
			if (!_depositBalance.TrySubtract(amount, out Money depositBalance))
			{
				return false;
			}

			_depositBalance = depositBalance;

			if (_depositBalance < _minimumBalanceThisMonth)
			{
				_minimumBalanceThisMonth = _depositBalance;
			}

			return true;
		}

		public bool TryDepositAll()
		{
			return TryDeposit(_wallet.Balance);
		}

		public bool TryWithdrawAll()
		{
			return TryWithdraw(_depositBalance);
		}

		public void BeginMonth()
		{
			_minimumBalanceThisMonth = _depositBalance;
		}

		public static Money CalculateMonthlyInterest(Money minimumBalance)
		{
			long interestCents = minimumBalance.Cents / InterestRateDenominator;
			long remainder = minimumBalance.Cents % InterestRateDenominator;

			if (remainder >= InterestRateDenominator / 2)
			{
				interestCents++;
			}

			if (interestCents > MaximumMonthlyInterestCents)
			{
				interestCents = MaximumMonthlyInterestCents;
			}

			return Money.FromCents(interestCents);
		}

		public bool TryAccrueMonthlyInterest(long closedMonth, out Money interest)
		{
			interest = Money.Zero;

			if (closedMonth <= 0 || closedMonth <= _lastInterestMonth)
			{
				return false;
			}

			Money accruedInterest = CalculateMonthlyInterest(_minimumBalanceThisMonth);

			if (!_depositBalance.TryAdd(accruedInterest, out Money depositBalance))
			{
				return false;
			}

			_depositBalance = depositBalance;
			_lastInterestMonth = closedMonth;
			_minimumBalanceThisMonth = depositBalance;
			interest = accruedInterest;

			return true;
		}

		public BankAccountSnapshot Capture()
		{
			return new BankAccountSnapshot(_depositBalance, _minimumBalanceThisMonth, _lastInterestMonth);
		}

		public void Restore(BankAccountSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			_depositBalance = snapshot.DepositBalance;
			_minimumBalanceThisMonth = snapshot.MinimumBalanceThisMonth;
			_lastInterestMonth = snapshot.LastInterestMonth;
		}
	}
}