using System;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TransportOptionProjectionTests
	{
		private static TransportDefinition CreateDefinition()
		{
			return new TransportDefinition(
				ContentId.Create("classic.transport.projection.test"),
				"test.transport.projection",
				120000,
				2500,
				5000,
				300);
		}

		private static TransportOptionProjection CreateProjection(
			TransportDefinition definition,
			bool isActive,
			bool canPurchase,
			bool canSell,
			long projectedMonthlyExpensesMinor,
			long projectedMonthlyExpensesAfterSaleMinor)
		{
			ConstructorInfo constructor = typeof(TransportOptionProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(TransportDefinition),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(long),
					typeof(long),
					typeof(string)
				},
				null);
			Assert.IsNotNull(constructor, "TransportOptionProjection constructor was not found");

			return (TransportOptionProjection)constructor.Invoke(new object[]
			{
				definition,
				isActive,
				canPurchase,
				canSell,
				projectedMonthlyExpensesMinor,
				projectedMonthlyExpensesAfterSaleMinor,
				null
			});
		}

		private static TException AssertProjectionConstructorThrows<TException>(
			TransportDefinition definition,
			bool isActive,
			bool canPurchase,
			bool canSell,
			long projectedMonthlyExpensesMinor,
			long projectedMonthlyExpensesAfterSaleMinor)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(
					definition,
					isActive,
					canPurchase,
					canSell,
					projectedMonthlyExpensesMinor,
					projectedMonthlyExpensesAfterSaleMinor));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void ValidDefinition_ProjectsProperties()
		{
			TransportDefinition definition = CreateDefinition();
			TransportOptionProjection projection = CreateProjection(
				definition,
				true,
				false,
				true,
				42000,
				18000);

			Assert.AreSame(definition, projection.Definition);
			Assert.IsTrue(projection.IsActive);
			Assert.IsFalse(projection.CanPurchase);
			Assert.IsTrue(projection.CanSell);
			Assert.AreEqual(42000L, projection.ProjectedMonthlyExpensesMinor);
			Assert.AreEqual(18000L, projection.ProjectedMonthlyExpensesAfterSaleMinor);
		}

		[Test]
		public void NullDefinition_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertProjectionConstructorThrows<ArgumentNullException>(
				null,
				false,
				false,
				false,
				0,
				0);

			Assert.AreEqual("definition", exception.ParamName);
		}

		[Test]
		public void ZeroProjectedExpenses_AreAccepted()
		{
			TransportOptionProjection projection = CreateProjection(
				CreateDefinition(),
				false,
				false,
				false,
				0,
				0);

			Assert.IsFalse(projection.IsActive);
			Assert.IsFalse(projection.CanPurchase);
			Assert.IsFalse(projection.CanSell);
			Assert.AreEqual(0L, projection.ProjectedMonthlyExpensesMinor);
			Assert.AreEqual(0L, projection.ProjectedMonthlyExpensesAfterSaleMinor);
		}
	}
}