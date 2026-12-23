using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ExperienceTests
	{
		private static CharacterState NewState(long xp = 0)
		{
			return CharacterState.StartNew(new StartingConfig(15000, xp, 0, 80, 85, 480));
		}

		private static CareerRankDefinition NewRank(long payMinorPerHour = 800)
		{
			return new CareerRankDefinition(
				ContentId.Create("test.rank.work"),
				"test.rank.work.name",
				1,
				0,
				payMinorPerHour,
				0,
				null,
				-100,
				0);
		}

		[Test]
		public void AddXp_Rewards_Accumulate()
		{
			CharacterState state = NewState();

			state.AddXp(12);
			state.AddXp(12);

			Assert.AreEqual(24, state.Xp);
		}

		[Test]
		public void AddXp_Zero_KeepsValue()
		{
			CharacterState state = NewState(7);

			Assert.AreEqual(7, state.AddXp(0));
		}

		[Test]
		public void AddXp_NegativeReward_IsRefusedAndXpUnchanged()
		{
			CharacterState state = NewState(50);

			Assert.Throws<ArgumentOutOfRangeException>(() => state.AddXp(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => state.AddXp(long.MinValue));
			Assert.AreEqual(50, state.Xp);
		}

		[Test]
		public void AddXp_NearMaximum_SaturatesInsteadOfOverflowing()
		{
			CharacterState state = NewState(long.MaxValue - 5);

			state.AddXp(5);

			Assert.AreEqual(long.MaxValue, state.Xp);

			state.AddXp(long.MaxValue);

			Assert.AreEqual(long.MaxValue, state.Xp);
		}

		[Test]
		public void Xp_NeutralMultiplier_ReturnsBase()
		{
			Assert.AreEqual(12, RewardCalculator.Xp(12));
		}

		[TestCase(10, 15000, 15)]
		[TestCase(1, 5000, 1)]
		[TestCase(1, 4999, 0)]
		[TestCase(3, 5000, 2)]
		[TestCase(100, 20000, 200)]
		[TestCase(0, 20000, 0)]
		[TestCase(100, 0, 0)]
		public void Xp_Multiplier_RoundsToWholeNumbers(long baseXp, int bps, long expected)
		{
			Assert.AreEqual(expected, RewardCalculator.Xp(baseXp, bps));
		}

		[Test]
		public void Xp_HugeValues_SaturateAtLongMaximum()
		{
			Assert.AreEqual(long.MaxValue, RewardCalculator.Xp(long.MaxValue, 20000));
			Assert.AreEqual(long.MaxValue, RewardCalculator.Xp(long.MaxValue));
			Assert.AreEqual(long.MaxValue, RewardCalculator.Xp(long.MaxValue, int.MaxValue));
		}

		[Test]
		public void Xp_NegativeArguments_AreRefused()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => RewardCalculator.Xp(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => RewardCalculator.Xp(10, -1));
		}

		[Test]
		public void Income_ClassicFactors_KeepSkillAtBaseModifier()
		{
			Money basePay = Money.FromCents(10000);

			Assert.AreEqual(5000, RewardCalculator.Income(basePay, 10000, 5000).Cents);
			Assert.AreEqual(15000, RewardCalculator.Income(basePay, 15000, 10000).Cents);
		}

		[Test]
		public void Income_MaximumFactors_StayWithinGddMaximum()
		{
			Money basePay = Money.FromCents(10000);

			Assert.AreEqual(19500, RewardCalculator.Income(basePay, 15000, 13000, 10000).Cents);
		}

		[Test]
		public void Income_TotalMultiplier_IsCappedAtTwo()
		{
			Money basePay = Money.FromCents(10000);

			Assert.AreEqual(20000, RewardCalculator.Income(basePay, 20000, 13000, 10000).Cents);
		}

		[Test]
		public void Income_RoundsHalfCentAwayFromZero()
		{
			Money basePay = Money.FromCents(1);

			Assert.AreEqual(2, RewardCalculator.Income(basePay, 15000, 10000, 10000).Cents);
		}

		[Test]
		public void Income_NegativeModifier_IsRefused()
		{
			Money basePay = Money.FromCents(1);

			Assert.Throws<ArgumentOutOfRangeException>(() => RewardCalculator.Income(basePay, -1, 10000, 10000));
			Assert.Throws<ArgumentOutOfRangeException>(() => RewardCalculator.Income(basePay, 10000, -1, 10000));
			Assert.Throws<ArgumentOutOfRangeException>(() => RewardCalculator.Income(basePay, 10000, 10000, -1));
		}

		[Test]
		public void Income_Overflow_IsRefused()
		{
			Money basePay = Money.FromCents(long.MaxValue);

			Assert.Throws<OverflowException>(() => RewardCalculator.Income(basePay, 15000, 10000));
		}

		[Test]
		public void RankWorkIncome_NullRank_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => RewardCalculator.RankWorkIncome(null, GameCalendar.MinutesPerHour, StartingConfig.DefaultPcRating));

			Assert.AreEqual("rank", exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(-60)]
		[TestCase(30)]
		public void RankWorkIncome_InvalidDuration_ThrowsArgumentOutOfRangeException(int durationMinutes)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => RewardCalculator.RankWorkIncome(NewRank(), durationMinutes, StartingConfig.DefaultPcRating));

			Assert.AreEqual("durationMinutes", exception.ParamName);
		}

		[Test]
		public void RankWorkIncome_TwoHoursAtDefaultPcRating_ReturnsTwoHourlyPayments()
		{
			Money income = RewardCalculator.RankWorkIncome(
				NewRank(),
				GameCalendar.MinutesPerHour * 2,
				StartingConfig.DefaultPcRating);

			Assert.AreEqual(1600, income.Cents);
		}

		[Test]
		public void RankWorkIncome_OneHourAtMaximumPcRating_AppliesEquipmentMultiplier()
		{
			Money income = RewardCalculator.RankWorkIncome(
				NewRank(),
				GameCalendar.MinutesPerHour,
				StartingConfig.MaximumPcRating);

			Assert.AreEqual(1200, income.Cents);
		}

		[Test]
		public void Xp_CalculatedReward_CanBeAppliedToState()
		{
			CharacterState state = NewState();

			state.AddXp(RewardCalculator.Xp(10, 15000));

			Assert.AreEqual(15, state.Xp);
		}
	}
}
