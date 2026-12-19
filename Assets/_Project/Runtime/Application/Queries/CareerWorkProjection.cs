using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class CareerWorkProjection
	{
		private readonly IReadOnlyList<CareerGigProjection> _gigs;

		internal CareerWorkProjection(
			CareerRankProjection currentRank,
			CareerRankProjection nextRank,
			long currentXp,
			IEnumerable<CareerGigProjection> gigs)
		{
			CurrentRank = currentRank ?? throw new ArgumentNullException(nameof(currentRank));
			if (currentXp < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentXp), currentXp, "currentXp must not be negative");
			}

			if (gigs == null)
			{
				throw new ArgumentNullException(nameof(gigs));
			}

			NextRank = nextRank;
			CurrentXp = currentXp;
			List<CareerGigProjection> copy = new List<CareerGigProjection>(gigs);
			_gigs = copy.AsReadOnly();
		}

		public CareerRankProjection CurrentRank { get; }

		public CareerRankProjection NextRank { get; }

		public long CurrentXp { get; }

		public IReadOnlyList<CareerGigProjection> Gigs
		{
			get { return _gigs; }
		}
	}

	public sealed class CareerRankProjection
	{
		internal CareerRankProjection(CareerRankDefinition rank, bool isAvailable, RequirementFailure failure)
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
			MinKarma = rank.MinKarma;
			TournamentWinsRequired = rank.TournamentWinsRequired;
			IsAvailable = isAvailable;
			Failure = failure;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Rank { get; }

		public int XpRequired { get; }

		public long PayMinorPerHour { get; }

		public int MinPcRating { get; }

		public ContentId? RequiredCourseId { get; }

		public string RequiredCourseNameKey { get; }

		public int MinKarma { get; }

		public int TournamentWinsRequired { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }
	}

	public sealed class CareerGigProjection
	{
		internal CareerGigProjection(GigDefinition gig, string requiredRankNameKey, RequirementResult requirement)
		{
			if (gig == null)
			{
				throw new ArgumentNullException(nameof(gig));
			}

			if (string.IsNullOrWhiteSpace(requiredRankNameKey))
			{
				throw new ArgumentException("requiredRankNameKey is required", nameof(requiredRankNameKey));
			}

			Id = gig.Id;
			NameKey = gig.NameKey;
			DurationMinutes = gig.DurationMinutes;
			RewardMinor = gig.RewardMinor;
			RewardXp = gig.RewardXp;
			EnergyCost = gig.EnergyCost;
			RequiredRankId = gig.RequiredRankId;
			RequiredRankNameKey = requiredRankNameKey;
			MinPcRating = gig.MinPcRating;
			RequiredSoftwareId = gig.RequiredSoftwareId;
			RequiredSoftwareNameKey = gig.RequiredSoftwareId.HasValue
				? gig.RequiredSoftwareId.Value.Value + ".name"
				: null;
			IsAvailable = requirement.IsMet;
			Failure = requirement.Reason;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int DurationMinutes { get; }

		public long RewardMinor { get; }

		public int RewardXp { get; }

		public int EnergyCost { get; }

		public ContentId RequiredRankId { get; }

		public string RequiredRankNameKey { get; }

		public int MinPcRating { get; }

		public ContentId? RequiredSoftwareId { get; }

		public string RequiredSoftwareNameKey { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }
	}
}