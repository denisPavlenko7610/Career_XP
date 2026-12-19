using System;

namespace CareerXP
{
	public static class PcRatingCalculator
	{
		public const int MinimumEquipmentMultiplierBps = RewardCalculator.NeutralMultiplierBps;
		public const int MaximumEquipmentMultiplierBps = 15000;

		public static int Calculate(decimal ratingPoints)
		{
			if (ratingPoints < 0m)
			{
				throw new ArgumentOutOfRangeException(nameof(ratingPoints), ratingPoints, "ratingPoints must not be negative");
			}

			decimal roundedRating = Math.Round(ratingPoints, 0, MidpointRounding.AwayFromZero);

			if (roundedRating >= StartingConfig.MaximumPcRating)
			{
				return StartingConfig.MaximumPcRating;
			}

			return (int)roundedRating;
		}

		public static int EquipmentMultiplierBps(int pcRating)
		{
			if (pcRating < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating must not be negative");
			}

			if (pcRating <= StartingConfig.DefaultPcRating)
			{
				return MinimumEquipmentMultiplierBps;
			}

			if (pcRating >= StartingConfig.MaximumPcRating)
			{
				return MaximumEquipmentMultiplierBps;
			}

			decimal ratingProgress = (decimal)(pcRating - StartingConfig.DefaultPcRating)
				/ (StartingConfig.MaximumPcRating - StartingConfig.DefaultPcRating);
			decimal multiplierProgress = ratingProgress * (MaximumEquipmentMultiplierBps - MinimumEquipmentMultiplierBps);

			return MinimumEquipmentMultiplierBps + (int)Math.Round(multiplierProgress, 0, MidpointRounding.AwayFromZero);
		}
	}
}