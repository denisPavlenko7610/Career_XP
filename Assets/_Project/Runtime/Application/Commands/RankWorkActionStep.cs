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

			Money income = RewardCalculator.RankWorkIncome(rank, action.DurationMinutes, state.PcRating);

			if (!state.Character.Wallet.TryDeposit(income))
			{
				throw new OverflowException("work reward would exceed the maximum money amount");
			}
		}
	}
}