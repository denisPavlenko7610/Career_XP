using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RoomRecommendationPathTests
	{
		private const long Seed = 20261219;
		private const int JuniorRank = 5;
		private const int TopRank = 10;
		private const int MinimumJuniorPresses = 90;
		private const int MaximumJuniorPresses = 150;
		private const int MaximumPresses = 900;
		private const int FirstBusinessRank = 7;
		private const double DecisionSeconds = 6d;

		private sealed class GameDataTextSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
			}
		}

		[Test]
		public async Task RecommendedActions_ReachTopRankWithoutRefusals()
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionState sessionState = await sessionFactory.CreateNewAsync(Seed);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(sessionState);
				ClassicCatalog catalog = catalogProvider.Catalog;
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalog);
				Func<RoomOption, CommandResult> perform = CreatePerformer(session.State, catalog);
				PromotionCommandHandler promotion = new PromotionCommandHandler(session.State, catalog.Ranks);
				List<string> steps = new List<string>();
				int juniorPresses = 0;
				int rank = 1;
				int tournamentSteps = 0;
				double realSeconds = 0d;
				double firstBusinessRankMinutes = 0d;

				while (rank < TopRank && steps.Count < MaximumPresses)
				{
					Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
					CareerRankProjection next = projection.CareerWork.NextRank;
					RoomOption option = next.IsAvailable ? null : RoomOptionBuilder.GetRecommended(projection);
					Assert.IsTrue(next.IsAvailable || option != null, "No recommended action at rank " + rank);

					CommandResult result;
					long minuteBefore = session.State.Clock.TotalMinutes;

					if (option == null)
					{
						result = promotion.Handle(new PromoteCareerCommand(next.Id, Guid.NewGuid()));
					}
					else if (option.Kind == RoomOptionKind.Tournament)
					{
						Assert.IsTrue(next.XpRequirementMet, "Tournament before the XP threshold");
						Assert.IsFalse(next.TournamentWinsRequirementMet, "Tournament after the required win");
						LoseTournament(session.State, catalog, projection, option);
						Assert.IsTrue(query.TryGetProjection(out GameSessionProjection afterLoss));
						Assert.AreEqual(option.Id, RoomOptionBuilder.GetRecommended(afterLoss).Id);
						result = PlayTournament(session.State, catalog, projection, option, true).CommandResult;
						tournamentSteps++;
					}
					else
					{
						result = perform(option);
					}

					string step = option == null ? "Promotion " + next.Id.Value : option.Kind + " " + option.Id.Value;
					Assert.IsTrue(result.Succeeded, "Press " + (steps.Count + 1) + ", " + step + ": " + result);

					steps.Add(step);
					int gameMinutes = checked((int)(session.State.Clock.TotalMinutes - minuteBefore));
					realSeconds += DecisionSeconds + (gameMinutes > 0 ? ActivityRunner.GetSeconds(gameMinutes) : 0d);
					Assert.IsTrue(query.TryGetProjection(out GameSessionProjection updated));
					rank = updated.CareerWork.CurrentRank.Rank;

					if (rank == FirstBusinessRank && firstBusinessRankMinutes == 0d)
					{
						firstBusinessRankMinutes = realSeconds / 60d;
					}

					if (rank == JuniorRank && juniorPresses == 0)
					{
						juniorPresses = steps.Count;
					}
				}

				Assert.AreEqual(TopRank, rank);
				Assert.AreEqual(1, tournamentSteps, string.Join("\n", steps));
				Assert.GreaterOrEqual(juniorPresses, MinimumJuniorPresses, string.Join("\n", steps));
				Assert.LessOrEqual(juniorPresses, MaximumJuniorPresses, string.Join("\n", steps));
				StringAssert.StartsWith(RoomOptionKind.Gig.ToString(), steps[0]);
				Assert.That(firstBusinessRankMinutes, Is.InRange(30d, 60d), "Minutes until the first business unlocks");
				Assert.That(realSeconds / 60d, Is.InRange(90d, 150d), "Minutes until the top rank");
			}
		}

		private static void LoseTournament(
			GameState state,
			ClassicCatalog catalog,
			GameSessionProjection projection,
			RoomOption option)
		{
			long xp = state.Character.Xp;
			TournamentPlayResult result = PlayTournament(state, catalog, projection, option, false);

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(0, state.Career.TournamentWins);
			Assert.AreEqual(xp, state.Character.Xp);
		}

		private static TournamentPlayResult PlayTournament(
			GameState state,
			ClassicCatalog catalog,
			GameSessionProjection projection,
			RoomOption option,
			bool correctly)
		{
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (TournamentCardProjection card in projection.Tournaments.Tournaments)
			{
				if (card.Id != option.Id)
				{
					continue;
				}

				foreach (TournamentQuestionProjection question in card.Questions)
				{
					Assert.IsTrue(catalog.QuizQuestions.TryGet(question.QuestionId, out QuizQuestionDefinition definition));
					int selected = correctly ? definition.CorrectIndex : (definition.CorrectIndex + 1) % question.OptionKeys.Count;
					answers.Add(new TournamentAnswer(question.QuestionId, selected));
				}
			}

			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, catalog.Tournaments, catalog.QuizQuestions);

			return handler.Handle(new TournamentPlayCommand(option.Id, answers, Guid.NewGuid(), false));
		}

		private static Func<RoomOption, CommandResult> CreatePerformer(GameState state, ClassicCatalog catalog)
		{
			ActionCommandHandler actions = new ActionCommandHandler(
				state,
				catalog.Actions,
				new IActionStep[] { new RankWorkActionStep(catalog.Ranks) },
				presets: catalog.Presets,
				rest: catalog.Rest,
				housing: catalog.Housing,
				transports: catalog.Transports);
			GigWorkCommandHandler gigs = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				transports: catalog.Transports,
				housing: catalog.Housing);
			CoursePurchaseCommandHandler coursePurchase = new CoursePurchaseCommandHandler(state, catalog.Courses);
			CourseStudyCommandHandler courseStudy = new CourseStudyCommandHandler(
				state,
				catalog.Courses,
				housing: catalog.Housing,
				transports: catalog.Transports);
			PcEquipmentTradeCommandHandler parts = new PcEquipmentTradeCommandHandler(state, catalog.Equipment);

			return option =>
			{
				Guid operationId = Guid.NewGuid();

				switch (option.Kind)
				{
					case RoomOptionKind.Gig:
						return gigs.Handle(new PerformGigCommand(option.Id, operationId));
					case RoomOptionKind.CourseBuy:
						return coursePurchase.Handle(new CoursePurchaseCommand(option.Id, operationId));
					case RoomOptionKind.Course:
						return courseStudy.Handle(new CourseStudyCommand(option.Id, operationId));
					case RoomOptionKind.Part:
						return parts.Handle(new PcEquipmentTradeCommand(PcEquipmentTradeKind.Purchase, option.Id, operationId));
					default:
						return actions.Handle(new PerformActionCommand(option.Id, option.DurationMinutes, operationId));
				}
			};
		}
	}
}
