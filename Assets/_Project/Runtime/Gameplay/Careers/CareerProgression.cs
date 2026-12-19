using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class CareerProgression
	{
		private readonly HashSet<ContentId> _completedCourseIds = new HashSet<ContentId>();
		private readonly Dictionary<ContentId, long> _lastTournamentWinMinutes = new Dictionary<ContentId, long>();
		private readonly HashSet<string> _tournamentRewardOperationIds = new HashSet<string>(StringComparer.Ordinal);

		public CareerProgression()
			: this(CareerProgressionSnapshot.Starting)
		{
		}

		public CareerProgression(CareerProgressionSnapshot snapshot)
		{
			Restore(snapshot);
		}

		public ContentId CurrentRankId { get; private set; }

		public IReadOnlyCollection<ContentId> CompletedCourseIds
		{
			get { return new List<ContentId>(_completedCourseIds).AsReadOnly(); }
		}

		public int TournamentWins { get; private set; }

		public bool HasAwardedTournamentOperation(Guid operationId)
		{
			return operationId != Guid.Empty && _tournamentRewardOperationIds.Contains(operationId.ToString("N"));
		}

		public bool RecordCourseCompletion(ContentId courseId)
		{
			if (!courseId.IsValid)
			{
				throw new ArgumentException("courseId must be valid", nameof(courseId));
			}

			return _completedCourseIds.Add(courseId);
		}

		public void RecordTournamentWin()
		{
			if (TournamentWins == int.MaxValue)
			{
				throw new InvalidOperationException("Tournament wins cannot exceed Int32.MaxValue");
			}

			TournamentWins++;
		}

		public void RecordTournamentWin(ContentId tournamentId, long minute)
		{
			if (!tournamentId.IsValid)
			{
				throw new ArgumentException("tournamentId must be valid", nameof(tournamentId));
			}

			if (minute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minute), minute, "minute must not be negative");
			}

			RecordTournamentWin();
			_lastTournamentWinMinutes[tournamentId] = minute;
		}

		public void RecordTournamentWin(ContentId tournamentId, long minute, Guid operationId)
		{
			if (operationId == Guid.Empty)
			{
				throw new ArgumentException("operationId must not be empty", nameof(operationId));
			}

			string operationKey = operationId.ToString("N");

			if (_tournamentRewardOperationIds.Contains(operationKey))
			{
				throw new InvalidOperationException("The tournament operation has already been awarded");
			}

			RecordTournamentWin(tournamentId, minute);
			_tournamentRewardOperationIds.Add(operationKey);
		}

		public bool TryGetLastTournamentWinMinute(ContentId tournamentId, out long minute)
		{
			if (!tournamentId.IsValid)
			{
				minute = 0;

				return false;
			}

			return _lastTournamentWinMinutes.TryGetValue(tournamentId, out minute);
		}

		public bool TryPromote(CareerRankDefinition currentRank, CareerRankDefinition nextRank)
		{
			if (currentRank == null)
			{
				throw new ArgumentNullException(nameof(currentRank));
			}

			if (nextRank == null)
			{
				throw new ArgumentNullException(nameof(nextRank));
			}

			if (CurrentRankId != currentRank.Id || (long)nextRank.Rank != (long)currentRank.Rank + 1)
			{
				return false;
			}

			CurrentRankId = nextRank.Id;

			return true;
		}

		public CareerProgressionSnapshot Capture()
		{
			List<TournamentCooldownSnapshot> cooldowns = new List<TournamentCooldownSnapshot>(_lastTournamentWinMinutes.Count);

			foreach (KeyValuePair<ContentId, long> entry in _lastTournamentWinMinutes)
			{
				cooldowns.Add(new TournamentCooldownSnapshot(entry.Key, entry.Value));
			}

			return new CareerProgressionSnapshot(
				CurrentRankId,
				_completedCourseIds,
				TournamentWins,
				cooldowns,
				_tournamentRewardOperationIds);
		}

		public void Restore(CareerProgressionSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			CurrentRankId = snapshot.CurrentRankId;
			TournamentWins = snapshot.TournamentWins;
			_completedCourseIds.Clear();
			_lastTournamentWinMinutes.Clear();
			_tournamentRewardOperationIds.Clear();

			foreach (ContentId courseId in snapshot.CompletedCourseIds)
			{
				_completedCourseIds.Add(courseId);
			}

			foreach (TournamentCooldownSnapshot cooldown in snapshot.TournamentCooldowns)
			{
				_lastTournamentWinMinutes.Add(cooldown.TournamentId, cooldown.LastWinMinute);
			}

			foreach (string operationId in snapshot.TournamentRewardOperationIds)
			{
				_tournamentRewardOperationIds.Add(operationId);
			}
		}
	}
}