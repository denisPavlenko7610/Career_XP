using System;

namespace CareerXP
{
	public sealed class RestDefinition : IContentDefinition
	{
		private const int BasisPointsPerWhole = 10000;
		private const int BasisPointsPerComfortPoint = 20;
		private const int MaximumDurationReductionBasisPoints = 2000;

		public RestDefinition(ContentId id, string nameKey, long priceMinor, int durationMinutes, int energyGain)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			PriceMinor = DefinitionGuard.NotNegative(id, "priceMinor", priceMinor);
			DurationMinutes = DefinitionGuard.Positive(id, "durationMinutes", durationMinutes);
			EnergyGain = DefinitionGuard.NotNegative(id, "energyGain", energyGain);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long PriceMinor { get; }

		public int DurationMinutes { get; }

		public int EnergyGain { get; }

		public int GetEffectiveDurationMinutes(int housingComfort)
		{
			if (housingComfort < 0 || housingComfort > 100)
			{
				throw new ArgumentOutOfRangeException(nameof(housingComfort), housingComfort, "comfort must be within 0 and 100");
			}

			int reductionBasisPoints = Math.Min(
				housingComfort * BasisPointsPerComfortPoint,
				MaximumDurationReductionBasisPoints);
			long remainingBasisPoints = BasisPointsPerWhole - reductionBasisPoints;
			long durationNumerator = (long)DurationMinutes * remainingBasisPoints;
			long effectiveDuration = (durationNumerator + BasisPointsPerWhole - 1) / BasisPointsPerWhole;

			return (int)Math.Max(1L, effectiveDuration);
		}
	}
}
