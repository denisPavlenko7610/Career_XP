using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class LearningProjection
	{
		private readonly IReadOnlyList<EducationLevelProjection> _educationLevels;
		private readonly IReadOnlyList<LearningCourseProjection> _courses;

		internal LearningProjection(
			IEnumerable<EducationLevelProjection> educationLevels,
			IEnumerable<LearningCourseProjection> courses)
		{
			if (educationLevels == null)
			{
				throw new ArgumentNullException(nameof(educationLevels));
			}

			if (courses == null)
			{
				throw new ArgumentNullException(nameof(courses));
			}

			List<EducationLevelProjection> educationCopy = new List<EducationLevelProjection>(educationLevels);
			List<LearningCourseProjection> courseCopy = new List<LearningCourseProjection>(courses);
			_educationLevels = educationCopy.AsReadOnly();
			_courses = courseCopy.AsReadOnly();
		}

		public IReadOnlyList<EducationLevelProjection> EducationLevels
		{
			get { return _educationLevels; }
		}

		public IReadOnlyList<LearningCourseProjection> Courses
		{
			get { return _courses; }
		}
	}

	public sealed class EducationLevelProjection
	{
		internal EducationLevelProjection(EducationDefinition education, string prerequisiteNameKey)
		{
			if (education == null)
			{
				throw new ArgumentNullException(nameof(education));
			}

			Id = education.Id;
			NameKey = education.NameKey;
			Level = education.Level;
			CostMinor = education.CostMinor;
			DurationMinutes = education.DurationMinutes;
			RewardXp = education.RewardXp;
			PrerequisiteNameKey = prerequisiteNameKey;
			IsStarting = education.IsStarting;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Level { get; }

		public long CostMinor { get; }

		public int DurationMinutes { get; }

		public int RewardXp { get; }

		public string PrerequisiteNameKey { get; }

		public bool IsStarting { get; }
	}

	public sealed class LearningCourseProjection
	{
		private readonly IReadOnlyList<string> _requiredRankNameKeys;

		internal LearningCourseProjection(
			CourseDefinition course,
			string prerequisiteNameKey,
			bool isPurchased,
			bool isCompleted,
			int remainingMinutes,
			bool canPurchase,
			IEnumerable<string> requiredRankNameKeys)
		{
			if (course == null)
			{
				throw new ArgumentNullException(nameof(course));
			}

			if (remainingMinutes < 0 || remainingMinutes > course.DurationMinutes)
			{
				throw new ArgumentOutOfRangeException(nameof(remainingMinutes), remainingMinutes, "remainingMinutes must be within the course duration");
			}

			if (requiredRankNameKeys == null)
			{
				throw new ArgumentNullException(nameof(requiredRankNameKeys));
			}

			Id = course.Id;
			NameKey = course.NameKey;
			CostMinor = course.CostMinor;
			DurationMinutes = course.DurationMinutes;
			RewardXp = course.RewardXp;
			PrerequisiteNameKey = prerequisiteNameKey;
			IsPurchased = isPurchased;
			IsCompleted = isCompleted;
			RemainingMinutes = remainingMinutes;
			NextBlockMinutes = Math.Min(course.BlockMinutes, remainingMinutes);
			NextBlockEnergyCost = CourseStudyCommandHandler.CalculateEnergyCost(NextBlockMinutes);
			CanPurchase = canPurchase;
			List<string> rankNameKeys = new List<string>(requiredRankNameKeys);
			_requiredRankNameKeys = rankNameKeys.AsReadOnly();
		}

		public ContentId Id { get; }

		public string NameKey { get; internal set; }

		public long CostMinor { get; }

		public int DurationMinutes { get; }

		public int RewardXp { get; }

		public string PrerequisiteNameKey { get; }

		public bool IsPurchased { get; }

		public bool IsCompleted { get; }

		public int RemainingMinutes { get; }

		public bool CanPurchase { get; }

		public int NextBlockMinutes { get; }

		public int NextBlockEnergyCost { get; }

		public bool CanStudy
		{
			get { return IsPurchased && !IsCompleted && RemainingMinutes > 0; }
		}

		public IReadOnlyList<string> RequiredRankNameKeys
		{
			get { return _requiredRankNameKeys; }
		}
	}
}