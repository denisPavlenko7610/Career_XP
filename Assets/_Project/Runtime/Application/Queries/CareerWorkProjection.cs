using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class CareerWorkProjection
	{
		private readonly IReadOnlyList<CareerRankProjection> _ranks;
		private readonly IReadOnlyList<CareerGigProjection> _gigs;

		internal CareerWorkProjection(
			CareerRankProjection currentRank,
			CareerRankProjection nextRank,
			long currentXp,
			IEnumerable<CareerRankProjection> ranks,
			IEnumerable<CareerGigProjection> gigs)
		{
			CurrentRank = currentRank ?? throw new ArgumentNullException(nameof(currentRank));
			if (currentXp < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentXp), currentXp, "currentXp must not be negative");
			}

			if (ranks == null)
			{
				throw new ArgumentNullException(nameof(ranks));
			}

			if (gigs == null)
			{
				throw new ArgumentNullException(nameof(gigs));
			}

			NextRank = nextRank;
			CurrentXp = currentXp;
			List<CareerRankProjection> rankCopy = new List<CareerRankProjection>(ranks);
			_ranks = rankCopy.AsReadOnly();
			List<CareerGigProjection> copy = new List<CareerGigProjection>(gigs);
			_gigs = copy.AsReadOnly();
		}

		public CareerRankProjection CurrentRank { get; }

		public CareerRankProjection NextRank { get; }

		public long CurrentXp { get; }

		public IReadOnlyList<CareerRankProjection> Ranks
		{
			get { return _ranks; }
		}

		public IReadOnlyList<CareerGigProjection> Gigs
		{
			get { return _gigs; }
		}
	}

	public sealed class CareerRankProjection
	{
		internal CareerRankProjection(
			CareerRankDefinition rank,
			bool isCurrent,
			bool isReached,
			bool isNext,
			bool isAvailable,
			RequirementFailure failure,
			long currentXp,
			int currentPcRating,
			int currentKarma,
			int currentTournamentWins,
			bool xpRequirementMet,
			bool pcRatingRequirementMet,
			bool karmaRequirementMet,
			bool tournamentWinsRequirementMet,
			bool requiredCourseCompleted)
		{
			if (rank == null)
			{
				throw new ArgumentNullException(nameof(rank));
			}

			Id = rank.Id;
			NameKey = rank.NameKey;
			Rank = rank.Rank;
			XpRequired = rank.XpRequired;
			PayMinorPerHour = rank.PayMinorPerHour;
			MinPcRating = rank.MinPcRating;
			RequiredCourseId = rank.RequiredCourseId;
			RequiredCourseNameKey = rank.RequiredCourseId.HasValue
				? rank.RequiredCourseId.Value.Value + ".name"
				: null;
			RequiredCourseCompleted = !rank.RequiredCourseId.HasValue || requiredCourseCompleted;
			MinKarma = rank.MinKarma;
			TournamentWinsRequired = rank.TournamentWinsRequired;
			IsCurrent = isCurrent;
			IsReached = isReached;
			IsNext = isNext;
			IsAvailable = isAvailable;
			Failure = failure;
			CurrentXp = currentXp;
			CurrentPcRating = currentPcRating;
			CurrentKarma = currentKarma;
			CurrentTournamentWins = currentTournamentWins;
			XpRequirementMet = xpRequirementMet;
			PcRatingRequirementMet = pcRatingRequirementMet;
			KarmaRequirementMet = karmaRequirementMet;
			TournamentWinsRequirementMet = tournamentWinsRequirementMet;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Rank { get; }

		public int XpRequired { get; }

		public long PayMinorPerHour { get; }

		public int MinPcRating { get; }

		public ContentId? RequiredCourseId { get; }

		public string RequiredCourseNameKey { get; internal set; }

		public bool RequiredCourseCompleted { get; }

		public int MinKarma { get; }

		public int TournamentWinsRequired { get; }

		public bool IsCurrent { get; }

		public bool IsReached { get; }

		public bool IsNext { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }

		public long CurrentXp { get; }

		public int CurrentPcRating { get; }

		public int CurrentKarma { get; }

		public int CurrentTournamentWins { get; }

		public bool XpRequirementMet { get; }

		public bool PcRatingRequirementMet { get; }

		public bool KarmaRequirementMet { get; }

		public bool TournamentWinsRequirementMet { get; }
	}

	public sealed class CareerGigProjection
	{
		internal CareerGigProjection(
			GigDefinition gig,
			string currentRankNameKey,
			string requiredRankNameKey,
			int currentPcRating,
			int currentEnergy,
			RequirementResult requirement,
			int durationMinutes,
			WorldTopic? topic = null,
			int demandBps = RewardCalculator.NeutralMultiplierBps,
			bool isVacancy = false)
		{
			if (gig == null)
			{
				throw new ArgumentNullException(nameof(gig));
			}

			if (string.IsNullOrWhiteSpace(currentRankNameKey))
			{
				throw new ArgumentException("currentRankNameKey is required", nameof(currentRankNameKey));
			}

			if (string.IsNullOrWhiteSpace(requiredRankNameKey))
			{
				throw new ArgumentException("requiredRankNameKey is required", nameof(requiredRankNameKey));
			}

			Id = gig.Id;
			NameKey = gig.NameKey;
			CurrentRankNameKey = currentRankNameKey;
			DurationMinutes = durationMinutes;
			RewardMinor = gig.RewardMinor;
			RewardXp = gig.RewardXp;
			EnergyCost = gig.EnergyCost;
			RequiredRankId = gig.RequiredRankId;
			RequiredRankNameKey = requiredRankNameKey;
			CurrentPcRating = currentPcRating;
			MinPcRating = gig.MinPcRating;
			CurrentEnergy = currentEnergy;
			RequiredSoftwareId = gig.RequiredSoftwareId;
			RequiredSoftwareNameKey = gig.RequiredSoftwareId.HasValue
				? gig.RequiredSoftwareId.Value.Value + ".name"
				: null;
			IsAvailable = requirement.IsMet;
			Failure = requirement.Reason;
			Topic = topic;
			DemandBps = demandBps;
			IsVacancy = isVacancy;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public string CurrentRankNameKey { get; }

		public int DurationMinutes { get; }

		public long RewardMinor { get; }

		public int RewardXp { get; }

		public int EnergyCost { get; }

		public ContentId RequiredRankId { get; }

		public string RequiredRankNameKey { get; }

		public int CurrentPcRating { get; }

		public int MinPcRating { get; }

		public int CurrentEnergy { get; }

		public ContentId? RequiredSoftwareId { get; }

		public string RequiredSoftwareNameKey { get; internal set; }

		public WorldTopic? Topic { get; }

		public int DemandBps { get; }

		public bool IsVacancy { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }
	}
}