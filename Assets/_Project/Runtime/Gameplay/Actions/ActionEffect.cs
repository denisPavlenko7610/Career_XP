namespace CareerXP
{
	public readonly struct ActionEffect
	{
		public ActionEffect(ContentId actionId, int rewardXp, int energyDelta, int satietyDelta)
		{
			RewardXp = DefinitionGuard.NotNegative(actionId, "rewardXp", rewardXp);
			EnergyDelta = energyDelta;
			SatietyDelta = satietyDelta;
		}

		public int RewardXp { get; }

		public int EnergyDelta { get; }

		public int SatietyDelta { get; }
	}
}