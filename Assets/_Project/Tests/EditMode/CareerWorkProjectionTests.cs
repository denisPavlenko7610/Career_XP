using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CareerWorkProjectionTests
	{
		private static CareerWorkProjection CreateProjection(
			CareerRankProjection currentRank,
			CareerRankProjection nextRank,
			long currentXp,
			IEnumerable<CareerRankProjection> ranks,
			IEnumerable<CareerGigProjection> gigs)
		{
			ConstructorInfo constructor = typeof(CareerWorkProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(CareerRankProjection),
					typeof(CareerRankProjection),
					typeof(long),
					typeof(IEnumerable<CareerRankProjection>),
					typeof(IEnumerable<CareerGigProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "CareerWorkProjection constructor was not found");

			return (CareerWorkProjection)constructor.Invoke(new object[]
			{
				currentRank,
				nextRank,
				currentXp,
				ranks,
				gigs
			});
		}

		private static TException AssertConstructorThrows<TException>(
			CareerRankProjection currentRank,
			CareerRankProjection nextRank,
			long currentXp,
			IEnumerable<CareerRankProjection> ranks,
			IEnumerable<CareerGigProjection> gigs)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(currentRank, nextRank, currentXp, ranks, gigs));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static ClassicCatalog LoadCatalog()
		{
			string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(gameDataRoot, path), Encoding.UTF8));

			return loader.Load();
		}

		private static CareerRankProjection CreateRankProjection(CareerRankDefinition rank)
		{
			ConstructorInfo constructor = typeof(CareerRankProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(CareerRankDefinition),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(RequirementFailure),
					typeof(long),
					typeof(int),
					typeof(int),
					typeof(int),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(bool)
				},
				null);
			Assert.IsNotNull(constructor, "CareerRankProjection constructor was not found");

			return (CareerRankProjection)constructor.Invoke(new object[]
			{
				rank,
				true,
				false,
				false,
				true,
				RequirementFailure.None,
				0L,
				0,
				0,
				0,
				true,
				true,
				true,
				true,
				true
			});
		}

		[Test]
		public void Constructor_ValidBoundaryValues_StoresValuesAndCopiesCollections()
		{
			ClassicCatalog catalog = LoadCatalog();
			CareerRankProjection currentRank = CreateRankProjection(catalog.Ranks.All[0]);
			List<CareerRankProjection> ranks = new List<CareerRankProjection> { currentRank };
			List<CareerGigProjection> gigs = new List<CareerGigProjection>();
			CareerWorkProjection projection = CreateProjection(currentRank, null, 0, ranks, gigs);

			ranks.Clear();

			Assert.AreSame(currentRank, projection.CurrentRank);
			Assert.IsNull(projection.NextRank);
			Assert.AreEqual(0, projection.CurrentXp);
			Assert.AreEqual(1, projection.Ranks.Count);
			Assert.AreSame(currentRank, projection.Ranks[0]);
			Assert.AreEqual(0, projection.Gigs.Count);
			Assert.Throws<NotSupportedException>(() => ((IList<CareerRankProjection>)projection.Ranks).Clear());
			Assert.Throws<NotSupportedException>(() => ((IList<CareerGigProjection>)projection.Gigs).Clear());
		}

		[Test]
		public void Constructor_NullCurrentRank_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				null,
				null,
				0,
				new List<CareerRankProjection>(),
				new List<CareerGigProjection>());

			Assert.AreEqual("currentRank", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeCurrentXp_ThrowsArgumentOutOfRangeException()
		{
			ClassicCatalog catalog = LoadCatalog();
			CareerRankProjection currentRank = CreateRankProjection(catalog.Ranks.All[0]);
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				currentRank,
				null,
				-1,
				new List<CareerRankProjection>(),
				new List<CareerGigProjection>());

			Assert.AreEqual("currentXp", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			CareerRankProjection currentRank = CreateRankProjection(catalog.Ranks.All[0]);
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				currentRank,
				null,
				0,
				null,
				new List<CareerGigProjection>());

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void Constructor_NullGigs_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			CareerRankProjection currentRank = CreateRankProjection(catalog.Ranks.All[0]);
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				currentRank,
				null,
				0,
				new List<CareerRankProjection>(),
				null);

			Assert.AreEqual("gigs", exception.ParamName);
		}
	}
}