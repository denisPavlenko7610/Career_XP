using System;

namespace CareerXP
{
	public sealed class BusinessIncomeSnapshot
	{
		public BusinessIncomeSnapshot(long closedPeriods, int elapsedMilliseconds, long grossUnits, long upkeepUnits)
		{
			if (closedPeriods < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(closedPeriods), closedPeriods, "closedPeriods must not be negative");
			}

			if (elapsedMilliseconds < 0 || elapsedMilliseconds >= BusinessIncomeState.JournalPeriodMilliseconds)
			{
				throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds), elapsedMilliseconds, "elapsedMilliseconds must be inside the journal period");
			}

			if (upkeepUnits < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(upkeepUnits), upkeepUnits, "upkeepUnits must not be negative");
			}

			if (grossUnits < upkeepUnits)
			{
				throw new ArgumentOutOfRangeException(nameof(grossUnits), grossUnits, "grossUnits must not be below upkeepUnits");
			}

			ClosedPeriods = closedPeriods;
			ElapsedMilliseconds = elapsedMilliseconds;
			GrossUnits = grossUnits;
			UpkeepUnits = upkeepUnits;
		}

		public static BusinessIncomeSnapshot Empty
		{
			get { return new BusinessIncomeSnapshot(0, 0, 0, 0); }
		}

		public long ClosedPeriods { get; }

		public int ElapsedMilliseconds { get; }

		public long GrossUnits { get; }

		public long UpkeepUnits { get; }
	}
}