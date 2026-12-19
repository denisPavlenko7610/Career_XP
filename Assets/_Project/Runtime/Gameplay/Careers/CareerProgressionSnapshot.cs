using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public readonly struct TournamentCooldownSnapshot
	{
		public TournamentCooldownSnapshot(ContentId tournamentId, long lastWinMinute)
		{
			if (!tournamentId.IsValid)
			{
				throw new ArgumentException("tournamentId must be valid", nameof(tournamentId));
			}

			if (lastWinMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(lastWinMinute), lastWinMinute, "lastWinMinute must not be negative");
			}

			TournamentId = tournamentId;
			LastWinMinute = lastWinMinute;
		}

		public ContentId TournamentId { get; }

		public long LastWinMinute { get; }
	}

	public sealed class CareerProgressionSnapshot
	{
		private readonly ReadOnlyCollection<ContentId> _completedCourseIds;
		private readonly ReadOnlyCollection<TournamentCooldownSnapshot> _tournamentCooldowns;
		private readonly ReadOnlyCollection<string> _tournamentRewardOperationIds;

		public CareerProgressionSnapshot(
			ContentId currentRankId,
			IEnumerable<ContentId> completedCourseIds,
			int tournamentWins,
			IEnumerable<TournamentCooldownSnapshot> tournamentCooldowns = null,
			IEnumerable<string> tournamentRewardOperationIds = null)
		{
			if (!currentRankId.IsValid)
			{
				throw new ArgumentException("currentRankId must be valid", nameof(currentRankId));
			}

			if (tournamentWins < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tournamentWins), tournamentWins, "tournamentWins must not be negative");
			}

			List<ContentId> items = new List<ContentId>();
			HashSet<ContentId> unique = new HashSet<ContentId>();

			foreach (ContentId courseId in completedCourseIds ?? new ContentId[0])
			{
				if (!courseId.IsValid || !unique.Add(courseId))
				{
					throw new ArgumentException("completedCourseIds must contain unique valid ids", nameof(completedCourseIds));
				}

				items.Add(courseId);
			}

			items.Sort();
			List<TournamentCooldownSnapshot> cooldowns = new List<TournamentCooldownSnapshot>();
			HashSet<ContentId> uniqueTournamentIds = new HashSet<ContentId>();

			foreach (TournamentCooldownSnapshot cooldown in tournamentCooldowns ?? new TournamentCooldownSnapshot[0])
			{
				if (!cooldown.TournamentId.IsValid || cooldown.LastWinMinute < 0 || !uniqueTournamentIds.Add(cooldown.TournamentId))
				{
					throw new ArgumentException("tournamentCooldowns must contain unique valid ids and non-negative minutes", nameof(tournamentCooldowns));
				}

				cooldowns.Add(cooldown);
			}

			cooldowns.Sort((left, right) => left.TournamentId.CompareTo(right.TournamentId));
			List<string> operationIds = new List<string>();
			HashSet<string> uniqueOperationIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string operationId in tournamentRewardOperationIds ?? new string[0])
			{
				if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 128 || !uniqueOperationIds.Add(operationId))
				{
					throw new ArgumentException(
						"tournamentRewardOperationIds must contain unique non-empty ids no longer than 128 characters",
						nameof(tournamentRewardOperationIds));
				}

				operationIds.Add(operationId);
			}

			operationIds.Sort(StringComparer.Ordinal);

			CurrentRankId = currentRankId;
			TournamentWins = tournamentWins;
			_completedCourseIds = items.AsReadOnly();
			_tournamentCooldowns = cooldowns.AsReadOnly();
			_tournamentRewardOperationIds = operationIds.AsReadOnly();
		}

		public static CareerProgressionSnapshot Starting
		{
			get { return new CareerProgressionSnapshot(ContentId.Create("classic.rank.01"), new ContentId[0], 0); }
		}

		public ContentId CurrentRankId { get; }

		public IReadOnlyList<ContentId> CompletedCourseIds
		{
			get { return _completedCourseIds; }
		}

		public int TournamentWins { get; }

		public IReadOnlyList<TournamentCooldownSnapshot> TournamentCooldowns
		{
			get { return _tournamentCooldowns; }
		}

		public IReadOnlyList<string> TournamentRewardOperationIds
		{
			get { return _tournamentRewardOperationIds; }
		}
	}
}