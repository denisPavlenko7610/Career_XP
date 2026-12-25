using System.Collections.Generic;

namespace CareerXP.Presentation
{
	public static class ActivityLookup
	{
		public static bool TryFindAction(GameSessionProjection projection, ContentId id, out string nameKey)
		{
			foreach (ActionQueryResult action in projection.Actions)
			{
				if (action.ActionId == id)
				{
					nameKey = action.NameKey;

					return !action.TargetPcRating.HasValue;
				}
			}

			nameKey = null;

			return projection.FoodRest != null
				&& (TryFindOption(projection.FoodRest.Food, id, out nameKey)
					|| TryFindOption(projection.FoodRest.Rest, id, out nameKey));
		}

		public static bool TryFindGig(GameSessionProjection projection, ContentId id, out string nameKey, out int minutes)
		{
			if (projection.CareerWork != null)
			{
				foreach (CareerGigProjection gig in projection.CareerWork.Gigs)
				{
					if (gig.Id == id)
					{
						nameKey = gig.NameKey;
						minutes = gig.DurationMinutes;

						return minutes > 0;
					}
				}
			}

			nameKey = null;
			minutes = 0;

			return false;
		}

		public static bool TryFindStudy(GameSessionProjection projection, ContentId id, out string nameKey, out int minutes)
		{
			if (projection.Learning != null)
			{
				foreach (LearningCourseProjection course in projection.Learning.Courses)
				{
					if (course.Id == id)
					{
						nameKey = course.NameKey;
						minutes = course.NextBlockMinutes;

						return minutes > 0;
					}
				}
			}

			nameKey = null;
			minutes = 0;

			return false;
		}

		private static bool TryFindOption(IReadOnlyList<FoodRestOptionProjection> options, ContentId id, out string nameKey)
		{
			foreach (FoodRestOptionProjection option in options)
			{
				if (option.Id == id)
				{
					nameKey = option.NameKey;

					return true;
				}
			}

			nameKey = null;

			return false;
		}
	}
}
