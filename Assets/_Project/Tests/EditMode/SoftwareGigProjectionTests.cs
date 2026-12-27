using System;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SoftwareGigProjectionTests
	{
		private static SoftwareGigProjection CreateProjection(
			ContentId id,
			string nameKey,
			bool isAvailable,
			RequirementFailure failure)
		{
			ConstructorInfo constructor = typeof(SoftwareGigProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(ContentId),
					typeof(string),
					typeof(bool),
					typeof(RequirementFailure)
				},
				null);
			Assert.IsNotNull(constructor, "SoftwareGigProjection constructor was not found");

			return (SoftwareGigProjection)constructor.Invoke(new object[] { id, nameKey, isAvailable, failure });
		}

		private static TException AssertConstructorThrows<TException>(
			ContentId id,
			string nameKey,
			bool isAvailable,
			RequirementFailure failure)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(id, nameKey, isAvailable, failure));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_ValidValues_ProjectsProperties()
		{
			ContentId id = ContentId.Create("classic.software.editor.gig");
			SoftwareGigProjection projection = CreateProjection(
				id,
				"software.gig.editor.name",
				true,
				RequirementFailure.None);

			Assert.AreEqual(id, projection.Id);
			Assert.AreEqual("software.gig.editor.name", projection.NameKey);
			Assert.IsTrue(projection.IsAvailable);
			Assert.AreEqual(RequirementFailure.None, projection.Failure);
		}

		[Test]
		public void Constructor_MaxLengthIdAndUnavailableGig_ProjectsBoundaryValues()
		{
			ContentId id = ContentId.Create(new string('a', ContentId.MaxLength));
			SoftwareGigProjection projection = CreateProjection(
				id,
				"software.gig.editor.name",
				false,
				RequirementFailure.NoAlternativeMet);

			Assert.AreEqual(id, projection.Id);
			Assert.IsFalse(projection.IsAvailable);
			Assert.AreEqual(RequirementFailure.NoAlternativeMet, projection.Failure);
		}

		[Test]
		public void Constructor_InvalidId_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				default(ContentId),
				"software.gig.editor.name",
				true,
				RequirementFailure.None);

			Assert.AreEqual("id", exception.ParamName);
			StringAssert.StartsWith("id must be valid", exception.Message);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Constructor_WhitespaceNameKey_ThrowsArgumentException(string nameKey)
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				ContentId.Create("classic.software.editor.gig"),
				nameKey,
				true,
				RequirementFailure.None);

			Assert.AreEqual("nameKey", exception.ParamName);
			StringAssert.StartsWith("nameKey is required", exception.Message);
		}
	}
}