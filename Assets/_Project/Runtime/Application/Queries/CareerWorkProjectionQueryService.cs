using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class CareerWorkProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly ContentCatalog<GigDefinition> _gigs;

		public CareerWorkProjectionQueryService(
			GameState state,
			ContentCatalog<CareerRankDefinition> ranks,
			ContentCatalog<GigDefinition> gigs)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_gigs = gigs ?? throw new ArgumentNullException(nameof(gigs));
		}

		public CareerWorkProjection GetProjection()
		{
			CareerRankDefinition currentRank = _ranks.Get(_state.Career.CurrentRankId);
			CareerRankDefinition nextRank = FindRank(currentRank.Rank + 1);
			RequirementContext context = new RequirementContext(
				_state.Character,
				_ranks,
				currentRank.Id,
				_state.Career.CompletedCourseIds,
				_state.Software != null ? _state.Software.OwnedSoftwareIds : new ContentId[0],
				_state.PcRating,
				_state.Career.TournamentWins);
			CareerRankProjection currentRankProjection = new CareerRankProjection(currentRank, true, RequirementFailure.None);
			CareerRankProjection nextRankProjection = null;

			if (nextRank != null)
			{
				RequirementResult promotionRequirement = RequirementEvaluator.Evaluate(
					RequirementEvaluator.ForPromotion(nextRank),
					context);
				nextRankProjection = new CareerRankProjection(nextRank, promotionRequirement.IsMet, promotionRequirement.Reason);
			}

			List<CareerGigProjection> gigProjections = new List<CareerGigProjection>(_gigs.Count);

			foreach (GigDefinition gig in _gigs.All)
			{
				RequirementResult gigRequirement = RequirementEvaluator.Evaluate(RequirementEvaluator.ForGig(gig), context);

				if (gigRequirement.IsMet && _state.Character.Energy < gig.EnergyCost)
				{
					gigRequirement = RequirementResult.Fail(RequirementFailure.EnergyTooLow, gig.Id);
				}

				CareerRankDefinition requiredRank = _ranks.Get(gig.RequiredRankId);
				gigProjections.Add(new CareerGigProjection(gig, requiredRank.NameKey, gigRequirement));
			}

			return new CareerWorkProjection(currentRankProjection, nextRankProjection, _state.Character.Xp, gigProjections);
		}

		private CareerRankDefinition FindRank(int rankNumber)
		{
			foreach (CareerRankDefinition rank in _ranks.All)
			{
				if (rank.Rank == rankNumber)
				{
					return rank;
				}
			}

			return null;
		}
	}
}