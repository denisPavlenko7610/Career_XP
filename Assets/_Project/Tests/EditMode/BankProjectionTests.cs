using System;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BankProjectionTests
	{
		private static BankProjection CreateProjection(
			Money walletBalance,
			Money depositBalance,
			Money minimumBalanceThisMonth,
			Money projectedInterest,
			long nextInterestMonth)
		{
			ConstructorInfo constructor = typeof(BankProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[] { typeof(Money), typeof(Money), typeof(Money), typeof(Money), typeof(long) },
				null);
			Assert.IsNotNull(constructor, "BankProjection constructor was not found");

			return (BankProjection)constructor.Invoke(new object[]
			{
				walletBalance,
				depositBalance,
				minimumBalanceThisMonth,
				projectedInterest,
				nextInterestMonth
			});
		}

		[Test]
		public void Constructor_ValidBoundaryValues_StoresProjectionValues()
		{
			Money walletBalance = Money.FromCents(1500);
			Money depositBalance = Money.FromCents(10000);
			Money projectedInterest = Money.FromCents(50);

			BankProjection projection = CreateProjection(walletBalance, depositBalance, depositBalance, projectedInterest, 1);

			Assert.AreEqual(walletBalance, projection.WalletBalance);
			Assert.AreEqual(depositBalance, projection.DepositBalance);
			Assert.AreEqual(depositBalance, projection.MinimumBalanceThisMonth);
			Assert.AreEqual(projectedInterest, projection.ProjectedInterest);
			Assert.AreEqual(1, projection.NextInterestMonth);
		}

		[Test]
		public void Constructor_MinimumBalanceAboveDeposit_ThrowsArgumentOutOfRangeException()
		{
			TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(
					Money.FromCents(1500),
					Money.FromCents(1000),
					Money.FromCents(1001),
					Money.FromCents(10),
					1));
			ArgumentOutOfRangeException argumentException = exception.InnerException as ArgumentOutOfRangeException;

			Assert.IsNotNull(argumentException);
			Assert.AreEqual("minimumBalanceThisMonth", argumentException.ParamName);
		}

		[Test]
		public void Constructor_NextInterestMonthBelowOne_ThrowsArgumentOutOfRangeException()
		{
			TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(
					Money.FromCents(1500),
					Money.FromCents(1000),
					Money.FromCents(1000),
					Money.FromCents(10),
					0));
			ArgumentOutOfRangeException argumentException = exception.InnerException as ArgumentOutOfRangeException;

			Assert.IsNotNull(argumentException);
			Assert.AreEqual("nextInterestMonth", argumentException.ParamName);
		}
	}
}