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
		private const int AdvancedRank = 9;
		private const int MinimumJuniorPresses = 90;
		private const int MaximumJuniorPresses = 150;
		private const int MaximumPresses = 900;

		private sealed class GameDataTextSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
			}
		}

		[Test]
		public async Task RecommendedActions_ReachAdvancedRankWithoutRefusals()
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

				while (rank < AdvancedRank && steps.Count < MaximumPresses)
				{
					Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
					CareerRankProjection next = projection.CareerWork.NextRank;
					RoomOption option = next.IsAvailable ? null : RoomOptionBuilder.GetRecommended(projection);
					Assert.IsTrue(next.IsAvailable || option != null, "No recommended action at rank " + rank);

					CommandResult result = option == null
						? promotion.Handle(new PromoteCareerCommand(next.Id, Guid.NewGuid()))
						: perform(option);
					string step = option == null ? "Promotion " + next.Id.Value : option.Kind + " " + option.Id.Value;
					Assert.IsTrue(result.Succeeded, "Press " + (steps.Count + 1) + ", " + step + ": " + result);

					steps.Add(step);
					Assert.IsTrue(query.TryGetProjection(out GameSessionProjection updated));
					rank = updated.CareerWork.CurrentRank.Rank;

					if (rank == JuniorRank && juniorPresses == 0)
					{
						juniorPresses = steps.Count;
					}
				}

				Assert.AreEqual(AdvancedRank, rank);
				Assert.GreaterOrEqual(juniorPresses, MinimumJuniorPresses, string.Join("\n", steps));
				Assert.LessOrEqual(juniorPresses, MaximumJuniorPresses, string.Join("\n", steps));
				StringAssert.StartsWith(RoomOptionKind.Gig.ToString(), steps[0]);
			}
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
				transports: catalog.Transports,
				businesses: catalog.Businesses);
			GigWorkCommandHandler gigs = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				transports: catalog.Transports,
				housing: catalog.Housing,
				businesses: catalog.Businesses);
			CoursePurchaseCommandHandler coursePurchase = new CoursePurchaseCommandHandler(state, catalog.Courses);
			CourseStudyCommandHandler courseStudy = new CourseStudyCommandHandler(
				state,
				catalog.Courses,
				housing: catalog.Housing,
				transports: catalog.Transports,
				businesses: catalog.Businesses);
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
