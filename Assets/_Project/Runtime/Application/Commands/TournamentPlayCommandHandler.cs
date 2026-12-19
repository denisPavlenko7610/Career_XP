using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class TournamentPlayCommandHandler
	{
		private readonly GameState _state;
		private readonly ContentCatalog<TournamentDefinition> _tournaments;
		private readonly ContentCatalog<QuizQuestionDefinition> _questions;
		private readonly Dictionary<Guid, TournamentPlayResult> _results = new Dictionary<Guid, TournamentPlayResult>();

		public TournamentPlayCommandHandler(
			GameState state,
			ContentCatalog<TournamentDefinition> tournaments,
			ContentCatalog<QuizQuestionDefinition> questions)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_tournaments = tournaments ?? throw new ArgumentNullException(nameof(tournaments));
			_questions = questions ?? throw new ArgumentNullException(nameof(questions));
		}

		public bool IsBusy { get; private set; }

		internal GameState State
		{
			get { return _state; }
		}

		public TournamentPlayResult Handle(TournamentPlayCommand command)
		{
			if (IsBusy)
			{
				return Refuse(command.TournamentId, CommandStatus.Busy, RequirementFailure.None);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(command.TournamentId, CommandStatus.InvalidOperation, RequirementFailure.None);
			}

			if (_results.TryGetValue(command.OperationId, out TournamentPlayResult previous))
			{
				return previous.AsReplay();
			}

			IsBusy = true;

			try
			{
				TournamentPlayResult result = Process(command);
				_results.Add(command.OperationId, result);

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private TournamentPlayResult Process(TournamentPlayCommand command)
		{
			if (!_tournaments.TryGet(command.TournamentId, out TournamentDefinition tournament))
			{
				return Refuse(command.TournamentId, CommandStatus.UnknownTournament, RequirementFailure.None);
			}

			if (_state.Career.HasAwardedTournamentOperation(command.OperationId)
				|| _state.FinancialJournal.ContainsOperationId(command.OperationId))
			{
				return new TournamentPlayResult(
					tournament.Id,
					CommandResult.Success(_state.Clock.TotalMinutes).AsReplay(),
					0,
					0,
					false);
			}

			if (_state.Character.Xp < tournament.RequiredXp)
			{
				return Refuse(tournament.Id, CommandStatus.RequirementNotMet, RequirementFailure.XpTooLow);
			}

			if (command.Answers == null || command.Answers.Count != tournament.QuestionCount)
			{
				return Refuse(tournament.Id, CommandStatus.InvalidTournamentAnswers, RequirementFailure.None);
			}

			HashSet<ContentId> answeredQuestionIds = new HashSet<ContentId>();
			List<QuizQuestionDefinition> answeredQuestions = new List<QuizQuestionDefinition>(command.Answers.Count);

			foreach (TournamentAnswer answer in command.Answers)
			{
				if (!answer.QuestionId.IsValid
					|| answer.SelectedOptionIndex < 0
					|| answer.SelectedOptionIndex > 2
					|| !answeredQuestionIds.Add(answer.QuestionId)
					|| !_questions.TryGet(answer.QuestionId, out QuizQuestionDefinition question)
					|| question.Difficulty != tournament.Difficulty)
				{
					return Refuse(tournament.Id, CommandStatus.InvalidTournamentAnswers, RequirementFailure.None);
				}

				answeredQuestions.Add(question);
			}

			int correctAnswers = 0;

			for (int index = 0; index < command.Answers.Count; index++)
			{
				if (command.Answers[index].SelectedOptionIndex == answeredQuestions[index].CorrectIndex)
				{
					correctAnswers++;
				}
			}

			bool won = correctAnswers >= tournament.PassCount;

			if (command.IsPractice || !won)
			{
				_state.Log.Record(_state.Clock.TotalMinutes, tournament.Id.Value, CommandOutcome.Success);

				return new TournamentPlayResult(
					tournament.Id,
					CommandResult.Success(_state.Clock.TotalMinutes),
					correctAnswers,
					tournament.QuestionCount,
					won);
			}

			long minute = _state.Clock.TotalMinutes;
			long cooldownMinutes = (long)tournament.CooldownDays * GameCalendar.MinutesPerDay;

			if (_state.Career.TryGetLastTournamentWinMinute(tournament.Id, out long lastWinMinute)
				&& (minute < lastWinMinute || minute - lastWinMinute < cooldownMinutes))
			{
				return Refuse(tournament.Id, CommandStatus.TournamentCooldownActive, RequirementFailure.None);
			}

			if (_state.Career.TournamentWins == int.MaxValue)
			{
				return Refuse(tournament.Id, CommandStatus.TournamentWinLimitExceeded, RequirementFailure.None);
			}

			GameStateSnapshot before = _state.Capture();

			try
			{
				if (!_state.Character.Wallet.TryDeposit(Money.FromCents(tournament.RewardMinor)))
				{
					return Refuse(tournament.Id, CommandStatus.WalletLimitExceeded, RequirementFailure.None);
				}

				_state.Character.AddXp(tournament.RewardXp);
				_state.Career.RecordTournamentWin(tournament.Id, minute, command.OperationId);

				FinancialTransactionSnapshot transaction = new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					FinancialTransactionType.Income,
					tournament.NameKey,
					minute,
					tournament.RewardMinor,
					tournament.RewardMinor,
					0);

				if (!_state.FinancialJournal.Record(transaction))
				{
					_state.Restore(before);

					return new TournamentPlayResult(
						tournament.Id,
						CommandResult.Success(minute).AsReplay(),
						correctAnswers,
						tournament.QuestionCount,
						true);
				}
			}
			catch
			{
				_state.Restore(before);
				_state.Log.Record(before.Minute, tournament.Id.Value, CommandOutcome.Failed);

				throw;
			}

			_state.Log.Record(_state.Clock.TotalMinutes, tournament.Id.Value, CommandOutcome.Success);

			long moneyDeltaMinor = _state.Character.MoneyMinor - before.Character.Money.Cents;
			long xpDelta = _state.Character.Xp - before.Character.Xp;

			return new TournamentPlayResult(
				tournament.Id,
				CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor, xpDelta),
				correctAnswers,
				tournament.QuestionCount,
				true);
		}

		private TournamentPlayResult Refuse(ContentId tournamentId, CommandStatus status, RequirementFailure failure)
		{
			CommandResult commandResult = CommandResult.Refused(status, failure, tournamentId, _state.Clock.TotalMinutes);

			return new TournamentPlayResult(tournamentId, commandResult, 0, 0, false);
		}
	}
}