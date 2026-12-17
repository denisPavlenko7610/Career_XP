using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class MoneyTests
	{
		[Test]
		public void FromCents_Negative_IsRefused()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => Money.FromCents(-1));
			Assert.IsFalse(Money.TryFromCents(-1, out Money _));
			Assert.IsTrue(Money.TryFromCents(0, out Money zero));
			Assert.IsTrue(zero.IsZero);
		}

		[Test]
		public void DefaultMoney_IsZero()
		{
			Assert.AreEqual(Money.Zero, default(Money));
			Assert.AreEqual(0, default(Money).Cents);
		}

		[Test]
		public void Subtract_MoreThanHeld_IsRefused()
		{
			Money held = Money.FromCents(500);

			Assert.IsFalse(held.TrySubtract(Money.FromCents(501), out Money _));
			Assert.Throws<InvalidOperationException>(() => held.Subtract(Money.FromCents(501)));
			Assert.AreEqual(Money.Zero, held.Subtract(held));
		}

		[Test]
		public void Add_Overflow_IsRefused()
		{
			Money max = Money.FromCents(long.MaxValue);

			Assert.IsFalse(max.TryAdd(Money.FromCents(1), out Money _));
			Assert.Throws<OverflowException>(() => max.Add(Money.FromCents(1)));
			Assert.AreEqual(long.MaxValue, max.Add(Money.Zero).Cents);
		}

		[TestCase(1000, 5000, 500)]
		[TestCase(1, 5000, 1)]
		[TestCase(1, 4999, 0)]
		[TestCase(3, 5000, 2)]
		[TestCase(15000, 50, 75)]
		[TestCase(999, 10000, 999)]
		[TestCase(0, 20000, 0)]
		[TestCase(12345, 0, 0)]
		public void ScaleByBasisPoints_RoundsHalfUpToWholeCents(long cents, int bps, long expected)
		{
			Assert.AreEqual(expected, Money.FromCents(cents).ScaleByBasisPoints(bps).Cents);
		}

		[Test]
		public void ScaleByBasisPoints_Invalid_IsRefused()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => Money.FromCents(10).ScaleByBasisPoints(-1));
			Assert.Throws<OverflowException>(() => Money.FromCents(long.MaxValue).ScaleByBasisPoints(20000));
		}

		[Test]
		public void Comparison_And_Equality_Work()
		{
			Assert.IsTrue(Money.FromCents(5) < Money.FromCents(6));
			Assert.IsTrue(Money.FromCents(6) >= Money.FromCents(6));
			Assert.IsTrue(Money.FromCents(6) == Money.FromCents(6));
			Assert.IsTrue(Money.FromCents(6) != Money.FromCents(7));
			Assert.AreEqual(Money.FromCents(6).GetHashCode(), Money.FromCents(6).GetHashCode());
		}

		[Test]
		public void Wallet_SeriesOfPurchases_NeverLosesACent()
		{
			Wallet wallet = new Wallet(Money.FromCents(15000));
			long spent = 0;
			long[] prices = { 500, 1, 199, 1200, 7, 3333, 4999, 50 };

			foreach (long price in prices)
			{
				Assert.IsTrue(wallet.TrySpend(Money.FromCents(price)));
				spent += price;
			}

			Assert.AreEqual(15000 - spent, wallet.Balance.Cents);
		}

		[Test]
		public void Wallet_SpendingMoreThanBalance_IsRefusedAndBalanceUnchanged()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));

			Assert.IsFalse(wallet.CanSpend(Money.FromCents(1001)));
			Assert.IsFalse(wallet.TrySpend(Money.FromCents(1001)));
			Assert.AreEqual(1000, wallet.Balance.Cents);
		}

		[Test]
		public void Wallet_SpendEntireBalance_ReachesZeroNotNegative()
		{
			Wallet wallet = new Wallet(Money.FromCents(1000));

			Assert.IsTrue(wallet.TrySpend(Money.FromCents(1000)));
			Assert.IsFalse(wallet.TrySpend(Money.FromCents(1)));
			Assert.AreEqual(0, wallet.Balance.Cents);
		}

		[Test]
		public void Wallet_DepositOverflow_IsRefusedAndBalanceUnchanged()
		{
			Wallet wallet = new Wallet(Money.FromCents(long.MaxValue - 1));

			Assert.IsFalse(wallet.TryDeposit(Money.FromCents(2)));
			Assert.IsTrue(wallet.TryDeposit(Money.FromCents(1)));
			Assert.AreEqual(long.MaxValue, wallet.Balance.Cents);
		}

		[Test]
		public void Wallet_SpendThenDeposit_ReturnsToStart()
		{
			Wallet wallet = new Wallet(Money.FromCents(15000));

			wallet.TrySpend(Money.FromCents(777));
			wallet.TryDeposit(Money.FromCents(777));

			Assert.AreEqual(15000, wallet.Balance.Cents);
		}

		[Test]
		public void CharacterState_MoneyIsHeldByTheWallet()
		{
			CharacterState state = CharacterState.StartNew(new StartingConfig(15000, 0, 0, 80, 85, 480));

			state.Wallet.TrySpend(Money.FromCents(500));

			Assert.AreEqual(14500, state.MoneyMinor);
			Assert.AreEqual(14500, state.Wallet.Balance.Cents);
		}
	}
}
