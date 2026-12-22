using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class AdRewardCommandHandler
	{
		public const int EnergyReward = 25;
		public const int EnergyOfferThreshold = 30;
		public const string ShiftBonusSourceKey = "ads.journal.shift-bonus";

		private const string StartingRankId = "classic.rank.01";

		private readonly GameState _state;
		private readonly ContentCatalog<GigDefinition> _gigs;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;

		public AdRewardCommandHandler(
			GameState state,
			ContentCatalog<GigDefinition> gigs,
			ContentCatalog<CareerRankDefinition> ranks)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_gigs = gigs ?? throw new ArgumentNullException(nameof(gigs));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
		}

		public bool HasFirstUpgrade
		{
			get
			{
				return _state.Career.CurrentRankId.Value != StartingRankId
					|| _state.Software != null && _state.Software.OwnedSoftwareIds.Count > 0
					|| _state.Courses != null && _state.Courses.Capture().OwnedCourseIds.Count > 0;
			}
		}

		public bool CanOfferEnergy(long utcDay)
		{
			return HasFirstUpgrade
				&& _state.Character.Energy < EnergyOfferThreshold
				&& _state.AdRewards.CanClaim(utcDay);
		}

		public long GetShiftBonus(Guid shiftOperationId, long utcDay)
		{
			if (!HasFirstUpgrade || !_state.AdRewards.CanClaim(utcDay) || _state.AdRewards.HasClaimed(shiftOperationId))
			{
				return 0;
			}

			long payout = 0;
			string operationId = shiftOperationId.ToString("N");

			foreach (FinancialTransactionSnapshot entry in _state.FinancialJournal.Capture().Entries)
			{
				if (entry.OperationId == operationId && entry.Type == FinancialTransactionType.Income)
				{
					payout = entry.WalletDeltaCents;
				}
			}

			return Math.Min(payout / 2, BestHourlyRate());
		}

		public bool TryGrantEnergy(Guid claimId, long utcDay)
		{
			if (claimId == Guid.Empty || _state.AdRewards.HasClaimed(claimId) || !CanOfferEnergy(utcDay))
			{
				return false;
			}

			_state.Character.TryApplyEnergy(EnergyReward);
			_state.AdRewards.Record(claimId, utcDay);

			return true;
		}

		public bool TryGrantShiftBonus(Guid shiftOperationId, long utcDay)
		{
			long bonus = GetShiftBonus(shiftOperationId, utcDay);

			if (shiftOperationId == Guid.Empty || bonus <= 0 || !_state.Character.Wallet.TryDeposit(Money.FromCents(bonus)))
			{
				return false;
			}

			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				"ad-" + shiftOperationId.ToString("N"),
				FinancialTransactionType.Income,
				ShiftBonusSourceKey,
				_state.Clock.TotalMinutes,
				bonus,
				bonus,
				0));
			_state.AdRewards.Record(shiftOperationId, utcDay);

			return true;
		}

		private long BestHourlyRate()
		{
			RequirementContext context = new RequirementContext(
				_state.Character,
				_ranks,
				_state.Career.CurrentRankId,
				_state.Career.CompletedCourseIds,
				_state.Software != null ? _state.Software.OwnedSoftwareIds : new ContentId[0],
				_state.PcRating,
				_state.Career.TournamentWins);
			long best = 0;

			foreach (GigDefinition gig in _gigs.All)
			{
				if (gig.DurationMinutes > 0 && RequirementEvaluator.Evaluate(RequirementEvaluator.ForGig(gig), context).IsMet)
				{
					best = Math.Max(best, gig.RewardMinor * GameCalendar.MinutesPerHour / gig.DurationMinutes);
				}
			}

			return best;
		}
	}
}
