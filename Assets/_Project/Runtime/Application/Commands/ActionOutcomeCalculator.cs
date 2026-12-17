namespace CareerXP
{
	internal static class ActionOutcomeCalculator
	{
		public static GameStateSnapshot Calculate(GameStateSnapshot before, ActionDefinition action, NeedsConfig needs)
		{
			CharacterSnapshot initial = before.Character;
			CharacterState character = CharacterState.StartNew(new StartingConfig(
				initial.Money.Cents,
				initial.Xp,
				initial.Karma,
				initial.Satiety,
				initial.Energy,
				0));
			character.Restore(initial);

			if (!character.Wallet.TrySpend(Money.FromCents(action.CostMinor)))
			{
				throw new System.InvalidOperationException("action cost could not be reserved");
			}

			if (action.DurationMinutes > long.MaxValue - before.Minute)
			{
				throw new System.ArgumentOutOfRangeException("minutes", action.DurationMinutes, "the clock would overflow");
			}

			long minuteAfter = before.Minute + action.DurationMinutes;
			character.DecaySatiety(action.DurationMinutes, needs.SatietyLossPerHour);
			character.AddSatiety(action.SatietyDelta);

			if (!character.TryApplyEnergy(action.EnergyDelta))
			{
				throw new System.InvalidOperationException("action energy requirement was not met");
			}

			character.AddXp(RewardCalculator.Xp(action.RewardXp));
			Money reward = RewardCalculator.Income(
				Money.FromCents(action.Effects.RewardMinor),
				RewardCalculator.NeutralMultiplierBps,
				RewardCalculator.NeutralMultiplierBps);

			if (!character.Wallet.TryDeposit(reward))
			{
				throw new System.OverflowException("action reward would exceed the maximum money amount");
			}

			int pcRating = action.Effects.TargetPcRating ?? before.PcRating;

			return new GameStateSnapshot(character.Capture(), minuteAfter, before.RandomState, pcRating);
		}
	}
}