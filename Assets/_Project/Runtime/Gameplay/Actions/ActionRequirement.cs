namespace CareerXP
{
	public readonly struct ActionRequirement
	{
		private const int MaximumStatValue = 100;

		public ActionRequirement(ContentId actionId, int minimumEnergy, int minimumSatiety, int? maximumSatiety)
		{
			ValidateStatRequirement(actionId, "minimumEnergy", minimumEnergy);
			ValidateStatRequirement(actionId, "minimumSatiety", minimumSatiety);

			if (maximumSatiety.HasValue)
			{
				ValidateStatRequirement(actionId, "maximumSatiety", maximumSatiety.Value);

				if (minimumSatiety > maximumSatiety.Value)
				{
					throw DefinitionGuard.Fail(actionId, "maximumSatiety", "must not be below minimumSatiety");
				}
			}

			MinimumEnergy = minimumEnergy;
			MinimumSatiety = minimumSatiety;
			MaximumSatiety = maximumSatiety;
		}

		public int MinimumEnergy { get; }

		public int MinimumSatiety { get; }

		public int? MaximumSatiety { get; }

		private static void ValidateStatRequirement(ContentId actionId, string field, int value)
		{
			if (value < 0 || value > MaximumStatValue)
			{
				throw DefinitionGuard.Fail(actionId, field, "must be between 0 and " + MaximumStatValue + ", was " + value);
			}
		}
	}
}