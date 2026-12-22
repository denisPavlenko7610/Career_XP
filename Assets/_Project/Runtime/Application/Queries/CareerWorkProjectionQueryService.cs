using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class CareerWorkProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly ContentCatalog<GigDefinition> _gigs;
		private readonly ContentCatalog<TransportDefinition> _transports;

		public CareerWorkProjectionQueryService(
			GameState state,
			ContentCatalog<CareerRankDefinition> ranks,
			ContentCatalog<GigDefinition> gigs,
			ContentCatalog<TransportDefinition> transports = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_gigs = gigs ?? throw new ArgumentNullException(nameof(gigs));
			_transports = transports;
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
			List<CareerRankProjection> rankProjections = new List<CareerRankProjection>(_ranks.Count);
			CareerRankProjection currentRankProjection = null;
			CareerRankProjection nextRankProjection = null;

			foreach (CareerRankDefinition rank in _ranks.All)
			{
				RequirementNode promotionRequirements = RequirementEvaluator.ForPromotion(rank);
				RequirementResult promotionRequirement = RequirementEvaluator.Evaluate(promotionRequirements, context);
				bool isCurrent = rank.Id == currentRank.Id;
				bool isNext = nextRank != null && rank.Id == nextRank.Id;
				CareerRankProjection rankProjection = new CareerRankProjection(
					rank,
					isCurrent,
					rank.Rank < currentRank.Rank,
					isNext,
					isCurrent || promotionRequirement.IsMet,
					isCurrent ? RequirementFailure.None : promotionRequirement.Reason,
					_state.Character.Xp,
					_state.PcRating,
					_state.Character.Karma,
					_state.Career.TournamentWins,
					IsRequirementMet(promotionRequirements, RequirementKind.MinXp, context),
					IsRequirementMet(promotionRequirements, RequirementKind.MinPcRating, context),
					IsRequirementMet(promotionRequirements, RequirementKind.MinKarma, context),
					IsRequirementMet(promotionRequirements, RequirementKind.TournamentWins, context),
					IsRequirementMet(promotionRequirements, RequirementKind.Course, context));
				rankProjections.Add(rankProjection);

				if (isCurrent)
				{
					currentRankProjection = rankProjection;
				}

				if (isNext)
				{
					nextRankProjection = rankProjection;
				}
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
				int effectiveDurationMinutes = ActionTransportEffectResolver.ResolveDuration(
					_state,
					gig.DurationMinutes,
					gig.RequiresTravel,
					_transports);
				gigProjections.Add(new CareerGigProjection(
					gig,
					currentRank.NameKey,
					requiredRank.NameKey,
					_state.PcRating,
					_state.Character.Energy,
					gigRequirement,
					effectiveDurationMinutes));
			}

			return new CareerWorkProjection(
				currentRankProjection,
				nextRankProjection,
				_state.Character.Xp,
				rankProjections,
				gigProjections);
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

		private static bool IsRequirementMet(
			RequirementNode promotionRequirements,
			RequirementKind kind,
			RequirementContext context)
		{
			foreach (RequirementNode requirement in promotionRequirements.Children)
			{
				if (requirement.Kind == kind)
				{
					return RequirementEvaluator.Evaluate(requirement, context).IsMet;
				}
			}

			return true;
		}
	}
}