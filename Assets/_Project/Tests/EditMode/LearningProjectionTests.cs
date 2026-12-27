using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class LearningProjectionTests
	{
		private static LearningProjection CreateProjection(
			IEnumerable<EducationLevelProjection> educationLevels,
			IEnumerable<LearningCourseProjection> courses)
		{
			ConstructorInfo constructor = typeof(LearningProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(IEnumerable<EducationLevelProjection>),
					typeof(IEnumerable<LearningCourseProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "LearningProjection constructor was not found");

			return (LearningProjection)constructor.Invoke(new object[] { educationLevels, courses });
		}

		private static TException AssertConstructorThrows<TException>(
			IEnumerable<EducationLevelProjection> educationLevels,
			IEnumerable<LearningCourseProjection> courses)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(educationLevels, courses));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_NullEducationLevels_ThrowsArgumentNullException()
		{
			IEnumerable<EducationLevelProjection> educationLevels = null;
			IEnumerable<LearningCourseProjection> courses = new LearningCourseProjection[0];
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(educationLevels, courses);

			Assert.AreEqual("educationLevels", exception.ParamName);
		}

		[Test]
		public void Constructor_NullCourses_ThrowsArgumentNullException()
		{
			IEnumerable<EducationLevelProjection> educationLevels = new EducationLevelProjection[0];
			IEnumerable<LearningCourseProjection> courses = null;
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(educationLevels, courses);

			Assert.AreEqual("courses", exception.ParamName);
		}

		[Test]
		public void Constructor_EmptyCollections_CopiesAndExposesReadOnlyLists()
		{
			List<EducationLevelProjection> educationLevels = new List<EducationLevelProjection>();
			List<LearningCourseProjection> courses = new List<LearningCourseProjection>();
			LearningProjection projection = CreateProjection(educationLevels, courses);

			Assert.AreEqual(0, projection.EducationLevels.Count);
			Assert.AreEqual(0, projection.Courses.Count);
			Assert.Throws<NotSupportedException>(() => ((IList<EducationLevelProjection>)projection.EducationLevels).Add(null));
			Assert.Throws<NotSupportedException>(() => ((IList<LearningCourseProjection>)projection.Courses).Add(null));

			educationLevels.Add(null);
			courses.Add(null);

			Assert.AreEqual(0, projection.EducationLevels.Count);
			Assert.AreEqual(0, projection.Courses.Count);
		}
	}
}