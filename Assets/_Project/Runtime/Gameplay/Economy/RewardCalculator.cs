using System;

namespace CareerXP
{
	public static class RewardCalculator
	{
		public const int NeutralMultiplierBps = 10000;
		public const int MaximumIncomeMultiplierBps = 20000;

		public static Money Income(Money basePay, int equipmentModifierBps, int conditionEfficiencyBps)
		{
			return Income(basePay, equipmentModifierBps, NeutralMultiplierBps, conditionEfficiencyBps);
		}

		public static Money Income(Money basePay, int equipmentModifierBps, int skillModifierBps, int conditionEfficiencyBps)
		{
			if (equipmentModifierBps < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(equipmentModifierBps), equipmentModifierBps, "equipmentModifierBps must not be negative");
			}

			if (skillModifierBps < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(skillModifierBps), skillModifierBps, "skillModifierBps must not be negative");
			}

			if (conditionEfficiencyBps < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(conditionEfficiencyBps), conditionEfficiencyBps, "conditionEfficiencyBps must not be negative");
			}

			decimal totalMultiplier = (decimal)equipmentModifierBps / NeutralMultiplierBps;
			totalMultiplier *= (decimal)skillModifierBps / NeutralMultiplierBps;
			totalMultiplier *= (decimal)conditionEfficiencyBps / NeutralMultiplierBps;

			decimal maximumMultiplier = (decimal)MaximumIncomeMultiplierBps / NeutralMultiplierBps;

			if (totalMultiplier > maximumMultiplier)
			{
				totalMultiplier = maximumMultiplier;
			}

			decimal roundedCents = Math.Round((decimal)basePay.Cents * totalMultiplier, 0, MidpointRounding.AwayFromZero);

			if (roundedCents > long.MaxValue)
			{
				throw new OverflowException("income would exceed the maximum money amount");
			}

			return Money.FromCents((long)roundedCents);
		}

		public static long Xp(long baseXp, int multiplierBps = NeutralMultiplierBps)
		{
			if (baseXp < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(baseXp), baseXp, "baseXp must not be negative");
			}

			if (multiplierBps < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(multiplierBps), multiplierBps, "multiplierBps must not be negative");
			}

			decimal scaled = (decimal)baseXp * multiplierBps / NeutralMultiplierBps;
			decimal rounded = Math.Round(scaled, 0, MidpointRounding.AwayFromZero);

			if (rounded >= long.MaxValue)
			{
				return long.MaxValue;
			}

			return (long)rounded;
		}
	}
}
