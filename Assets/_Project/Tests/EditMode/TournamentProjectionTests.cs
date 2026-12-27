using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TournamentProjectionTests
	{
		private static TournamentProjection CreateProjection(IEnumerable<TournamentCardProjection> tournaments)
		{
			ConstructorInfo constructor = typeof(TournamentProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(IEnumerable<TournamentCardProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "TournamentProjection constructor was not found");

			return (TournamentProjection)constructor.Invoke(new object[] { tournaments });
		}

		private static ArgumentNullException AssertConstructorThrows(IEnumerable<TournamentCardProjection> tournaments)
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(tournaments));
			ArgumentNullException exception = invocationException.InnerException as ArgumentNullException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_EmptyTournaments_ProjectsEmptyReadOnlyCollection()
		{
			TournamentProjection projection = CreateProjection(Array.Empty<TournamentCardProjection>());

			Assert.IsEmpty(projection.Tournaments);
			Assert.Throws<NotSupportedException>(
				() => ((IList<TournamentCardProjection>)projection.Tournaments).Clear());
		}

		[Test]
		public void Constructor_NullTournaments_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows(null);

			Assert.AreEqual("tournaments", exception.ParamName);
		}
	}
}