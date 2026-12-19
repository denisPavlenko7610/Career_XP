using System;

namespace CareerXP
{
	public sealed class CourseProgressSnapshot
	{
		public CourseProgressSnapshot(ContentId courseId, int remainingMinutes)
		{
			if (!courseId.IsValid)
			{
				throw new ArgumentException("Course id must be valid", nameof(courseId));
			}

			if (remainingMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(remainingMinutes), remainingMinutes, "Remaining minutes must not be negative");
			}

			CourseId = courseId;
			RemainingMinutes = remainingMinutes;
		}

		public ContentId CourseId { get; }

		public int RemainingMinutes { get; }
	}
}