using System;
using System.Collections.Generic;

namespace CareerXP.Presentation
{
	public static class RoomGoalBuilder
	{
		public const int VisibleSteps = 3;

		private const int FullPercent = 100;

		public static IReadOnlyList<RoomGoalStep> GetSteps(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomGoalStep> steps = new List<RoomGoalStep>();
			CareerRankProjection next = projection.CareerWork?.NextRank;

			if (next == null)
			{
				return steps.AsReadOnly();
			}

			steps.Add(new RoomGoalStep(
				RoomGoalStepKind.Xp,
				projection.CareerWork.CurrentXp,
				next.XpRequired,
				next.XpRequirementMet));

			if (next.RequiredCourseId.HasValue)
			{
				steps.Add(new RoomGoalStep(
					RoomGoalStepKind.Course,
					GetCoursePercent(projection, next.RequiredCourseId.Value),
					FullPercent,
					next.RequiredCourseCompleted));
			}

			steps.Add(new RoomGoalStep(
				RoomGoalStepKind.PcRating,
				next.CurrentPcRating,
				next.MinPcRating,
				next.PcRatingRequirementMet));

			if (next.TournamentWinsRequired > 0)
			{
				steps.Add(new RoomGoalStep(
					RoomGoalStepKind.Tournament,
					next.CurrentTournamentWins,
					next.TournamentWinsRequired,
					next.TournamentWinsRequirementMet));
			}

			if (!next.KarmaRequirementMet)
			{
				steps.Add(new RoomGoalStep(RoomGoalStepKind.Karma, next.CurrentKarma, next.MinKarma, false));
			}

			return steps.AsReadOnly();
		}

		public static IReadOnlyList<RoomGoalStep> GetVisibleSteps(IReadOnlyList<RoomGoalStep> steps)
		{
			if (steps == null)
			{
				throw new ArgumentNullException(nameof(steps));
			}

			List<RoomGoalStep> visible = new List<RoomGoalStep>(steps);

			for (int index = visible.Count - 1; index >= 0 && visible.Count > VisibleSteps; index--)
			{
				if (visible[index].IsDone)
				{
					visible.RemoveAt(index);
				}
			}

			if (visible.Count > VisibleSteps)
			{
				visible.RemoveRange(VisibleSteps, visible.Count - VisibleSteps);
			}

			return visible.AsReadOnly();
		}

		private static long GetCoursePercent(GameSessionProjection projection, ContentId courseId)
		{
			if (projection.Learning == null)
			{
				return 0;
			}

			foreach (LearningCourseProjection course in projection.Learning.Courses)
			{
				if (course.Id != courseId)
				{
					continue;
				}

				if (course.IsCompleted)
				{
					return FullPercent;
				}

				return course.IsPurchased && course.DurationMinutes > 0
					? (long)(course.DurationMinutes - course.RemainingMinutes) * FullPercent / course.DurationMinutes
					: 0;
			}

			return 0;
		}
	}
}
