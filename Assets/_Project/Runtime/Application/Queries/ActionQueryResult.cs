namespace CareerXP
{
	public readonly struct ActionQueryResult
	{
		internal ActionQueryResult(ActionDefinition action, RequirementResult requirement)
		{
			ActionId = action.Id;
			NameKey = action.NameKey;
			DurationMinutes = action.DurationMinutes;
			CostMinor = action.CostMinor;
			RewardMinor = action.Effects.RewardMinor;
			RewardXp = action.RewardXp;
			EnergyDelta = action.EnergyDelta;
			SatietyDelta = action.SatietyDelta;
			TargetPcRating = action.Effects.TargetPcRating;
			MinimumEnergy = action.Requirements.MinimumEnergy;
			MinimumSatiety = action.Requirements.MinimumSatiety;
			MaximumSatiety = action.Requirements.MaximumSatiety;
			IsAvailable = requirement.IsMet;
			Failure = requirement.Reason;
		}

		public ContentId ActionId { get; }

		public string NameKey { get; }

		public int DurationMinutes { get; }

		public long CostMinor { get; }

		public long RewardMinor { get; }

		public int RewardXp { get; }

		public int EnergyDelta { get; }

		public int SatietyDelta { get; }

		public int? TargetPcRating { get; }

		public int MinimumEnergy { get; }

		public int MinimumSatiety { get; }

		public int? MaximumSatiety { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }
	}
}