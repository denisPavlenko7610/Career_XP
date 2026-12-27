using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TournamentProjectionQueryTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(gameDataRoot, path), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long xp = 0, int startMinute = 480)
		{
			return GameState.StartNew(
				new StartingConfig(200000, xp, 0, 80, 85, startMinute),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		private static TournamentCardProjection FindTournament(TournamentProjection projection, string tournamentId)
		{
			ContentId id = ContentId.Create(tournamentId);

			foreach (TournamentCardProjection tournament in projection.Tournaments)
			{
				if (tournament.Id == id)
				{
					return tournament;
				}
			}

			throw new InvalidOperationException("Tournament projection is missing tournament " + tournamentId);
		}

		private static TournamentCardProjection CreateTournamentCard(
			TournamentDefinition definition,
			IEnumerable<TournamentQuestionProjection> questions,
			TournamentLockReason lockReason,
			long cooldownRemainingMinutes,
			bool canPractice)
		{
			ConstructorInfo constructor = typeof(TournamentCardProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(TournamentDefinition),
					typeof(IEnumerable<TournamentQuestionProjection>),
					typeof(TournamentLockReason),
					typeof(long),
					typeof(bool)
				},
				null);
			Assert.IsNotNull(constructor, "TournamentCardProjection constructor was not found");

			return (TournamentCardProjection)constructor.Invoke(new object[]
			{
				definition,
				questions,
				lockReason,
				cooldownRemainingMinutes,
				canPractice
			});
		}

		private static TException AssertConstructorThrows<TException>(
			TournamentDefinition definition,
			IEnumerable<TournamentQuestionProjection> questions,
			TournamentLockReason lockReason,
			long cooldownRemainingMinutes,
			bool canPractice)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateTournamentCard(definition, questions, lockReason, cooldownRemainingMinutes, canPractice));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void TournamentCardProjection_ValidValues_ProjectsProperties()
		{
			ClassicCatalog catalog = LoadCatalog();
			TournamentDefinition definition = catalog.Tournaments.All[0];
			GameState state = CreateState(definition.RequiredXp);
			TournamentProjectionQueryService query = new TournamentProjectionQueryService(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);
			TournamentCardProjection source = FindTournament(query.GetProjection(), definition.Id.Value);
			TournamentCardProjection projection = CreateTournamentCard(
				definition,
				source.Questions,
				TournamentLockReason.None,
				0,
				true);

			Assert.AreEqual(definition.Id, projection.Id);
			Assert.AreEqual(definition.NameKey, projection.NameKey);
			Assert.AreEqual(definition.Difficulty, projection.Difficulty);
			Assert.AreEqual(definition.RequiredXp, projection.RequiredXp);
			Assert.AreEqual(definition.RewardMinor, projection.RewardMinor);
			Assert.AreEqual(definition.RewardXp, projection.RewardXp);
			Assert.AreEqual(definition.QuestionCount, projection.QuestionCount);
			Assert.AreEqual(definition.PassCount, projection.PassCount);
			Assert.AreEqual(definition.CooldownDays, projection.CooldownDays);
			Assert.AreEqual(TournamentLockReason.None, projection.LockReason);
			Assert.AreEqual(0, projection.CooldownRemainingMinutes);
			Assert.IsTrue(projection.CanPlayForReward);
			Assert.IsTrue(projection.CanPractice);
			Assert.AreEqual(definition.QuestionCount, projection.Questions.Count);
			Assert.Throws<NotSupportedException>(() => ((IList<TournamentQuestionProjection>)projection.Questions).Clear());
		}

		[Test]
		public void TournamentCardProjection_NullDefinition_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				null,
				Array.Empty<TournamentQuestionProjection>(),
				TournamentLockReason.None,
				0,
				false);

			Assert.AreEqual("definition", exception.ParamName);
		}

		[Test]
		public void TournamentCardProjection_NullQuestions_ThrowsArgumentNullException()
		{
			TournamentDefinition definition = LoadCatalog().Tournaments.All[0];
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				definition,
				null,
				TournamentLockReason.None,
				0,
				false);

			Assert.AreEqual("questions", exception.ParamName);
		}

		[Test]
		public void TournamentCardProjection_NegativeCooldown_ThrowsArgumentOutOfRangeException()
		{
			TournamentDefinition definition = LoadCatalog().Tournaments.All[0];
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				definition,
				Array.Empty<TournamentQuestionProjection>(),
				TournamentLockReason.None,
				-1,
				false);

			Assert.AreEqual("cooldownRemainingMinutes", exception.ParamName);
		}

		[Test]
		public void TournamentProjectionQueryService_Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TournamentProjectionQueryService(null, catalog.Tournaments, catalog.QuizQuestions));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void TournamentProjectionQueryService_Constructor_NullTournaments_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TournamentProjectionQueryService(state, null, catalog.QuizQuestions));

			Assert.AreEqual("tournaments", exception.ParamName);
		}

		[Test]
		public void TournamentProjectionQueryService_Constructor_NullQuestions_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TournamentProjectionQueryService(state, catalog.Tournaments, null));

			Assert.AreEqual("questions", exception.ParamName);
		}

		[Test]
		public void GetProjection_ListsRequirementsAndDeterministicQuestionsWithoutMutatingRandomState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();
			ulong randomState = state.Random.State;
			TournamentProjectionQueryService query = new TournamentProjectionQueryService(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);

			TournamentProjection projection = query.GetProjection();
			TournamentCardProjection first = FindTournament(projection, "classic.tournament.1");
			TournamentCardProjection second = FindTournament(projection, "classic.tournament.2");
			TournamentProjection repeatedProjection = query.GetProjection();
			TournamentCardProjection repeatedFirst = FindTournament(repeatedProjection, "classic.tournament.1");

			Assert.AreEqual(3, projection.Tournaments.Count);
			Assert.IsTrue(first.CanPlayForReward);
			Assert.IsTrue(first.CanPractice);
			Assert.AreEqual(5, first.Questions.Count);
			Assert.AreEqual(3, first.Questions[0].OptionKeys.Count);
			Assert.AreEqual(TournamentLockReason.RequiredXp, second.LockReason);
			Assert.IsFalse(second.CanPlayForReward);
			Assert.IsFalse(second.CanPractice);
			Assert.AreEqual(randomState, state.Random.State);

			for (int index = 0; index < first.Questions.Count; index++)
			{
				Assert.AreEqual(first.Questions[index].QuestionId, repeatedFirst.Questions[index].QuestionId);
			}

			Assert.Throws<NotSupportedException>(() => ((IList<TournamentCardProjection>)projection.Tournaments).Clear());
			Assert.Throws<NotSupportedException>(() => ((IList<ContentId>)first.Questions[0].OptionKeys).Clear());
		}

		[Test]
		public void GetProjection_CooldownExpiresAtExactMinuteBoundary()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(100);
			ContentId tournamentId = ContentId.Create("classic.tournament.1");
			state.Career.RecordTournamentWin(tournamentId, state.Clock.TotalMinutes);
			TournamentProjectionQueryService query = new TournamentProjectionQueryService(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);

			TournamentCardProjection justWon = FindTournament(query.GetProjection(), tournamentId.Value);

			Assert.AreEqual(7L * GameCalendar.MinutesPerDay, justWon.CooldownRemainingMinutes);
			Assert.AreEqual(TournamentLockReason.Cooldown, justWon.LockReason);
			Assert.IsTrue(justWon.CanPractice);

			state.Clock.Advance(7L * GameCalendar.MinutesPerDay - 1);
			TournamentCardProjection finalCooldownMinute = FindTournament(query.GetProjection(), tournamentId.Value);

			Assert.AreEqual(1, finalCooldownMinute.CooldownRemainingMinutes);
			Assert.IsFalse(finalCooldownMinute.CanPlayForReward);

			state.Clock.Advance(1);
			TournamentCardProjection cooldownExpired = FindTournament(query.GetProjection(), tournamentId.Value);

			Assert.AreEqual(0, cooldownExpired.CooldownRemainingMinutes);
			Assert.AreEqual(TournamentLockReason.None, cooldownExpired.LockReason);
			Assert.IsTrue(cooldownExpired.CanPlayForReward);
		}

		[Test]
		public void GetProjection_RequiredXpThresholdUnlocksAtExactValue()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(799);
			TournamentProjectionQueryService query = new TournamentProjectionQueryService(
				state,
				catalog.Tournaments,
				catalog.QuizQuestions);
			TournamentCardProjection locked = FindTournament(query.GetProjection(), "classic.tournament.2");

			Assert.AreEqual(TournamentLockReason.RequiredXp, locked.LockReason);
			Assert.IsFalse(locked.CanPractice);

			state.Character.AddXp(1);
			TournamentCardProjection unlocked = FindTournament(query.GetProjection(), "classic.tournament.2");

			Assert.AreEqual(TournamentLockReason.None, unlocked.LockReason);
			Assert.IsTrue(unlocked.CanPractice);
			Assert.IsTrue(unlocked.CanPlayForReward);
		}
	}
}