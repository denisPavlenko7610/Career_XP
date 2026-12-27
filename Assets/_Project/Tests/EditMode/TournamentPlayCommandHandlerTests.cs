using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TournamentPlayCommandHandlerTests
	{
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState CreateState(long moneyMinor = 15000, long xp = 0)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, xp, 0, 80, 85, 480, StartingConfig.MaximumPcRating);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 73);
		}

		private static List<TournamentAnswer> CreateAnswers(TournamentDefinition tournament, int correctCount)
		{
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (QuizQuestionDefinition question in Catalog.QuizQuestions.All)
			{
				if (question.Difficulty == tournament.Difficulty && answers.Count < tournament.QuestionCount)
				{
					int selectedOptionIndex = answers.Count < correctCount
						? question.CorrectIndex
						: (question.CorrectIndex + 1) % 3;

					answers.Add(new TournamentAnswer(question.Id, selectedOptionIndex));
				}
			}

			return answers;
		}

		private static RequirementResult ExpertTournamentRequirement(GameState state)
		{
			CareerRankDefinition expert = Catalog.Ranks.Get(ContentId.Create("classic.rank.10"));
			RequirementNode requirement = RequirementNode.OfAmount(
				expert.Id,
				RequirementKind.TournamentWins,
				expert.TournamentWinsRequired);
			RequirementContext context = new RequirementContext(
				state.Character,
				Catalog.Ranks,
				state.Career.CurrentRankId,
				state.Career.CompletedCourseIds,
				new ContentId[0],
				state.PcRating,
				state.Career.TournamentWins);

			return RequirementEvaluator.Evaluate(requirement, context);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TournamentPlayCommandHandler(null, Catalog.Tournaments, Catalog.QuizQuestions));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullTournaments_ThrowsArgumentNullException()
		{
			GameState state = CreateState();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TournamentPlayCommandHandler(state, null, Catalog.QuizQuestions));

			Assert.AreEqual("tournaments", exception.ParamName);
		}

		[Test]
		public void Constructor_NullQuestions_ThrowsArgumentNullException()
		{
			GameState state = CreateState();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TournamentPlayCommandHandler(state, Catalog.Tournaments, null));

			Assert.AreEqual("questions", exception.ParamName);
		}

		[Test]
		public void Handle_RepeatedSuccessfulOperation_ReturnsReplayWithOriginalResultFields()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(
				tournament.Id,
				CreateAnswers(tournament, tournament.QuestionCount),
				Guid.NewGuid());

			TournamentPlayResult result = handler.Handle(command);
			TournamentPlayResult replay = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.IsFalse(result.IsReplay);
			Assert.AreEqual(tournament.Id, replay.TournamentId);
			Assert.AreEqual(tournament.QuestionCount, replay.CorrectAnswers);
			Assert.AreEqual(tournament.QuestionCount, replay.QuestionCount);
			Assert.IsTrue(replay.Won);
			Assert.AreEqual(CommandStatus.Succeeded, replay.CommandResult.Status);
			Assert.AreEqual(RequirementFailure.None, replay.CommandResult.Failure);
			Assert.AreEqual(result.CommandResult.MinuteAfter, replay.CommandResult.MinuteAfter);
			Assert.AreEqual(tournament.RewardMinor, replay.CommandResult.MoneyDeltaMinor);
			Assert.AreEqual(tournament.RewardXp, replay.CommandResult.XpDelta);
			Assert.IsTrue(replay.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(15000 + tournament.RewardMinor, state.Character.MoneyMinor);
			Assert.AreEqual(tournament.RewardXp, state.Character.Xp);
		}

		[Test]
		public void Handle_RepeatedRefusedOperation_ReturnsReplayWithOriginalResultFields()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, new List<TournamentAnswer>(), Guid.NewGuid());

			TournamentPlayResult result = handler.Handle(command);
			TournamentPlayResult replay = handler.Handle(command);

			Assert.AreEqual(CommandStatus.InvalidTournamentAnswers, result.CommandResult.Status);
			Assert.IsFalse(result.Succeeded);
			Assert.IsFalse(result.IsReplay);
			Assert.AreEqual(tournament.Id, replay.TournamentId);
			Assert.AreEqual(0, replay.CorrectAnswers);
			Assert.AreEqual(0, replay.QuestionCount);
			Assert.IsFalse(replay.Won);
			Assert.AreEqual(CommandStatus.InvalidTournamentAnswers, replay.CommandResult.Status);
			Assert.AreEqual(RequirementFailure.None, replay.CommandResult.Failure);
			Assert.AreEqual(tournament.Id, replay.CommandResult.Reference);
			Assert.AreEqual(state.Clock.TotalMinutes, replay.CommandResult.MinuteAfter);
			Assert.AreEqual(0, replay.CommandResult.MoneyDeltaMinor);
			Assert.AreEqual(0, replay.CommandResult.XpDelta);
			Assert.IsFalse(replay.Succeeded);
			Assert.IsTrue(replay.IsReplay);
		}

		[Test]
		public void Handle_FourOfFiveAwardsRewardsAndRecordsExpertRequirement()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, CreateAnswers(tournament, 4), Guid.NewGuid());

			Assert.IsFalse(ExpertTournamentRequirement(state).IsMet);

			TournamentPlayResult result = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.IsTrue(result.Won);
			Assert.AreEqual(4, result.CorrectAnswers);
			Assert.AreEqual(5, result.QuestionCount);
			Assert.AreEqual(tournament.RewardMinor, result.CommandResult.MoneyDeltaMinor);
			Assert.AreEqual(tournament.RewardXp, result.CommandResult.XpDelta);
			Assert.AreEqual(15000 + tournament.RewardMinor, state.Character.MoneyMinor);
			Assert.AreEqual(tournament.RewardXp, state.Character.Xp);
			Assert.AreEqual(1, state.Career.TournamentWins);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
			Assert.IsTrue(ExpertTournamentRequirement(state).IsMet);
		}

		[Test]
		public void Handle_WinnerIsRefusedUntilSevenFullDaysHavePassed()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			List<TournamentAnswer> answers = CreateAnswers(tournament, tournament.QuestionCount);

			TournamentPlayResult firstWin = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));
			Assert.IsTrue(firstWin.Won);

			long cooldownMinutes = 7L * GameCalendar.MinutesPerDay;
			state.Clock.Advance(cooldownMinutes - 1);
			TournamentPlayResult earlyRetry = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.IsFalse(earlyRetry.Succeeded);
			Assert.AreEqual(1, state.Career.TournamentWins);
			Assert.AreEqual(15000 + tournament.RewardMinor, state.Character.MoneyMinor);

			state.Clock.Advance(1);
			TournamentPlayResult availableRetry = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.IsTrue(availableRetry.Won);
			Assert.AreEqual(2, state.Career.TournamentWins);
		}

		[Test]
		public void Handle_PracticeWinDoesNotRewardOrStartCooldown()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			List<TournamentAnswer> answers = CreateAnswers(tournament, tournament.QuestionCount);

			TournamentPlayResult practice = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid(), true));

			Assert.IsTrue(practice.Succeeded);
			Assert.IsTrue(practice.Won);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(0, state.Career.TournamentWins);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);

			TournamentPlayResult rewarded = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.IsTrue(rewarded.Won);
			Assert.AreEqual(1, state.Career.TournamentWins);
		}

		[Test]
		public async Task Handle_CooldownAndIdempotencySurviveSaveLoad()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			List<TournamentAnswer> answers = CreateAnswers(tournament, tournament.QuestionCount);
			Guid operationId = Guid.NewGuid();
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, answers, operationId);
			TournamentPlayResult firstWin = handler.Handle(command);

			Assert.IsTrue(state.Career.HasAwardedTournamentOperation(operationId));

			for (int index = 0; index <= FinancialJournal.MaximumEntries; index++)
			{
				FinancialTransactionSnapshot transaction = new FinancialTransactionSnapshot(
					Guid.NewGuid().ToString("N"),
					FinancialTransactionType.Income,
					"test.income",
					state.Clock.TotalMinutes,
					1,
					1,
					0);

				Assert.IsTrue(state.FinancialJournal.Record(transaction));
			}

			Assert.AreEqual(FinancialJournal.MaximumEntries, state.FinancialJournal.Capture().Entries.Count);
			Assert.IsFalse(state.FinancialJournal.ContainsOperationId(operationId));
			GameStateSnapshot snapshot = state.Capture();
			GameSessionSaveData saveData = new GameSessionSaveData(
				3,
				73,
				snapshot.Character,
				snapshot.Minute,
				snapshot.RandomState,
				snapshot.PcRating,
				snapshot.Career,
				snapshot.Equipment,
				snapshot.Software,
				snapshot.Courses,
				snapshot.Bank,
				snapshot.FinancialJournal);
			InMemorySavePort storage = new InMemorySavePort();
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(storage);
			SaveResult<GameSessionSaveData> saved = await adapter.SaveAsync(saveData);
			SaveResult<GameSessionSaveData> loaded = await adapter.LoadAsync();
			CollectionAssert.Contains(loaded.Data.Career.TournamentRewardOperationIds, operationId.ToString("N"));
			GameState restoredState = CreateState();
			restoredState.Restore(new GameStateSnapshot(
				loaded.Data.Character,
				loaded.Data.TotalMinutes,
				loaded.Data.RandomState,
				loaded.Data.PcRating,
				loaded.Data.Career,
				bank: loaded.Data.Bank,
				financialJournal: loaded.Data.FinancialJournal));
			Assert.IsTrue(restoredState.Career.HasAwardedTournamentOperation(operationId));
			TournamentPlayCommandHandler restoredHandler = new TournamentPlayCommandHandler(restoredState, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayResult repeatedOperation = restoredHandler.Handle(command);
			TournamentPlayResult repeatedWin = restoredHandler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.IsTrue(firstWin.Won);
			Assert.IsTrue(repeatedOperation.IsReplay);
			Assert.AreEqual(CommandStatus.TournamentCooldownActive, repeatedWin.CommandResult.Status);
			Assert.AreEqual(1, restoredState.Career.TournamentWins);
			Assert.AreEqual(15000 + tournament.RewardMinor, restoredState.Character.MoneyMinor);
		}

		[Test]
		public void Handle_ThreeOfFiveCompletesWithoutWinOrRewards()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			Guid operationId = Guid.NewGuid();
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, CreateAnswers(tournament, 3), operationId);

			TournamentPlayResult result = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.IsFalse(result.Won);
			Assert.AreEqual(3, result.CorrectAnswers);
			Assert.AreEqual(5, result.QuestionCount);
			Assert.AreEqual(0, result.CommandResult.MoneyDeltaMinor);
			Assert.AreEqual(0, result.CommandResult.XpDelta);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(0, state.Career.TournamentWins);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
			CollectionAssert.IsEmpty(state.Career.Capture().TournamentRewardOperationIds);
		}

		[Test]
		public void CareerProgressionSnapshot_RejectsInvalidTournamentRewardOperationIds()
		{
			ContentId rankId = ContentId.Create("classic.rank.01");

			Assert.Throws<ArgumentException>(() => new CareerProgressionSnapshot(
				rankId,
				new ContentId[0],
				0,
				tournamentRewardOperationIds: new[] { "duplicate", "duplicate" }));
			Assert.Throws<ArgumentException>(() => new CareerProgressionSnapshot(
				rankId,
				new ContentId[0],
				0,
				tournamentRewardOperationIds: new[] { string.Empty }));
			Assert.Throws<ArgumentException>(() => new CareerProgressionSnapshot(
				rankId,
				new ContentId[0],
				0,
				tournamentRewardOperationIds: new[] { new string('x', 129) }));
		}

		[Test]
		public void Handle_AnswerCountMismatchRefusesWithoutMutation()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			List<TournamentAnswer> answers = CreateAnswers(tournament, 5);
			answers.RemoveAt(answers.Count - 1);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);

			TournamentPlayResult result = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InvalidTournamentAnswers, result.CommandResult.Status);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(0, state.Career.TournamentWins);
		}

		[Test]
		public void Handle_DuplicateQuestionIdsRefuseWithoutMutation()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			List<TournamentAnswer> answers = CreateAnswers(tournament, 5);
			answers[answers.Count - 1] = answers[0];
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);

			TournamentPlayResult result = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InvalidTournamentAnswers, result.CommandResult.Status);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Career.TournamentWins);
		}

		[Test]
		public void Handle_OptionIndexOutsideZeroToTwoRefusesWithoutMutation()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			List<TournamentAnswer> answers = CreateAnswers(tournament, 5);
			answers[0] = new TournamentAnswer(answers[0].QuestionId, 3);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);

			TournamentPlayResult result = handler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InvalidTournamentAnswers, result.CommandResult.Status);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(0, state.Career.TournamentWins);
		}

		[Test]
		public void Handle_QuestionsFromWrongDifficultyRefuseWithoutMutation()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			TournamentDefinition harderTournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.2"));
			GameState state = CreateState(xp: harderTournament.RequiredXp);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, CreateAnswers(harderTournament, 5), Guid.NewGuid());

			TournamentPlayResult result = handler.Handle(command);

			Assert.AreEqual(CommandStatus.InvalidTournamentAnswers, result.CommandResult.Status);
			Assert.AreEqual(tournament.Id, result.TournamentId);
			Assert.AreEqual(0, state.Career.TournamentWins);
		}

		[Test]
		public void Handle_InsufficientXpRefusesWithoutMutation()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.2"));
			GameState state = CreateState(xp: tournament.RequiredXp - 1);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, CreateAnswers(tournament, 5), Guid.NewGuid());

			TournamentPlayResult result = handler.Handle(command);

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.CommandResult.Status);
			Assert.AreEqual(RequirementFailure.XpTooLow, result.CommandResult.Failure);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(tournament.RequiredXp - 1, state.Character.Xp);
			Assert.AreEqual(0, state.Career.TournamentWins);
		}

		[Test]
		public void Handle_RewardWouldOverflowWalletRefusesWithoutPartialChanges()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState(long.MaxValue - 1000);
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, CreateAnswers(tournament, 5), Guid.NewGuid());

			TournamentPlayResult result = handler.Handle(command);

			Assert.AreEqual(CommandStatus.WalletLimitExceeded, result.CommandResult.Status);
			Assert.AreEqual(long.MaxValue - 1000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(0, state.Career.TournamentWins);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Handle_ReplayingSuccessfulOperationDoesNotAwardTwice()
		{
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			GameState state = CreateState();
			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, CreateAnswers(tournament, 5), Guid.NewGuid());

			TournamentPlayResult first = handler.Handle(command);
			TournamentPlayResult replay = handler.Handle(command);

			Assert.IsTrue(first.Won);
			Assert.IsTrue(replay.IsReplay);
			Assert.IsTrue(replay.Won);
			Assert.AreEqual(tournament.RewardMinor, state.Character.MoneyMinor - 15000);
			Assert.AreEqual(tournament.RewardXp, state.Character.Xp);
			Assert.AreEqual(1, state.Career.TournamentWins);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}
	}
}