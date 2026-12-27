using System;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CareerRankProjectionTests
	{
		private static CareerRankProjection CreateProjection(CareerRankDefinition rank)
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
				true,
				false,
				RequirementFailure.None,
				1234L,
				3,
				4,
				5,
				true,
				false,
				true,
				false,
				false
			});
		}

		private static ClassicCatalog LoadCatalog()
		{
			string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(gameDataRoot, path), Encoding.UTF8));

			return loader.Load();
		}

		[Test]
		public void Constructor_ValidRank_ProjectsDefinitionAndStatus()
		{
			CareerRankDefinition rank = LoadCatalog().Ranks.All[0];
			CareerRankProjection projection = CreateProjection(rank);

			Assert.AreEqual(rank.Id, projection.Id);
			Assert.AreEqual(rank.NameKey, projection.NameKey);
			Assert.AreEqual(rank.Rank, projection.Rank);
			Assert.AreEqual(rank.XpRequired, projection.XpRequired);
			Assert.AreEqual(rank.PayMinorPerHour, projection.PayMinorPerHour);
			Assert.AreEqual(rank.MinPcRating, projection.MinPcRating);
			Assert.AreEqual(rank.RequiredCourseId, projection.RequiredCourseId);
			Assert.AreEqual(
				rank.RequiredCourseId.HasValue ? rank.RequiredCourseId.Value.Value + ".name" : null,
				projection.RequiredCourseNameKey);
			Assert.AreEqual(!rank.RequiredCourseId.HasValue, projection.RequiredCourseCompleted);
			Assert.AreEqual(rank.MinKarma, projection.MinKarma);
			Assert.AreEqual(rank.TournamentWinsRequired, projection.TournamentWinsRequired);
			Assert.IsTrue(projection.IsCurrent);
			Assert.IsFalse(projection.IsReached);
			Assert.IsTrue(projection.IsNext);
			Assert.IsFalse(projection.IsAvailable);
			Assert.AreEqual(RequirementFailure.None, projection.Failure);
			Assert.AreEqual(1234L, projection.CurrentXp);
			Assert.AreEqual(3, projection.CurrentPcRating);
			Assert.AreEqual(4, projection.CurrentKarma);
			Assert.AreEqual(5, projection.CurrentTournamentWins);
			Assert.IsTrue(projection.XpRequirementMet);
			Assert.IsFalse(projection.PcRatingRequirementMet);
			Assert.IsTrue(projection.KarmaRequirementMet);
			Assert.IsFalse(projection.TournamentWinsRequirementMet);
		}

		[Test]
		public void Constructor_NullRank_ThrowsArgumentNullException()
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(null));
			ArgumentNullException exception = invocationException.InnerException as ArgumentNullException;

			Assert.IsNotNull(exception);
			Assert.AreEqual("rank", exception.ParamName);
		}
	}
}