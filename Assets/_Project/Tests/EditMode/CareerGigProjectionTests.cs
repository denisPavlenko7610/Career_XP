using System;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CareerGigProjectionTests
	{
		private static GigDefinition CreateGig()
		{
			return new GigDefinition(
				ContentId.Create("classic.gig.test"),
				"classic.gig.test.name",
				45,
				12345L,
				67,
				8,
				ContentId.Create("classic.rank.03"),
				12,
				ContentId.Create("classic.software.test"));
		}

		private static CareerGigProjection CreateProjection(
			GigDefinition gig,
			string currentRankNameKey,
			string requiredRankNameKey,
			int currentPcRating,
			int currentEnergy,
			RequirementResult requirement,
			int durationMinutes)
		{
			ConstructorInfo constructor = typeof(CareerGigProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(GigDefinition),
					typeof(string),
					typeof(string),
					typeof(int),
					typeof(int),
					typeof(RequirementResult),
					typeof(int),
					typeof(WorldTopic?),
					typeof(int),
					typeof(bool)
				},
				null);
			Assert.IsNotNull(constructor, "CareerGigProjection constructor was not found");

			return (CareerGigProjection)constructor.Invoke(new object[]
			{
				gig,
				currentRankNameKey,
				requiredRankNameKey,
				currentPcRating,
				currentEnergy,
				requirement,
				durationMinutes,
				null,
				RewardCalculator.NeutralMultiplierBps,
				false
			});
		}

		private static TException AssertConstructorThrows<TException>(
			GigDefinition gig,
			string currentRankNameKey,
			string requiredRankNameKey)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(
					gig,
					currentRankNameKey,
					requiredRankNameKey,
					10,
					80,
					RequirementResult.Met,
					45));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_ValidGig_ProjectsAllFieldsAndMetRequirement()
		{
			GigDefinition gig = CreateGig();
			CareerGigProjection projection = CreateProjection(
				gig,
				"career.rank.current.name",
				"career.rank.required.name",
				25,
				70,
				RequirementResult.Met,
				30);

			Assert.AreEqual(gig.Id, projection.Id);
			Assert.AreEqual(gig.NameKey, projection.NameKey);
			Assert.AreEqual("career.rank.current.name", projection.CurrentRankNameKey);
			Assert.AreEqual(30, projection.DurationMinutes);
			Assert.AreEqual(gig.RewardMinor, projection.RewardMinor);
			Assert.AreEqual(gig.RewardXp, projection.RewardXp);
			Assert.AreEqual(gig.EnergyCost, projection.EnergyCost);
			Assert.AreEqual(gig.RequiredRankId, projection.RequiredRankId);
			Assert.AreEqual("career.rank.required.name", projection.RequiredRankNameKey);
			Assert.AreEqual(25, projection.CurrentPcRating);
			Assert.AreEqual(gig.MinPcRating, projection.MinPcRating);
			Assert.AreEqual(70, projection.CurrentEnergy);
			Assert.AreEqual(gig.RequiredSoftwareId, projection.RequiredSoftwareId);
			Assert.AreEqual("classic.software.test.name", projection.RequiredSoftwareNameKey);
			Assert.IsTrue(projection.IsAvailable);
			Assert.AreEqual(RequirementFailure.None, projection.Failure);
		}

		[Test]
		public void Constructor_MinimumGigValues_ProjectsBoundaryValuesAndOptionalSoftware()
		{
			GigDefinition gig = new GigDefinition(
				ContentId.Create("classic.gig.minimum"),
				"classic.gig.minimum.name",
				1,
				0,
				0,
				0,
				ContentId.Create("classic.rank.03"),
				0,
				null);
			CareerGigProjection projection = CreateProjection(
				gig,
				"career.rank.current.name",
				"career.rank.required.name",
				0,
				0,
				RequirementResult.Met,
				1);

			Assert.AreEqual(1, projection.DurationMinutes);
			Assert.AreEqual(0, projection.RewardMinor);
			Assert.AreEqual(0, projection.RewardXp);
			Assert.AreEqual(0, projection.EnergyCost);
			Assert.AreEqual(0, projection.CurrentPcRating);
			Assert.AreEqual(0, projection.MinPcRating);
			Assert.AreEqual(0, projection.CurrentEnergy);
			Assert.IsNull(projection.RequiredSoftwareId);
			Assert.IsNull(projection.RequiredSoftwareNameKey);
			Assert.IsTrue(projection.IsAvailable);
		}

		[Test]
		public void Constructor_FailedRequirement_ProjectsFailure()
		{
			CareerGigProjection projection = CreateProjection(
				CreateGig(),
				"career.rank.current.name",
				"career.rank.required.name",
				25,
				7,
				RequirementResult.Fail(RequirementFailure.EnergyTooLow),
				30);

			Assert.IsFalse(projection.IsAvailable);
			Assert.AreEqual(RequirementFailure.EnergyTooLow, projection.Failure);
		}

		[Test]
		public void Constructor_NullGig_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				null,
				"career.rank.current.name",
				"career.rank.required.name");

			Assert.AreEqual("gig", exception.ParamName);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Constructor_WhiteSpaceCurrentRankNameKey_ThrowsArgumentException(string currentRankNameKey)
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				CreateGig(),
				currentRankNameKey,
				"career.rank.required.name");

			Assert.AreEqual("currentRankNameKey", exception.ParamName);
			StringAssert.Contains("currentRankNameKey is required", exception.Message);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Constructor_WhiteSpaceRequiredRankNameKey_ThrowsArgumentException(string requiredRankNameKey)
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				CreateGig(),
				"career.rank.current.name",
				requiredRankNameKey);

			Assert.AreEqual("requiredRankNameKey", exception.ParamName);
			StringAssert.Contains("requiredRankNameKey is required", exception.Message);
		}
	}
}