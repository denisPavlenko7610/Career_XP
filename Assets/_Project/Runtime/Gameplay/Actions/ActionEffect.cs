namespace CareerXP
{
	public readonly struct ActionEffect
	{
		public ActionEffect(ContentId actionId, int rewardXp, int energyDelta, int satietyDelta, long rewardMinor = 0)
		{
			RewardXp = DefinitionGuard.NotNegative(actionId, "rewardXp", rewardXp);
			EnergyDelta = energyDelta;
			SatietyDelta = satietyDelta;
			RewardMinor = DefinitionGuard.NotNegative(actionId, "rewardMinor", rewardMinor);
		}

		public int RewardXp { get; }

		public int EnergyDelta { get; }

		public int SatietyDelta { get; }

		public long RewardMinor { get; }
	}
}