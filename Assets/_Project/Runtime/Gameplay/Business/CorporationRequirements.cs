using System;

namespace CareerXP
{
	public sealed class CorporationRequirements
	{
		public CorporationRequirements(int minimumBusinessCount, long minimumCapitalMinor)
		{
			if (minimumBusinessCount <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minimumBusinessCount), minimumBusinessCount, "minimumBusinessCount must be positive");
			}

			if (minimumCapitalMinor <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minimumCapitalMinor), minimumCapitalMinor, "minimumCapitalMinor must be positive");
			}

			MinimumBusinessCount = minimumBusinessCount;
			MinimumCapitalMinor = minimumCapitalMinor;
		}

		public int MinimumBusinessCount { get; }

		public long MinimumCapitalMinor { get; }
	}
}