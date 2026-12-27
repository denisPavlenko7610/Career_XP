using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class FoodRestProjectionTests
	{
		private static FoodRestProjection CreateProjection(
			IEnumerable<FoodRestOptionProjection> food,
			IEnumerable<FoodRestOptionProjection> rest)
		{
			ConstructorInfo constructor = typeof(FoodRestProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(IEnumerable<FoodRestOptionProjection>),
					typeof(IEnumerable<FoodRestOptionProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "FoodRestProjection constructor was not found");

			return (FoodRestProjection)constructor.Invoke(new object[] { food, rest });
		}

		private static TException AssertConstructorThrows<TException>(
			IEnumerable<FoodRestOptionProjection> food,
			IEnumerable<FoodRestOptionProjection> rest)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(food, rest));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_EmptyCollections_ProjectsReadOnlyCopies()
		{
			List<FoodRestOptionProjection> food = new List<FoodRestOptionProjection>();
			List<FoodRestOptionProjection> rest = new List<FoodRestOptionProjection>();
			FoodRestProjection projection = CreateProjection(food, rest);

			food.Add(null);
			rest.Add(null);

			Assert.AreEqual(0, projection.Food.Count);
			Assert.AreEqual(0, projection.Rest.Count);
			Assert.Throws<NotSupportedException>(() => ((IList<FoodRestOptionProjection>)projection.Food).Add(null));
			Assert.Throws<NotSupportedException>(() => ((IList<FoodRestOptionProjection>)projection.Rest).Add(null));
		}

		[Test]
		public void Constructor_NullFood_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				null,
				new List<FoodRestOptionProjection>());

			Assert.AreEqual("food", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRest_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				new List<FoodRestOptionProjection>(),
				null);

			Assert.AreEqual("rest", exception.ParamName);
		}
	}
}