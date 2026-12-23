using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CourseProgressSnapshotTests
	{
		[Test]
		public void Constructor_InvalidCourseId_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseProgressSnapshot(default(ContentId), 0));

			Assert.AreEqual("courseId", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeRemainingMinutes_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new CourseProgressSnapshot(ContentId.Create("course.test"), -1));

			Assert.AreEqual("remainingMinutes", exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(90)]
		public void Constructor_ValidValues_CreatesSnapshot(int remainingMinutes)
		{
			ContentId courseId = ContentId.Create("course.test");

			CourseProgressSnapshot snapshot = new CourseProgressSnapshot(courseId, remainingMinutes);

			Assert.AreEqual(courseId, snapshot.CourseId);
			Assert.AreEqual(remainingMinutes, snapshot.RemainingMinutes);
		}
	}
}