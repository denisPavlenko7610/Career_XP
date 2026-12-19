using System;
using System.Collections.Generic;
using System.IO;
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
			GameState state = CreateState(349);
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