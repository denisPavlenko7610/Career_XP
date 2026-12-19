using System;
using System.Globalization;

namespace CareerXP
{
	internal static class ActionOutcomeCalculator
	{
		public static GameStateSnapshot Calculate(
			GameStateSnapshot before,
			ActionDefinition action,
			NeedsConfig needs,
			GameCalendar calendar,
			PcEquipmentSnapshot equipment = null,
			long additionalRefundMinor = 0)
		{
			CharacterSnapshot initial = before.Character;
			CharacterState character = CharacterState.StartNew(new StartingConfig(
				initial.Money.Cents,
				initial.Xp,
				initial.Karma,
				initial.Satiety,
				initial.Energy,
				0));
			character.Restore(initial);

			if (!character.Wallet.TrySpend(Money.FromCents(action.CostMinor)))
			{
				throw new System.InvalidOperationException("action cost could not be reserved");
			}

			if (action.DurationMinutes > long.MaxValue - before.Minute)
			{
				throw new System.ArgumentOutOfRangeException("minutes", action.DurationMinutes, "the clock would overflow");
			}

			long minuteAfter = before.Minute + action.DurationMinutes;
			FinancialJournal financialJournal = new FinancialJournal(before.FinancialJournal);
			BankAccountSnapshot bank = PeriodScheduler.Process(
				calendar,
				before.Minute,
				minuteAfter,
				before.Bank,
				(closedMonth, minute, interest) => financialJournal.Record(new FinancialTransactionSnapshot(
					"bank.interest." + closedMonth.ToString(CultureInfo.InvariantCulture),
					FinancialTransactionType.Interest,
					"finance.journal.source.interest",
					minute,
					interest.Cents,
					0,
					interest.Cents)));
			character.DecaySatiety(action.DurationMinutes, needs.SatietyLossPerHour);
			character.AddSatiety(action.SatietyDelta);

			if (!character.TryApplyEnergy(action.EnergyDelta))
			{
				throw new System.InvalidOperationException("action energy requirement was not met");
			}

			character.AddXp(RewardCalculator.Xp(action.RewardXp));
			character.AddKarma(action.Effects.KarmaDelta);
			Money reward = RewardCalculator.Income(
				Money.FromCents(action.Effects.RewardMinor),
				RewardCalculator.NeutralMultiplierBps,
				RewardCalculator.NeutralMultiplierBps);

			if (!character.Wallet.TryDeposit(reward))
			{
				throw new System.OverflowException("action reward would exceed the maximum money amount");
			}

			if (additionalRefundMinor > 0 && !character.Wallet.TryDeposit(Money.FromCents(additionalRefundMinor)))
			{
				throw new System.OverflowException("action replacement refund would exceed the maximum money amount");
			}

			int pcRating = action.Effects.TargetPcRating ?? before.PcRating;

			return new GameStateSnapshot(
				character.Capture(),
				minuteAfter,
				before.RandomState,
				pcRating,
				before.Career,
				equipment ?? before.Equipment,
				before.Software,
				before.Courses,
				bank,
				financialJournal.Capture());
		}
	}
}