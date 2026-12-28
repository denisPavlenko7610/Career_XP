using System;

namespace CareerXP
{
	public readonly struct WorldChoiceOutcome
	{
		private WorldChoiceOutcome(long moneyMinor, long xp, int energy, int karma)
		{
			MoneyMinor = moneyMinor;
			Xp = xp;
			Energy = energy;
			Karma = karma;
		}

		public long MoneyMinor { get; }

		public long Xp { get; }

		public int Energy { get; }

		public int Karma { get; }

		public static WorldChoiceOutcome Create(WorldChoiceOption option, CareerRankDefinition rank)
		{
			if (rank == null)
			{
				throw new ArgumentNullException(nameof(rank));
			}

			return new WorldChoiceOutcome(
				checked(option.MoneyHours * rank.PayMinorPerHour),
				RewardCalculator.Xp(option.XpHours * (long)WorldMarket.GetXpPerHour(rank)),
				option.Energy,
				option.Karma);
		}

		public RequirementFailure Check(CharacterState character)
		{
			if (character == null)
			{
				throw new ArgumentNullException(nameof(character));
			}

			if (character.MoneyMinor + Math.Min(0L, MoneyMinor) < 0)
			{
				return RequirementFailure.NotEnoughMoney;
			}

			return character.CanApplyEnergy(Energy) ? RequirementFailure.None : RequirementFailure.EnergyTooLow;
		}
	}
}
