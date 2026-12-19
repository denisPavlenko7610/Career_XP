namespace CareerXP
{
	public readonly struct ActionEffect
	{
		public ActionEffect(
			ContentId actionId,
			int rewardXp,
			int energyDelta,
			int satietyDelta,
			long rewardMinor = 0,
			int? targetPcRating = null,
			int karmaDelta = 0
		)
		{
			RewardXp = DefinitionGuard.NotNegative(actionId, "rewardXp", rewardXp);
			EnergyDelta = energyDelta;
			SatietyDelta = satietyDelta;
			RewardMinor = DefinitionGuard.NotNegative(actionId, "rewardMinor", rewardMinor);
			KarmaDelta = karmaDelta;

			if (targetPcRating.HasValue && (targetPcRating.Value <= 0 || targetPcRating.Value > StartingConfig.MaximumPcRating))
			{
				throw DefinitionGuard.Fail(actionId, "targetPcRating", "must be between 1 and " + StartingConfig.MaximumPcRating);
			}

			TargetPcRating = targetPcRating;
		}

		public int RewardXp { get; }

		public int EnergyDelta { get; }

		public int SatietyDelta { get; }

		public long RewardMinor { get; }

		public int KarmaDelta { get; }

		public int? TargetPcRating { get; }
	}
}