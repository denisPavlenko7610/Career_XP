using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class TournamentProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<TournamentDefinition> _tournaments;
		private readonly ContentCatalog<QuizQuestionDefinition> _questions;

		public TournamentProjectionQueryService(
			GameState state,
			ContentCatalog<TournamentDefinition> tournaments,
			ContentCatalog<QuizQuestionDefinition> questions)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_tournaments = tournaments ?? throw new ArgumentNullException(nameof(tournaments));
			_questions = questions ?? throw new ArgumentNullException(nameof(questions));
		}

		public TournamentProjection GetProjection()
		{
			List<TournamentDefinition> definitions = new List<TournamentDefinition>(_tournaments.All);
			definitions.Sort((TournamentDefinition left, TournamentDefinition right) => left.Difficulty.CompareTo(right.Difficulty));
			List<TournamentCardProjection> cards = new List<TournamentCardProjection>(definitions.Count);
			long minute = _state.Clock.TotalMinutes;

			foreach (TournamentDefinition definition in definitions)
			{
				long cooldownMinutes = (long)definition.CooldownDays * GameCalendar.MinutesPerDay;
				long cooldownRemainingMinutes = GetCooldownRemainingMinutes(definition.Id, minute, cooldownMinutes);
				bool canPractice = _state.Character.Xp >= definition.RequiredXp;
				TournamentLockReason lockReason = GetLockReason(canPractice, cooldownRemainingMinutes);
				long seed = unchecked((long)(_state.Random.State ^ (ulong)definition.Difficulty));
				IReadOnlyList<QuizQuestionDefinition> questions = TournamentQuestionGenerator.Generate(
					_questions,
					definition.Difficulty,
					seed);
				List<TournamentQuestionProjection> questionProjections = new List<TournamentQuestionProjection>(questions.Count);

				foreach (QuizQuestionDefinition question in questions)
				{
					questionProjections.Add(new TournamentQuestionProjection(question));
				}

				cards.Add(new TournamentCardProjection(
					definition,
					questionProjections,
					lockReason,
					cooldownRemainingMinutes,
					canPractice));
			}

			return new TournamentProjection(cards);
		}

		private long GetCooldownRemainingMinutes(ContentId tournamentId, long minute, long cooldownMinutes)
		{
			if (!_state.Career.TryGetLastTournamentWinMinute(tournamentId, out long lastWinMinute))
			{
				return 0;
			}

			long elapsedMinutes = minute - lastWinMinute;

			if (elapsedMinutes < 0)
			{
				return cooldownMinutes;
			}

			return elapsedMinutes >= cooldownMinutes ? 0 : cooldownMinutes - elapsedMinutes;
		}

		private TournamentLockReason GetLockReason(
			bool canPractice,
			long cooldownRemainingMinutes)
		{
			if (!canPractice)
			{
				return TournamentLockReason.RequiredXp;
			}

			if (cooldownRemainingMinutes > 0)
			{
				return TournamentLockReason.Cooldown;
			}

			return _state.Career.TournamentWins == int.MaxValue
				? TournamentLockReason.WinLimit
				: TournamentLockReason.None;
		}
	}
}