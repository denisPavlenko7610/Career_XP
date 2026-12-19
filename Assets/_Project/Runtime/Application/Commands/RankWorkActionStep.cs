using System;

namespace CareerXP
{
	public sealed class RankWorkActionStep : IActionStep
	{
		private const string RankWorkHandlerId = "rank_work";

		private readonly ContentCatalog<CareerRankDefinition> _ranks;

		public RankWorkActionStep(ContentCatalog<CareerRankDefinition> ranks)
		{
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
		}

		public void Apply(GameState state, ActionDefinition action)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}

			if (action == null)
			{
				throw new ArgumentNullException(nameof(action));
			}

			if (action.HandlerId != RankWorkHandlerId)
			{
				return;
			}

			if (!_ranks.TryGet(state.Career.CurrentRankId, out CareerRankDefinition rank))
			{
				throw new InvalidOperationException("The active career rank is missing from the catalog");
			}

			if (action.DurationMinutes % GameCalendar.MinutesPerHour != 0)
			{
				throw new InvalidOperationException("Rank work duration must use whole hours");
			}

			int hours = action.DurationMinutes / GameCalendar.MinutesPerHour;
			long basePayMinor = checked(rank.PayMinorPerHour * hours);
			Money income = RewardCalculator.Income(
				Money.FromCents(basePayMinor),
				PcRatingCalculator.EquipmentMultiplierBps(state.PcRating),
				RewardCalculator.NeutralMultiplierBps,
				RewardCalculator.NeutralMultiplierBps);

			if (!state.Character.Wallet.TryDeposit(income))
			{
				throw new OverflowException("work reward would exceed the maximum money amount");
			}
		}
	}
}