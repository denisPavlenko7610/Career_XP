using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BankAccountTests
	{
		[Test]
		public void Constructor_NullWallet_ThrowsArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => new BankAccount(null));
		}

		private static GameState NewGame()
		{
			return GameState.StartNew(
				new StartingConfig(2000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		[Test]
		public void Constructor_WithWallet_StartsDepositAndMonthlyMinimumAtZero()
		{
			Wallet wallet = new Wallet(Money.FromCents(500));
			BankAccount bank = new BankAccount(wallet);

			Assert.AreEqual(500, wallet.Balance.Cents);
			Assert.AreEqual(0, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryDeposit_WhenAffordable_TransfersWithoutRaisingMonthlyMinimum()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet);

			bool deposited = bank.TryDeposit(Money.FromCents(300));

			Assert.IsTrue(deposited);
			Assert.AreEqual(700, wallet.Balance.Cents);
			Assert.AreEqual(300, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryDepositAll_WithWalletBalance_TransfersEntireBalance()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet);

			bool deposited = bank.TryDepositAll();

			Assert.IsTrue(deposited);
			Assert.AreEqual(0, wallet.Balance.Cents);
			Assert.AreEqual(1000, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryDepositAll_EmptyWallet_ReturnsFalseWithoutChangingBalances()
		{
			Wallet wallet = new Wallet(Money.Zero);
			BankAccount bank = new BankAccount(wallet);

			bool deposited = bank.TryDepositAll();

			Assert.IsFalse(deposited);
			Assert.AreEqual(0, wallet.Balance.Cents);
			Assert.AreEqual(0, bank.DepositBalance.Cents);
		}

		[Test]
		public void TryWithdrawAll_WithDepositBalance_TransfersEntireDeposit()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet, Money.FromCents(400));

			bool withdrawn = bank.TryWithdrawAll();

			Assert.IsTrue(withdrawn);
			Assert.AreEqual(1400, wallet.Balance.Cents);
			Assert.AreEqual(0, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryWithdrawAll_EmptyDeposit_ReturnsFalseWithoutChangingBalances()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet);

			bool withdrawn = bank.TryWithdrawAll();

			Assert.IsFalse(withdrawn);
			Assert.AreEqual(1000, wallet.Balance.Cents);
			Assert.AreEqual(0, bank.DepositBalance.Cents);
		}

		[TestCase(99, 0)]
		[TestCase(100, 1)]
		[TestCase(100000, 500)]
		[TestCase(long.MaxValue, 100000)]
		public void CalculateMonthlyInterest_AtRoundingAndPayoutBoundaries_ReturnsExpectedInterest(long minimumBalanceCents, long expectedInterestCents)
		{
			Money interest = BankAccount.CalculateMonthlyInterest(Money.FromCents(minimumBalanceCents));

			Assert.AreEqual(expectedInterestCents, interest.Cents);
		}

		[Test]
		public void TryWithdraw_WhenBalanceFallsBelowMonthlyMinimum_LowersMinimum()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet);
			bank.TryDeposit(Money.FromCents(500));
			bank.BeginMonth();

			bool withdrawn = bank.TryWithdraw(Money.FromCents(200));

			Assert.IsTrue(withdrawn);
			Assert.AreEqual(700, wallet.Balance.Cents);
			Assert.AreEqual(300, bank.DepositBalance.Cents);
			Assert.AreEqual(300, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryWithdraw_WhenBalanceStaysAboveMonthlyMinimum_PreservesMinimum()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet);
			bank.TryDeposit(Money.FromCents(500));
			bank.BeginMonth();
			bank.TryDeposit(Money.FromCents(200));

			bool withdrawn = bank.TryWithdraw(Money.FromCents(100));

			Assert.IsTrue(withdrawn);
			Assert.AreEqual(600, bank.DepositBalance.Cents);
			Assert.AreEqual(500, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void BeginMonth_ResetsMinimumToCurrentDepositBalance()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));
			BankAccount bank = new BankAccount(wallet);
			bank.TryDeposit(Money.FromCents(500));
			bank.BeginMonth();
			bank.TryWithdraw(Money.FromCents(200));

			bank.BeginMonth();

			Assert.AreEqual(300, bank.DepositBalance.Cents);
			Assert.AreEqual(300, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryAccrueMonthlyInterest_CreditsRoundedRateAndResetsMinimum()
		{
			BankAccount bank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(100000));

			bool accrued = bank.TryAccrueMonthlyInterest(1, out Money interest);

			Assert.IsTrue(accrued);
			Assert.AreEqual(500, interest.Cents);
			Assert.AreEqual(100500, bank.DepositBalance.Cents);
			Assert.AreEqual(100500, bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(1, bank.LastInterestMonth);
		}

		[Test]
		public void TryAccrueMonthlyInterest_RoundsHalfAwayFromZero()
		{
			BankAccount halfCentBank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(100));
			BankAccount belowHalfCentBank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(99));

			bool halfCentAccrued = halfCentBank.TryAccrueMonthlyInterest(1, out Money halfCentInterest);
			bool belowHalfCentAccrued = belowHalfCentBank.TryAccrueMonthlyInterest(1, out Money belowHalfCentInterest);

			Assert.IsTrue(halfCentAccrued);
			Assert.AreEqual(1, halfCentInterest.Cents);
			Assert.AreEqual(101, halfCentBank.DepositBalance.Cents);
			Assert.IsTrue(belowHalfCentAccrued);
			Assert.AreEqual(0, belowHalfCentInterest.Cents);
			Assert.AreEqual(99, belowHalfCentBank.DepositBalance.Cents);
		}

		[Test]
		public void TryAccrueMonthlyInterest_CapsPayoutAtOneThousandDollars()
		{
			BankAccount bank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(30000000));

			bool accrued = bank.TryAccrueMonthlyInterest(1, out Money interest);

			Assert.IsTrue(accrued);
			Assert.AreEqual(100000, interest.Cents);
			Assert.AreEqual(30100000, bank.DepositBalance.Cents);
		}

		[Test]
		public void TryAccrueMonthlyInterest_ZeroMinimumAndRepeatedTransferDoNotPayTwice()
		{
			Wallet wallet = new Wallet(Money.FromCents(50000));
			BankAccount bank = new BankAccount(wallet);
			bool firstAccrual = bank.TryAccrueMonthlyInterest(1, out Money firstInterest);
			bool deposited = bank.TryDeposit(Money.FromCents(20000));

			bool repeatedAccrual = bank.TryAccrueMonthlyInterest(1, out Money repeatedInterest);

			Assert.IsTrue(firstAccrual);
			Assert.AreEqual(0, firstInterest.Cents);
			Assert.IsTrue(deposited);
			Assert.IsFalse(repeatedAccrual);
			Assert.AreEqual(0, repeatedInterest.Cents);
			Assert.AreEqual(20000, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(1, bank.LastInterestMonth);
		}

		[Test]
		public void TryAccrueMonthlyInterest_TransfersAfterPayoutCannotIncreaseIt()
		{
			Wallet wallet = new Wallet(Money.FromCents(25000));
			BankAccount bank = new BankAccount(wallet, Money.FromCents(100000));
			bool firstAccrual = bank.TryAccrueMonthlyInterest(1, out Money firstInterest);
			bool withdrawn = bank.TryWithdraw(Money.FromCents(10000));
			bool deposited = bank.TryDeposit(Money.FromCents(10000));

			bool repeatedAccrual = bank.TryAccrueMonthlyInterest(1, out Money repeatedInterest);

			Assert.IsTrue(firstAccrual);
			Assert.AreEqual(500, firstInterest.Cents);
			Assert.IsTrue(withdrawn);
			Assert.IsTrue(deposited);
			Assert.IsFalse(repeatedAccrual);
			Assert.AreEqual(0, repeatedInterest.Cents);
			Assert.AreEqual(100500, bank.DepositBalance.Cents);
			Assert.AreEqual(90500, bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(25000, wallet.Balance.Cents);
		}

		[Test]
		public void TryAccrueMonthlyInterest_RestoredSnapshotRejectsSameOrEarlierMonth()
		{
			BankAccount bank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(100000));
			bool firstAccrual = bank.TryAccrueMonthlyInterest(2, out Money firstInterest);
			BankAccountSnapshot snapshot = bank.Capture();
			BankAccount restored = new BankAccount(new Wallet(Money.Zero));
			restored.Restore(snapshot);

			bool sameMonthAccrued = restored.TryAccrueMonthlyInterest(2, out Money sameMonthInterest);
			bool earlierMonthAccrued = restored.TryAccrueMonthlyInterest(1, out Money earlierMonthInterest);

			Assert.IsTrue(firstAccrual);
			Assert.AreEqual(500, firstInterest.Cents);
			Assert.IsFalse(sameMonthAccrued);
			Assert.IsFalse(earlierMonthAccrued);
			Assert.AreEqual(0, sameMonthInterest.Cents);
			Assert.AreEqual(0, earlierMonthInterest.Cents);
			Assert.AreEqual(100500, restored.DepositBalance.Cents);
			Assert.AreEqual(100500, restored.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(2, restored.LastInterestMonth);
		}

		[Test]
		public void TryAccrueMonthlyInterest_WhenDepositWouldOverflow_LeavesBankUnchanged()
		{
			BankAccount bank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(long.MaxValue));

			bool accrued = bank.TryAccrueMonthlyInterest(1, out Money interest);

			Assert.IsFalse(accrued);
			Assert.AreEqual(0, interest.Cents);
			Assert.AreEqual(long.MaxValue, bank.DepositBalance.Cents);
			Assert.AreEqual(long.MaxValue, bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(0, bank.LastInterestMonth);
		}

		[Test]
		public void TryAccrueMonthlyInterest_RejectsInvalidMonthWithoutChangingBank()
		{
			BankAccount bank = new BankAccount(new Wallet(Money.Zero), Money.FromCents(100000));

			bool accrued = bank.TryAccrueMonthlyInterest(0, out Money interest);

			Assert.IsFalse(accrued);
			Assert.AreEqual(0, interest.Cents);
			Assert.AreEqual(100000, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.LastInterestMonth);
		}

		[Test]
		public void Transfers_WhenZeroOrUnaffordable_LeaveBothBalancesUnchanged()
		{
			Wallet wallet = new Wallet(Money.FromCents(100));
			BankAccount bank = new BankAccount(wallet);

			Assert.IsFalse(bank.TryDeposit(Money.Zero));
			Assert.IsFalse(bank.TryDeposit(Money.FromCents(101)));
			Assert.IsFalse(bank.TryWithdraw(Money.FromCents(1)));
			Assert.AreEqual(100, wallet.Balance.Cents);
			Assert.AreEqual(0, bank.DepositBalance.Cents);
			Assert.AreEqual(0, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryDeposit_WhenDepositWouldOverflow_LeavesWalletUnchanged()
		{
			Wallet wallet = new Wallet(Money.FromCents(1));
			BankAccount bank = new BankAccount(wallet, Money.FromCents(long.MaxValue));

			bool deposited = bank.TryDeposit(Money.FromCents(1));

			Assert.IsFalse(deposited);
			Assert.AreEqual(1, wallet.Balance.Cents);
			Assert.AreEqual(long.MaxValue, bank.DepositBalance.Cents);
			Assert.AreEqual(long.MaxValue, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void TryWithdraw_WhenWalletWouldOverflow_LeavesDepositUnchanged()
		{
			Wallet wallet = new Wallet(Money.FromCents(long.MaxValue));
			BankAccount bank = new BankAccount(wallet, Money.FromCents(1));

			bool withdrawn = bank.TryWithdraw(Money.FromCents(1));

			Assert.IsFalse(withdrawn);
			Assert.AreEqual(long.MaxValue, wallet.Balance.Cents);
			Assert.AreEqual(1, bank.DepositBalance.Cents);
			Assert.AreEqual(1, bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void GameStateSnapshot_RestoresDepositAndMonthlyMinimum()
		{
			GameState state = NewGame();
			state.Bank.TryDeposit(Money.FromCents(900));
			state.Bank.BeginMonth();
			state.Bank.TryWithdraw(Money.FromCents(300));
			GameStateSnapshot snapshot = state.Capture();
			GameState restored = NewGame();

			restored.Restore(snapshot);

			Assert.AreEqual(1400, restored.Character.Wallet.Balance.Cents);
			Assert.AreEqual(600, restored.Bank.DepositBalance.Cents);
			Assert.AreEqual(600, restored.Bank.MinimumBalanceThisMonth.Cents);
		}
	}
}