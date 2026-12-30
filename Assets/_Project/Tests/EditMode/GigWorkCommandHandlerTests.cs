using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GigWorkCommandHandlerTests
	{
		private sealed class CapturingSavePort : IGameSessionSavePort
		{
			public int SaveCalls { get; private set; }

			public GameSessionSaveData SavedData { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(
				GameSessionSaveData data,
				CancellationToken cancellationToken = default)
			{
				SaveCalls++;
				SavedData = data;

				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(data));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static ClassicCatalog LoadCatalog()
		{
			return new ClassicCatalogLoader(Read).Load();
		}

		private static ContentId Id(string value)
		{
			return ContentId.Create(value);
		}

		private static GameState CreateCharacter(
			int pcRating = 50,
			int energy = 85,
			int satiety = 100,
			string[] completedCourses = null,
			string[] ownedSoftware = null,
			ClassicCatalog catalog = null)
		{
			SoftwareState software = new SoftwareState(catalog.Software);
			CourseState courses = new CourseState(catalog.Courses);
			GameState state = GameState.StartNew(
				new StartingConfig(200000, 2800, 0, satiety, energy, 480, pcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				1,
				null,
				software,
				courses);

			if (completedCourses != null)
			{
				foreach (string courseId in completedCourses)
				{
					state.Career.RecordCourseCompletion(Id(courseId));
				}
			}

			if (ownedSoftware != null)
			{
				foreach (string softwareId in ownedSoftware)
				{
					SoftwarePurchaseResult result = state.Software.Purchase(Id(softwareId), state.Character.Wallet, out long moneyDeltaMinor);
					Assert.AreEqual(SoftwarePurchaseResult.Purchased, result, softwareId);
					Assert.Less(moneyDeltaMinor, 0, softwareId);
				}
			}

			return state;
		}

		private static CommandResult Promote(GameState state, ClassicCatalog catalog, int rankNumber)
		{
			CareerRankDefinition rank = catalog.Ranks.Get(Id("classic.rank." + rankNumber.ToString("D2")));
			PromotionCommandHandler handler = new PromotionCommandHandler(state, catalog.Ranks);

			return handler.Handle(new PromoteCareerCommand(rank.Id, Guid.NewGuid()));
		}

		private static void PromoteToRank(GameState state, ClassicCatalog catalog, int rankNumber)
		{
			for (int nextRank = 2; nextRank <= rankNumber; nextRank++)
			{
				CommandResult result = Promote(state, catalog, nextRank);
				Assert.IsTrue(result.Succeeded, result.ToString());
			}
		}

		private static void SetRankForRequirementTest(GameState state, ClassicCatalog catalog, int rankNumber)
		{
			CareerRankDefinition current = catalog.Ranks.Get(state.Career.CurrentRankId);

			for (int nextRank = 2; nextRank <= rankNumber; nextRank++)
			{
				CareerRankDefinition target = catalog.Ranks.Get(Id("classic.rank." + nextRank.ToString("D2")));
				Assert.IsTrue(state.Career.TryPromote(current, target));
				current = target;
			}
		}

		private static int RestoreEnergy(GameState state, ActionCommandHandler handler, int energyCost, ClassicCatalog catalog)
		{
			int elapsedMinutes = 0;

			while (state.Character.Energy < Math.Max(15, energyCost))
			{
				ActionDefinition rest = catalog.Actions.Get(Id("classic.rest.1"));
				CommandResult result = handler.Handle(new PerformActionCommand(rest.Id, rest.DurationMinutes, Guid.NewGuid()));
				Assert.IsTrue(result.Succeeded, result.ToString());
				elapsedMinutes += rest.DurationMinutes;
			}

			return elapsedMinutes;
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GigWorkCommandHandler(null, catalog.Gigs, catalog.Ranks));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullGigs_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(catalog: catalog);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GigWorkCommandHandler(state, null, catalog.Ranks));

			Assert.AreEqual("gigs", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(catalog: catalog);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GigWorkCommandHandler(state, catalog.Gigs, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void Handle_EligibleTestCharacterPerformsAllSevenMiddleGigs()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				completedCourses: new[] { "classic.course.basics", "classic.course.python", "classic.course.csharp", "classic.course.sql" },
				ownedSoftware: new[]
				{
					"classic.software.ide",
					"classic.software.editor",
					"classic.software.testing",
					"classic.software.server"
				},
				catalog: catalog);
			PromoteToRank(state, catalog, 6);
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			ActionCommandHandler restHandler = new ActionCommandHandler(state, catalog.Actions);
			string[] gigIds = { "classic.gig.08", "classic.gig.09", "classic.gig.10", "classic.gig.11", "classic.gig.12", "classic.gig.13", "classic.gig.14" };
			string[] rankIds = { "classic.rank.04", "classic.rank.04", "classic.rank.05", "classic.rank.05", "classic.rank.05", "classic.rank.06", "classic.rank.06" };
			string[] softwareIds = { "classic.software.ide", "classic.software.editor", "classic.software.ide", "classic.software.testing", "classic.software.ide", "classic.software.ide", "classic.software.server" };
			long[] expectedRewards = { 6500, 11000, 12500, 9000, 16000, 23000, 20000 };
			int[] expectedXp = { 45, 70, 80, 60, 95, 130, 105 };
			int[] expectedDurations = { 120, 180, 180, 120, 180, 240, 180 };
			int[] expectedEnergyCosts = { 14, 20, 20, 14, 20, 28, 20 };
			int[] expectedPcRatings = { 25, 25, 25, 25, 25, 50, 50 };
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;
			long startingMinute = state.Clock.TotalMinutes;
			long expectedMoney = 0;
			long expectedXpTotal = 0;
			long expectedElapsedMinutes = 0;

			for (int index = 0; index < gigIds.Length; index++)
			{
				GigDefinition gig = catalog.Gigs.Get(Id(gigIds[index]));
				Assert.AreEqual(expectedRewards[index], gig.RewardMinor, gigIds[index]);
				Assert.AreEqual(expectedXp[index], gig.RewardXp, gigIds[index]);
				Assert.AreEqual(expectedDurations[index], gig.DurationMinutes, gigIds[index]);
				Assert.AreEqual(expectedEnergyCosts[index], gig.EnergyCost, gigIds[index]);
				Assert.AreEqual(Id(rankIds[index]), gig.RequiredRankId, gigIds[index]);
				Assert.AreEqual(expectedPcRatings[index], gig.MinPcRating, gigIds[index]);
				Assert.IsTrue(gig.RequiredSoftwareId.HasValue, gigIds[index]);
				Assert.AreEqual(Id(softwareIds[index]), gig.RequiredSoftwareId.Value, gigIds[index]);

				expectedElapsedMinutes += RestoreEnergy(state, restHandler, gig.EnergyCost, catalog);
				long minuteBefore = state.Clock.TotalMinutes;
				CommandResult result = handler.Handle(new PerformGigCommand(gig.Id, Guid.NewGuid()));

				Assert.IsTrue(result.Succeeded, result.ToString());
				Assert.AreEqual(gig.RewardMinor, result.MoneyDeltaMinor, gigIds[index]);
				Assert.AreEqual(gig.RewardXp, result.XpDelta, gigIds[index]);
				Assert.AreEqual(minuteBefore + gig.DurationMinutes, state.Clock.TotalMinutes, gigIds[index]);
				Assert.AreEqual(gig.DurationMinutes, result.MinuteAfter - minuteBefore, gigIds[index]);
				expectedMoney += gig.RewardMinor;
				expectedXpTotal += gig.RewardXp;
				expectedElapsedMinutes += gig.DurationMinutes;
			}

			Assert.AreEqual(startingMoney + expectedMoney, state.Character.MoneyMinor);
			Assert.AreEqual(startingXp + expectedXpTotal, state.Character.Xp);
			Assert.AreEqual(startingMinute + expectedElapsedMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(22, state.Character.Satiety);
			FinancialJournalSnapshot journal = state.FinancialJournal.Capture();
			Assert.AreEqual(gigIds.Length, journal.Entries.Count);

			for (int index = 0; index < journal.Entries.Count; index++)
			{
				Assert.AreEqual(FinancialTransactionType.Income, journal.Entries[index].Type);
				Assert.AreEqual(expectedRewards[index], journal.Entries[index].WalletDeltaCents);
			}
		}

		[Test]
		public void Handle_GigWithUnpaidRent_ReportsShortfall()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				pcRating: 25,
				completedCourses: new[] { "classic.course.basics" },
				ownedSoftware: new[] { "classic.software.ide" },
				catalog: catalog);
			SetRankForRequirementTest(state, catalog, 4);
			GigDefinition gig = catalog.Gigs.Get(Id("classic.gig.08"));
			long rentDueMinute = state.Clock.TotalMinutes + gig.DurationMinutes;
			state.Housing.SetAddress(ContentId.Create("classic.housing.02"), state.Character.MoneyMinor + 1, rentDueMinute);
			GigWorkCommandHandler handler = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				housing: catalog.Housing);

			CommandResult result = handler.Handle(new PerformGigCommand(gig.Id, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.IsTrue(result.UnpaidRent.HasValue);
			Assert.AreEqual(1, result.UnpaidRent.Value.ShortfallMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
		}

		[Test]
		public void Handle_CoursesUnlockMiddleGigsThroughTheirRequiredRanks()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(Id("classic.course.csharp"));
			GameState state = CreateCharacter(
				completedCourses: new[] { "classic.course.basics", "classic.course.python" },
				ownedSoftware: new[] { "classic.software.ide", "classic.software.testing", "classic.software.server" },
				catalog: catalog);
			CoursePurchaseResult purchaseResult = state.Courses.Purchase(course.Id, state.Character.Wallet, out long courseMoneyDeltaMinor);
			Assert.AreEqual(CoursePurchaseResult.Purchased, purchaseResult);
			Assert.AreEqual(-course.CostMinor, courseMoneyDeltaMinor);
			state.Courses.Restore(new CourseSnapshot(
				new[] { course.Id },
				new[] { new CourseProgressSnapshot(course.Id, 60) }));
			PromoteToRank(state, catalog, 4);
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			CourseStudyCommandHandler courseHandler = new CourseStudyCommandHandler(state, catalog.Courses);
			CommandResult rankFiveGigBeforeCourse = handler.Handle(new PerformGigCommand(Id("classic.gig.10"), Guid.NewGuid()));

			Assert.AreEqual(RequirementFailure.RankTooLow, rankFiveGigBeforeCourse.Failure);
			Assert.AreEqual(RequirementFailure.CourseMissing, Promote(state, catalog, 5).Failure);

			CommandResult completion = courseHandler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));

			Assert.IsTrue(completion.Succeeded, completion.ToString());
			CollectionAssert.Contains(state.Career.CompletedCourseIds, course.Id);
			Assert.IsTrue(Promote(state, catalog, 5).Succeeded);
			Assert.IsTrue(handler.Handle(new PerformGigCommand(Id("classic.gig.10"), Guid.NewGuid())).Succeeded);
			Assert.AreEqual(RequirementFailure.CourseMissing, Promote(state, catalog, 6).Failure);
			Assert.AreEqual(RequirementFailure.RankTooLow, handler.Handle(new PerformGigCommand(Id("classic.gig.13"), Guid.NewGuid())).Failure);

			state.Career.RecordCourseCompletion(Id("classic.course.sql"));
			Assert.IsTrue(Promote(state, catalog, 6).Succeeded);
			Assert.IsTrue(handler.Handle(new PerformGigCommand(Id("classic.gig.13"), Guid.NewGuid())).Succeeded);
		}

		[TestCase(25, 15, 20, RequirementFailure.None)]
		[TestCase(24, 15, 20, RequirementFailure.PcRatingTooLow)]
		[TestCase(25, 14, 20, RequirementFailure.EnergyTooLow)]
		[TestCase(25, 15, 19, RequirementFailure.SatietyTooLow)]
		public void Handle_GigAtPcEnergyAndSatietyBoundaries_ReportsExpectedResult(
			int pcRating,
			int energy,
			int satiety,
			RequirementFailure expectedFailure)
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				pcRating,
				energy,
				satiety,
				new[] { "classic.course.basics" },
				new[] { "classic.software.ide" },
				catalog);
			SetRankForRequirementTest(state, catalog, 4);
			GigDefinition gig = catalog.Gigs.Get(Id("classic.gig.08"));
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			long moneyBefore = state.Character.MoneyMinor;
			long xpBefore = state.Character.Xp;
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = handler.Handle(new PerformGigCommand(gig.Id, Guid.NewGuid()));

			if (expectedFailure == RequirementFailure.None)
			{
				Assert.IsTrue(result.Succeeded, result.ToString());
				Assert.AreEqual(gig.DurationMinutes, state.Clock.TotalMinutes - minuteBefore);
				Assert.AreEqual(gig.RewardMinor, state.Character.MoneyMinor - moneyBefore);
				Assert.AreEqual(gig.RewardXp, state.Character.Xp - xpBefore);
			}
			else
			{
				Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
				Assert.AreEqual(expectedFailure, result.Failure);
				Assert.AreEqual(moneyBefore, state.Character.MoneyMinor);
				Assert.AreEqual(xpBefore, state.Character.Xp);
				Assert.AreEqual(minuteBefore, state.Clock.TotalMinutes);
				Assert.AreEqual(energy, state.Character.Energy);
				Assert.AreEqual(satiety, state.Character.Satiety);
			}
		}

		[Test]
		public void Handle_MissingSoftware_RefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				completedCourses: new[] { "classic.course.basics" },
				catalog: catalog);
			SetRankForRequirementTest(state, catalog, 4);
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			long moneyBefore = state.Character.MoneyMinor;
			long xpBefore = state.Character.Xp;
			long minuteBefore = state.Clock.TotalMinutes;

			CommandResult result = handler.Handle(new PerformGigCommand(Id("classic.gig.08"), Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.SoftwareMissing, result.Failure);
			Assert.AreEqual(moneyBefore, state.Character.MoneyMinor);
			Assert.AreEqual(xpBefore, state.Character.Xp);
			Assert.AreEqual(minuteBefore, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_ReplayedOperation_DoesNotGrantGigRewardTwice()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				completedCourses: new[] { "classic.course.basics" },
				ownedSoftware: new[] { "classic.software.ide" },
				catalog: catalog);
			SetRankForRequirementTest(state, catalog, 4);
			GigDefinition gig = catalog.Gigs.Get(Id("classic.gig.08"));
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			PerformGigCommand command = new PerformGigCommand(gig.Id, Guid.NewGuid());

			CommandResult first = handler.Handle(command);
			long moneyAfterFirst = state.Character.MoneyMinor;
			long xpAfterFirst = state.Character.Xp;
			long minuteAfterFirst = state.Clock.TotalMinutes;
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(first.Succeeded, first.ToString());
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(moneyAfterFirst, state.Character.MoneyMinor);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(minuteAfterFirst, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_UnknownGig_IsRefused()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(catalog: catalog);
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);

			CommandResult result = handler.Handle(new PerformGigCommand(Id("classic.gig.99"), Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.UnknownGig, result.Status);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public async Task AutoSave_SuccessfulGig_SavesCommittedState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				completedCourses: new[] { "classic.course.basics" },
				ownedSoftware: new[] { "classic.software.ide" },
				catalog: catalog);
			SetRankForRequirementTest(state, catalog, 4);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 1, 1));
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			CapturingSavePort savePort = new CapturingSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			GigDefinition gig = catalog.Gigs.Get(Id("classic.gig.08"));

			AutoSaveCommandTicket ticket = service.Begin(session, handler, new PerformGigCommand(gig.Id, Guid.NewGuid()));
			await ticket.SaveTask;

			Assert.IsTrue(ticket.CommandResult.Succeeded, ticket.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, await ticket.SaveTask);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(state.Character.Xp, savePort.SavedData.Character.Xp);
			Assert.AreEqual(state.Character.MoneyMinor, savePort.SavedData.Character.Money.Cents);
			Assert.AreEqual(state.Clock.TotalMinutes, savePort.SavedData.TotalMinutes);
		}

		[Test]
		public async Task AutoSave_RefusedGig_DoesNotSave()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateCharacter(
				completedCourses: new[] { "classic.course.basics" },
				catalog: catalog);
			SetRankForRequirementTest(state, catalog, 4);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 1, 1));
			GigWorkCommandHandler handler = new GigWorkCommandHandler(state, catalog.Gigs, catalog.Ranks);
			CapturingSavePort savePort = new CapturingSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			AutoSaveCommandTicket ticket = service.Begin(
				session,
				handler,
				new PerformGigCommand(Id("classic.gig.08"), Guid.NewGuid()));

			Assert.AreEqual(RequirementFailure.SoftwareMissing, ticket.CommandResult.Failure);
			Assert.IsFalse((await ticket.SaveTask).HasValue);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}
	}
}