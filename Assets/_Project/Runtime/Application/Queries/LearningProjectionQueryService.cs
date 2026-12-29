using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class LearningProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<EducationDefinition> _education;
		private readonly ContentCatalog<CourseDefinition> _courses;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly WorldMarket _market;

		public LearningProjectionQueryService(
			GameState state,
			ContentCatalog<EducationDefinition> education,
			ContentCatalog<CourseDefinition> courses,
			ContentCatalog<CareerRankDefinition> ranks,
			WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_education = education ?? throw new ArgumentNullException(nameof(education));
			_courses = courses ?? throw new ArgumentNullException(nameof(courses));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_market = market;
		}

		public LearningProjection GetProjection()
		{
			List<EducationDefinition> educationDefinitions = new List<EducationDefinition>(_education.All);
			educationDefinitions.Sort((EducationDefinition left, EducationDefinition right) => left.Level.CompareTo(right.Level));
			List<EducationLevelProjection> educationLevels = new List<EducationLevelProjection>(educationDefinitions.Count);

			foreach (EducationDefinition definition in educationDefinitions)
			{
				string prerequisiteNameKey = null;

				if (definition.PrerequisiteId.HasValue && _education.TryGet(definition.PrerequisiteId.Value, out EducationDefinition prerequisite))
				{
					prerequisiteNameKey = prerequisite.NameKey;
				}

				educationLevels.Add(new EducationLevelProjection(definition, prerequisiteNameKey));
			}

			HashSet<ContentId> completedCourseIds = new HashSet<ContentId>(_state.Career.CompletedCourseIds);
			List<LearningCourseProjection> courses = new List<LearningCourseProjection>(_courses.Count);

			foreach (CourseDefinition course in _courses.All)
			{
				bool isOwned = _state.Courses != null && _state.Courses.HasCourse(course.Id);
				int remainingMinutes = course.DurationMinutes;

				if (isOwned && _state.Courses.TryGetRemainingMinutes(course.Id, out int savedRemainingMinutes))
				{
					remainingMinutes = savedRemainingMinutes;
				}

				bool isCompleted = completedCourseIds.Contains(course.Id) || (isOwned && remainingMinutes == 0);

				if (isCompleted)
				{
					remainingMinutes = 0;
				}

				bool isPurchased = isOwned || isCompleted;
				bool canPurchase = !isPurchased && _state.Character.MoneyMinor >= course.CostMinor;
				string prerequisiteNameKey = null;

				if (course.PrerequisiteCourseId.HasValue && _courses.TryGet(course.PrerequisiteCourseId.Value, out CourseDefinition prerequisiteCourse))
				{
					prerequisiteNameKey = ResolveName(prerequisiteCourse);
				}

				List<string> requiredRankNameKeys = new List<string>();

				foreach (CareerRankDefinition rank in _ranks.All)
				{
					if (rank.RequiredCourseId.HasValue && rank.RequiredCourseId.Value == course.Id)
					{
						requiredRankNameKeys.Add(rank.NameKey);
					}
				}

				courses.Add(new LearningCourseProjection(
					course,
					prerequisiteNameKey,
					isPurchased,
					isCompleted,
					remainingMinutes,
					canPurchase,
					requiredRankNameKeys)
				{
					NameKey = ResolveName(course)
				});
			}

			return new LearningProjection(educationLevels, courses);
		}

		private string ResolveName(CourseDefinition course)
		{
			return ItemEraNameResolver.Resolve(_market, course.Id, course.NameKey, _state.Clock.TotalMinutes);
		}
	}
}