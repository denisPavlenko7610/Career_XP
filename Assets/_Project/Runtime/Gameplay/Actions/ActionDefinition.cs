namespace CareerXP
{
	public sealed class ActionDefinition : IContentDefinition
	{
		public ActionDefinition(ContentId id, string nameKey, int durationMinutes, long costMinor, ActionRequirement requirements, ActionEffect effects, int cooldownMinutes, string handlerId, bool requiresTravel = false)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			CostMinor = DefinitionGuard.NotNegative(id, "costMinor", costMinor);
			Requirements = requirements;
			Effects = effects;
			CooldownMinutes = DefinitionGuard.NotNegative(id, "cooldownMinutes", cooldownMinutes);
			HandlerId = DefinitionGuard.Text(id, "handlerId", handlerId);
			RequiresTravel = requiresTravel;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int DurationMinutes { get; }

		public long CostMinor { get; }

		public ActionRequirement Requirements { get; }

		public ActionEffect Effects { get; }

		public int CooldownMinutes { get; }

		public int RewardXp
		{
			get { return Effects.RewardXp; }
		}

		public int EnergyDelta
		{
			get { return Effects.EnergyDelta; }
		}

		public int SatietyDelta
		{
			get { return Effects.SatietyDelta; }
		}

		public string HandlerId { get; }

		public bool RequiresTravel { get; }
	}
}
