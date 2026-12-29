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
	public sealed class RoomGoalAndSectionTests
	{
		private const long Seed = 20261225;

		private sealed class GameDataTextSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
			}
		}

		[Test]
		public async Task GetSteps_NewGame_MatchTheNextRankRequirements()
		{
			GameSessionProjection projection = await CreateProjectionAsync();
			CareerRankProjection next = projection.CareerWork.NextRank;
			IReadOnlyList<RoomGoalStep> steps = RoomGoalBuilder.GetSteps(projection);

			Assert.AreEqual(3, steps.Count);
			Assert.AreEqual(RoomGoalStepKind.Xp, steps[0].Kind);
			Assert.AreEqual(next.XpRequired, steps[0].Required);
			Assert.AreEqual(next.XpRequirementMet, steps[0].IsDone);
			Assert.AreEqual(RoomGoalStepKind.Course, steps[1].Kind);
			Assert.AreEqual(0, steps[1].Current);
			Assert.IsFalse(steps[1].IsDone);
			Assert.AreEqual(RoomGoalStepKind.PcRating, steps[2].Kind);
			Assert.AreEqual(next.MinPcRating, steps[2].Required);
			Assert.AreEqual(next.PcRatingRequirementMet, steps[2].IsDone);
		}

		[Test]
		public async Task GetSteps_EveryRank_MatchesTheCatalogAndTheLastRankHasNone()
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionState sessionState = await sessionFactory.CreateNewAsync(Seed);
			List<CareerRankDefinition> ranks = new List<CareerRankDefinition>(catalogProvider.Catalog.Ranks.All);
			ranks.Sort((left, right) => left.Rank.CompareTo(right.Rank));
			Assert.AreEqual(10, ranks.Count);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(sessionState);
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalogProvider.Catalog);

				for (int index = 1; index < ranks.Count; index++)
				{
					CareerRankDefinition rank = ranks[index];
					Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
					List<RoomGoalStepKind> expected = new List<RoomGoalStepKind> { RoomGoalStepKind.Xp };

					if (rank.RequiredCourseId.HasValue)
					{
						expected.Add(RoomGoalStepKind.Course);
					}

					expected.Add(RoomGoalStepKind.PcRating);

					if (rank.TournamentWinsRequired > 0)
					{
						expected.Add(RoomGoalStepKind.Tournament);
					}

					if (session.State.Character.Karma < rank.MinKarma)
					{
						expected.Add(RoomGoalStepKind.Karma);
					}

					List<RoomGoalStepKind> actual = new List<RoomGoalStepKind>();

					foreach (RoomGoalStep step in RoomGoalBuilder.GetSteps(projection))
					{
						actual.Add(step.Kind);

						if (step.Kind == RoomGoalStepKind.Xp)
						{
							Assert.AreEqual(rank.XpRequired, step.Required, rank.Id.Value);
						}
						else if (step.Kind == RoomGoalStepKind.PcRating)
						{
							Assert.AreEqual(rank.MinPcRating, step.Required, rank.Id.Value);
						}
					}

					CollectionAssert.AreEqual(expected, actual, rank.Id.Value);
					Assert.IsTrue(session.State.Career.TryPromote(ranks[index - 1], rank));
				}

				Assert.IsTrue(query.TryGetProjection(out GameSessionProjection last));
				Assert.IsEmpty(RoomGoalBuilder.GetSteps(last));
			}
		}

		[Test]
		public void GetSteps_NullProjection_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => RoomGoalBuilder.GetSteps(null));
		}

		[Test]
		public void GetVisibleSteps_MoreThanThree_DropsCompletedStepsFirst()
		{
			RoomGoalStep[] steps =
			{
				new RoomGoalStep(RoomGoalStepKind.Xp, 10, 5, true),
				new RoomGoalStep(RoomGoalStepKind.Course, 0, 100, false),
				new RoomGoalStep(RoomGoalStepKind.PcRating, 1, 2, false),
				new RoomGoalStep(RoomGoalStepKind.Tournament, 0, 1, false)
			};
			IReadOnlyList<RoomGoalStep> visible = RoomGoalBuilder.GetVisibleSteps(steps);

			Assert.AreEqual(3, visible.Count);
			Assert.AreEqual(RoomGoalStepKind.Course, visible[0].Kind);
			Assert.AreEqual(RoomGoalStepKind.Tournament, visible[2].Kind);
		}

		[Test]
		public void Progress_StaysBetweenZeroAndOne()
		{
			Assert.AreEqual(0f, new RoomGoalStep(RoomGoalStepKind.Karma, -20, 0, false).Progress);
			Assert.AreEqual(0.5f, new RoomGoalStep(RoomGoalStepKind.Xp, 1, 2, false).Progress);
			Assert.AreEqual(1f, new RoomGoalStep(RoomGoalStepKind.Xp, 9, 2, false).Progress);
			Assert.AreEqual(1f, new RoomGoalStep(RoomGoalStepKind.Course, 0, 100, true).Progress);
		}

		[Test]
		public void GetSection_EveryOptionKind_BelongsToTheSectionThatListsIt()
		{
			foreach (RoomOptionKind kind in Enum.GetValues(typeof(RoomOptionKind)))
			{
				CollectionAssert.Contains(
					RoomSectionMap.GetKinds(RoomSectionMap.GetSection(kind)),
					RoomSectionMap.GetListKind(kind),
					kind.ToString());
			}

			Assert.IsEmpty(RoomSectionMap.GetKinds(RoomSection.Home));
		}

		[TestCase("room.need.money", RoomSection.Work)]
		[TestCase("room.need.energy", RoomSection.Life)]
		[TestCase("room.need.food", RoomSection.Life)]
		[TestCase("room.need.pc", RoomSection.Pc)]
		[TestCase("room.need.software", RoomSection.Pc)]
		[TestCase("room.need.course", RoomSection.Study)]
		[TestCase("room.need.tournament", RoomSection.Study)]
		[TestCase("room.need.rank", RoomSection.Home)]
		public void TryGetSolution_SolvableReason_NamesTheSection(string reasonKey, RoomSection expected)
		{
			Assert.IsTrue(RoomSectionMap.TryGetSolution(reasonKey, out RoomSection section, out _));
			Assert.AreEqual(expected, section);
		}

		[TestCase("room.done")]
		[TestCase("room.need.hunger")]
		[TestCase(null)]
		public void TryGetSolution_NothingToSolve_ReturnsFalse(string reasonKey)
		{
			Assert.IsFalse(RoomSectionMap.TryGetSolution(reasonKey, out _, out _));
		}

		[Test]
		public async Task GetStudy_MissingPrerequisite_NamesTheCourseInsteadOfMoney()
		{
			GameSessionProjection projection = await CreateProjectionAsync();
			int checkedCourses = 0;

			foreach (LearningCourseProjection course in projection.Learning.Courses)
			{
				if (course.PrerequisiteNameKey == null || course.CanPurchase)
				{
					continue;
				}

				foreach (RoomOption option in RoomOptionBuilder.GetStudy(projection))
				{
					if (option.Id == course.Id)
					{
						Assert.AreEqual("room.need.course", option.ReasonKey, course.Id.Value);
						checkedCourses++;
					}
				}
			}

			Assert.Greater(checkedCourses, 0);
		}

		private static async Task<GameSessionProjection> CreateProjectionAsync()
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionState sessionState = await sessionFactory.CreateNewAsync(Seed);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(sessionState);
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalogProvider.Catalog);
				Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));

				return projection;
			}
		}
	}
}
