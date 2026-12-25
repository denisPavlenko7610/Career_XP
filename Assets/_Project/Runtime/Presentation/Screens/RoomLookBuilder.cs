using System;

namespace CareerXP.Presentation
{
	public static class RoomLookBuilder
	{
		public const int SecondScreenTier = 2;
		public const int ThirdScreenTier = 4;
		public const int FirstDiplomaCourses = 1;
		public const int SecondDiplomaCourses = 5;
		public const int PosterRank = 4;
		public const int NeonSignRank = 7;
		public const int WarmFinishComfort = 30;

		public static RoomLook Build(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			CareerRankProjection rank = projection.CareerWork?.CurrentRank;

			return new RoomLook(
				GetDeskLevel(projection.PcEquipment),
				GetDiplomas(projection.Learning),
				rank != null && rank.CurrentTournamentWins > 0,
				rank != null && rank.Rank >= PosterRank && rank.Rank < NeonSignRank,
				rank != null && rank.Rank >= NeonSignRank,
				GetFinish(projection.Property));
		}

		private static int GetDeskLevel(PcEquipmentProjection equipment)
		{
			if (equipment == null)
			{
				return 0;
			}

			foreach (PcEquipmentSlotProjection slot in equipment.Slots)
			{
				if (slot.Slot != PcEquipmentSlot.Monitor)
				{
					continue;
				}

				if (slot.CurrentItemTier >= ThirdScreenTier)
				{
					return 2;
				}

				return slot.CurrentItemTier >= SecondScreenTier ? 1 : 0;
			}

			return 0;
		}

		private static int GetDiplomas(LearningProjection learning)
		{
			if (learning == null)
			{
				return 0;
			}

			int completed = 0;

			foreach (LearningCourseProjection course in learning.Courses)
			{
				completed += course.IsCompleted ? 1 : 0;
			}

			if (completed >= SecondDiplomaCourses)
			{
				return 2;
			}

			return completed >= FirstDiplomaCourses ? 1 : 0;
		}

		private static RoomFinish GetFinish(PropertyProjection property)
		{
			if (property == null)
			{
				return RoomFinish.Plain;
			}

			foreach (HousingOptionProjection option in property.Housing)
			{
				if (!option.IsActive)
				{
					continue;
				}

				if (option.Definition.OwnershipType == HousingOwnershipType.Purchase)
				{
					return RoomFinish.Light;
				}

				return option.Definition.Comfort >= WarmFinishComfort ? RoomFinish.Warm : RoomFinish.Plain;
			}

			return RoomFinish.Plain;
		}
	}
}
