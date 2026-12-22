using System;

namespace CareerXP
{
	public sealed class TransportDefinition : IContentDefinition
	{
		public const int MaximumTravelTimeReductionBps = 10000;

		public TransportDefinition(
			ContentId id,
			string nameKey,
			long priceMinor,
			int travelTimeReductionBps,
			int resaleBps = 0,
			long maintenanceMinorMonthly = 0)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			PriceMinor = DefinitionGuard.NotNegative(id, "priceMinor", priceMinor);

			if (PriceMinor == 0)
			{
				throw DefinitionGuard.Fail(id, "priceMinor", "must be positive");
			}

			if (travelTimeReductionBps <= 0 || travelTimeReductionBps > MaximumTravelTimeReductionBps)
			{
				throw DefinitionGuard.Fail(id, "travelTimeReductionBps", "must be between 1 and " + MaximumTravelTimeReductionBps);
			}

			TravelTimeReductionBps = travelTimeReductionBps;
			ResaleBps = DefinitionGuard.NotNegative(id, "resaleBps", resaleBps);
			MaintenanceMinorMonthly = DefinitionGuard.NotNegative(id, "maintenanceMinorMonthly", maintenanceMinorMonthly);

			if (ResaleBps >= 10000)
			{
				throw DefinitionGuard.Fail(id, "resaleBps", "must be less than 10000");
			}

			if (ResaleBps == 0)
			{
				throw DefinitionGuard.Fail(id, "resaleBps", "must be positive");
			}

			if (MaintenanceMinorMonthly == 0)
			{
				throw DefinitionGuard.Fail(id, "maintenanceMinorMonthly", "must be positive");
			}
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long PriceMinor { get; }

		public int TravelTimeReductionBps { get; }

		public int ResaleBps { get; }

		public long MaintenanceMinorMonthly { get; }

		public long GetResaleValueMinor()
		{
			long wholeThousands = PriceMinor / 10000L;
			long remainder = PriceMinor % 10000L;

			return wholeThousands * ResaleBps + remainder * ResaleBps / 10000L;
		}

		public int GetEffectiveTravelDurationMinutes(int durationMinutes)
		{
			if (durationMinutes <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(durationMinutes), durationMinutes, "Duration must be positive");
			}

			long remainingBps = 10000L - TravelTimeReductionBps;
			long scaledDuration = (long)durationMinutes * remainingBps;
			long roundedDuration = (scaledDuration + 9999L) / 10000L;

			return (int)Math.Max(1L, roundedDuration);
		}
	}
}