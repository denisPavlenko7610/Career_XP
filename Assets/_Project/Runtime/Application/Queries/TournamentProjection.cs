using System;
using System.Collections.Generic;

namespace CareerXP
{
	public enum TournamentLockReason
	{
		None,
		RequiredXp,
		Cooldown,
		WinLimit
	}

	public sealed class TournamentProjection
	{
		private readonly IReadOnlyList<TournamentCardProjection> _tournaments;

		internal TournamentProjection(IEnumerable<TournamentCardProjection> tournaments)
		{
			if (tournaments == null)
			{
				throw new ArgumentNullException(nameof(tournaments));
			}

			List<TournamentCardProjection> copy = new List<TournamentCardProjection>(tournaments);
			_tournaments = copy.AsReadOnly();
		}

		public IReadOnlyList<TournamentCardProjection> Tournaments
		{
			get { return _tournaments; }
		}
	}

	public sealed class TournamentCardProjection
	{
		private readonly IReadOnlyList<TournamentQuestionProjection> _questions;

		internal TournamentCardProjection(
			TournamentDefinition definition,
			IEnumerable<TournamentQuestionProjection> questions,
			TournamentLockReason lockReason,
			long cooldownRemainingMinutes,
			bool canPractice)
		{
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			if (questions == null)
			{
				throw new ArgumentNullException(nameof(questions));
			}

			if (cooldownRemainingMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(cooldownRemainingMinutes), cooldownRemainingMinutes, "cooldownRemainingMinutes must not be negative");
			}

			Id = definition.Id;
			NameKey = definition.NameKey;
			Difficulty = definition.Difficulty;
			RequiredXp = definition.RequiredXp;
			RewardMinor = definition.RewardMinor;
			RewardXp = definition.RewardXp;
			QuestionCount = definition.QuestionCount;
			PassCount = definition.PassCount;
			CooldownDays = definition.CooldownDays;
			LockReason = lockReason;
			CooldownRemainingMinutes = cooldownRemainingMinutes;
			CanPractice = canPractice;
			List<TournamentQuestionProjection> copy = new List<TournamentQuestionProjection>(questions);
			_questions = copy.AsReadOnly();
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Difficulty { get; }

		public long RequiredXp { get; }

		public long RewardMinor { get; }

		public int RewardXp { get; }

		public int QuestionCount { get; }

		public int PassCount { get; }

		public int CooldownDays { get; }

		public TournamentLockReason LockReason { get; }

		public long CooldownRemainingMinutes { get; }

		public bool CanPlayForReward
		{
			get { return LockReason == TournamentLockReason.None; }
		}

		public bool CanPractice { get; }

		public IReadOnlyList<TournamentQuestionProjection> Questions
		{
			get { return _questions; }
		}
	}

	public sealed class TournamentQuestionProjection
	{
		private readonly IReadOnlyList<ContentId> _optionKeys;

		internal TournamentQuestionProjection(QuizQuestionDefinition question)
		{
			if (question == null)
			{
				throw new ArgumentNullException(nameof(question));
			}

			QuestionId = question.Id;
			QuestionKey = question.QuestionKey;
			List<ContentId> options = new List<ContentId>
			{
				question.OptionAKey,
				question.OptionBKey,
				question.OptionCKey
			};
			_optionKeys = options.AsReadOnly();
		}

		public ContentId QuestionId { get; }

		public ContentId QuestionKey { get; }

		public IReadOnlyList<ContentId> OptionKeys
		{
			get { return _optionKeys; }
		}
	}
}