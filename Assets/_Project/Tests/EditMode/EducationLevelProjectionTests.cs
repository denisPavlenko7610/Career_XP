using System;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class EducationLevelProjectionTests
	{
		private static EducationLevelProjection CreateProjection(EducationDefinition education, string prerequisiteNameKey)
		{
			ConstructorInfo constructor = typeof(EducationLevelProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(EducationDefinition),
					typeof(string)
				},
				null);
			Assert.IsNotNull(constructor, "EducationLevelProjection constructor was not found");

			return (EducationLevelProjection)constructor.Invoke(new object[] { education, prerequisiteNameKey });
		}

		private static TException AssertConstructorThrows<TException>(EducationDefinition education, string prerequisiteNameKey)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(education, prerequisiteNameKey));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_ValidEducation_ProjectsDefinitionAndPrerequisiteValues()
		{
			ContentId prerequisiteId = ContentId.Create("education.test.prerequisite");
			EducationDefinition education = new EducationDefinition(
				ContentId.Create("education.test"),
				"education.test.name",
				3,
				12500,
				480,
				150,
				prerequisiteId,
				false);
			EducationLevelProjection projection = CreateProjection(education, "education.prerequisite.name");

			Assert.AreEqual(education.Id, projection.Id);
			Assert.AreEqual(education.NameKey, projection.NameKey);
			Assert.AreEqual(education.Level, projection.Level);
			Assert.AreEqual(education.CostMinor, projection.CostMinor);
			Assert.AreEqual(education.DurationMinutes, projection.DurationMinutes);
			Assert.AreEqual(education.RewardXp, projection.RewardXp);
			Assert.AreEqual("education.prerequisite.name", projection.PrerequisiteNameKey);
			Assert.AreEqual(education.IsStarting, projection.IsStarting);
		}

		[Test]
		public void Constructor_MinimumEducationValues_ProjectsBoundaryValues()
		{
			EducationDefinition education = new EducationDefinition(
				ContentId.Create("education.starting"),
				"education.starting.name",
				1,
				0,
				0,
				0,
				null,
				true);
			EducationLevelProjection projection = CreateProjection(education, null);

			Assert.AreEqual(education.Id, projection.Id);
			Assert.AreEqual(1, projection.Level);
			Assert.AreEqual(0, projection.CostMinor);
			Assert.AreEqual(0, projection.DurationMinutes);
			Assert.AreEqual(0, projection.RewardXp);
			Assert.IsNull(projection.PrerequisiteNameKey);
			Assert.IsTrue(projection.IsStarting);
		}

		[Test]
		public void Constructor_NullEducation_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(null, null);

			Assert.AreEqual("education", exception.ParamName);
		}
	}
}