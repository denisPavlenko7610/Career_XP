using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class RequirementContext
	{
		private readonly HashSet<ContentId> _courses;
		private readonly HashSet<ContentId> _software;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;

		public RequirementContext(
			CharacterState character,
			ContentCatalog<CareerRankDefinition> ranks,
			ContentId currentRankId,
			IEnumerable<ContentId> completedCourses,
			IEnumerable<ContentId> ownedSoftware,
			int pcRating,
			int tournamentWins)
		{
			Character = character ?? throw new ArgumentNullException(nameof(character));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));

			if (!ranks.Contains(currentRankId))
			{
				throw new ArgumentException("Unknown current rank " + currentRankId.Value, nameof(currentRankId));
			}

			if (pcRating < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating must not be negative");
			}

			if (tournamentWins < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tournamentWins), tournamentWins, "tournamentWins must not be negative");
			}

			CurrentRankId = currentRankId;
			PcRating = pcRating;
			TournamentWins = tournamentWins;
			_courses = new HashSet<ContentId>(completedCourses ?? new ContentId[0]);
			_software = new HashSet<ContentId>(ownedSoftware ?? new ContentId[0]);
		}

		public CharacterState Character { get; }

		public ContentId CurrentRankId { get; }

		public int PcRating { get; }

		public int TournamentWins { get; }

		public bool HasCourse(ContentId id)
		{
			return _courses.Contains(id);
		}

		public bool HasSoftware(ContentId id)
		{
			return _software.Contains(id);
		}

		public bool HasReachedRank(ContentId required)
		{
			if (!_ranks.TryGet(required, out CareerRankDefinition requiredRank))
			{
				return false;
			}

			return _ranks.Get(CurrentRankId).Rank >= requiredRank.Rank;
		}
	}
}
