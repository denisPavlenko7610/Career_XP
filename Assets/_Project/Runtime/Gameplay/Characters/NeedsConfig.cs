using System;

namespace CareerXP
{
	public sealed class NeedsConfig
	{
		public NeedsConfig(int satietyLossPerHour)
		{
			if (satietyLossPerHour < 0 || satietyLossPerHour > StartingConfig.MaximumNeed)
			{
				throw new ArgumentOutOfRangeException(nameof(satietyLossPerHour), satietyLossPerHour, "satietyLossPerHour must be between 0 and " + StartingConfig.MaximumNeed);
			}

			SatietyLossPerHour = satietyLossPerHour;
		}

		public int SatietyLossPerHour { get; }
	}
}
