using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using CareerXP.Presentation;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CareerProgressionPathTests
	{
		private const int MaximumWorkCommandCount = 2000;
		private const int MinimumSatietyForWork = 30;
		private const long StrategySeed = 20261219L;
		private const int GigStrategyWorkCommandCount = 20;
		private const double DefaultDecisionSeconds = 6d;
		private const double GigCommandShare = 0.7d;

		private enum SimulationStrategy
		{
			CareerProgression,
			GigIncome,
			BusinessInvestment
		}

		private sealed class RunMetrics
		{
			private readonly HashSet<string> _incomeOperationIds = new HashSet<string>(StringComparer.Ordinal);
			private readonly Dictionary<string, long> _milestoneMinutes = new Dictionary<string, long>(StringComparer.Ordinal);
			private readonly Dictionary<string, double> _milestoneSeconds = new Dictionary<string, double>(StringComparer.Ordinal);
			private readonly long _startingMinute;
			private readonly double _decisionSeconds;
			private readonly BusinessIncomeCommandHandler _businessIncome;
			private double _pendingSeconds;
			private long _observedMinute;

			public RunMetrics(long startingMinute, double decisionSeconds = DefaultDecisionSeconds, BusinessIncomeCommandHandler businessIncome = null)
			{
				_startingMinute = startingMinute;
				_decisionSeconds = decisionSeconds;
				_observedMinute = startingMinute;
				_businessIncome = businessIncome;
			}

			public WorldBalanceProbe World { get; set; }

			public double RealSeconds { get; private set; }

			public double GetCommandSeconds(long gameMinutes)
			{
				return gameMinutes > 0
					? _decisionSeconds + ActivityRunner.GetSeconds(checked((int)gameMinutes))
					: _decisionSeconds;
			}

			public void ApplyBusinessIncome()
			{
				int milliseconds = (int)Math.Round(_pendingSeconds * 1000d);
				_pendingSeconds = 0d;

				if (_businessIncome != null)
				{
					_businessIncome.Advance(milliseconds);
				}
			}

			public long IncomeMinor { get; private set; }
			public int DeadEndCount { get; private set; }

			public void RecordDeadEnd()
			{
				DeadEndCount++;
			}

			public void RecordMilestone(string milestone, GameState state)
			{
				if (_milestoneMinutes.ContainsKey(milestone))
				{
					return;
				}

				_milestoneMinutes.Add(milestone, state.Clock.TotalMinutes - _startingMinute);
				_milestoneSeconds.Add(milestone, RealSeconds);
			}

			public string DescribeMilestones()
			{
				string[] milestoneNames = { "first_order", "first_upgrade", "junior", "first_business", "expert", "corporation" };
				List<string> descriptions = new List<string>();

				for (int index = 0; index < milestoneNames.Length; index++)
				{
					if (_milestoneMinutes.TryGetValue(milestoneNames[index], out long elapsedMinutes))
					{
						descriptions.Add(string.Format(CultureInfo.InvariantCulture, "{0}_minutes={1}/real={2:F1}", milestoneNames[index], elapsedMinutes, _milestoneSeconds[milestoneNames[index]] / 60d));
					}
					else
					{
						descriptions.Add(milestoneNames[index] + "=not_reached");
					}
				}

				return string.Join(", ", descriptions);
			}

			public void Observe(GameState state)
			{
				double commandSeconds = GetCommandSeconds(state.Clock.TotalMinutes - _observedMinute);
				_observedMinute = state.Clock.TotalMinutes;
				RealSeconds += commandSeconds;
				_pendingSeconds += commandSeconds;

				IReadOnlyList<FinancialTransactionSnapshot> entries = state.FinancialJournal.Capture().Entries;

				for (int index = 0; index < entries.Count; index++)
				{
					FinancialTransactionSnapshot entry = entries[index];

					if (!_incomeOperationIds.Add(entry.OperationId)
						|| entry.Type != FinancialTransactionType.Income && entry.Type != FinancialTransactionType.Interest)
					{
						continue;
					}

					long walletIncomeMinor = Math.Max(0, entry.WalletDeltaCents);
					long depositIncomeMinor = Math.Max(0, entry.DepositDeltaCents);
					IncomeMinor = checked(IncomeMinor + walletIncomeMinor + depositIncomeMinor);
				}
			}
		}

		private sealed class GameDataTextSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string relativePath = path.Replace('/', Path.DirectorySeparatorChar);
				string fullPath = Path.Combine(GameDataRoot, relativePath);

				return Task.FromResult(File.ReadAllText(fullPath, Encoding.UTF8));
			}
		}

		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		[Test]
		public async Task CareerRequirements_MapToDocumentedCourseIds()
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			await sessionFactory.CreateNewAsync(20261219);
			ClassicCatalog catalog = catalogProvider.Catalog;

			AssertRequiredCourse(catalog, "classic.rank.02", "classic.course.basics");
			AssertRequiredCourse(catalog, "classic.rank.03", "classic.course.python");
			AssertRequiredCourse(catalog, "classic.rank.05", "classic.course.csharp");
			AssertRequiredCourse(catalog, "classic.rank.06", "classic.course.sql");
			AssertRequiredCourse(catalog, "classic.rank.07", "classic.course.cpp");
			AssertRequiredCourse(catalog, "classic.rank.08", "classic.course.management");
			AssertRequiredCourse(catalog, "classic.rank.09", "classic.course.algorithms");
			Assert.IsFalse(catalog.Ranks.Get(ContentId.Create("classic.rank.01")).RequiredCourseId.HasValue);
			Assert.IsFalse(catalog.Ranks.Get(ContentId.Create("classic.rank.04")).RequiredCourseId.HasValue);
			Assert.IsFalse(catalog.Ranks.Get(ContentId.Create("classic.rank.10")).RequiredCourseId.HasValue);
		}

		[Test]
		public async Task VerticalSlice_NewGameWorkStudyFoodSleepContinue_RestoresSameState()
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(new InMemorySavePort());
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			GameSessionLifecycleService newGameLifecycle = new GameSessionLifecycleService(new GameSession(), sessionFactory, savePort, autoSave);
			GameSessionLifecycleService continueLifecycle = null;

			try
			{
				SessionTransitionResult started = await newGameLifecycle.StartNewAsync(StrategySeed);
				Assert.AreEqual(SessionTransitionStatus.Succeeded, started.Status);
				GameSession session = started.Session;
				GameState state = session.State;
				ClassicCatalog catalog = catalogProvider.Catalog;
				ActionCommandHandler actionHandler = new ActionCommandHandler(
					state,
					catalog.Actions,
					presets: catalog.Presets,
					rest: catalog.Rest,
					housing: catalog.Housing,
					transports: catalog.Transports);
				GigWorkCommandHandler gigHandler = new GigWorkCommandHandler(
					state,
					catalog.Gigs,
					catalog.Ranks,
					transports: catalog.Transports,
					housing: catalog.Housing);
				CoursePurchaseCommandHandler coursePurchaseHandler = new CoursePurchaseCommandHandler(state, catalog.Courses);
				CourseStudyCommandHandler courseStudyHandler = new CourseStudyCommandHandler(
					state,
					catalog.Courses,
					housing: catalog.Housing,
					transports: catalog.Transports);
				ActionQueryService actionQuery = new ActionQueryService(
					state,
					catalog.Actions,
					catalog.Rest,
					catalog.Housing,
					catalog.Transports);
				ContentId courseId = ContentId.Create("classic.course.basics");

				AutoSaveCommandResult work = await autoSave.HandleAsync(
					session,
					gigHandler,
					new PerformGigCommand(ContentId.Create("classic.gig.01"), CreateOperationId(1)));
				AssertSuccessfulSave(work);
				Assert.AreEqual(1200, work.CommandResult.MoneyDeltaMinor);
				Assert.AreEqual(10, work.CommandResult.XpDelta);

				AutoSaveCommandResult coursePurchase = await autoSave.HandleAsync(
					session,
					coursePurchaseHandler,
					new CoursePurchaseCommand(courseId, CreateOperationId(2)));
				AssertSuccessfulSave(coursePurchase);

				AutoSaveCommandResult study = await autoSave.HandleAsync(
					session,
					courseStudyHandler,
					new CourseStudyCommand(courseId, CreateOperationId(3)));
				AssertSuccessfulSave(study);
				Assert.AreEqual(12, study.CommandResult.XpDelta);

				ContentId foodAidId = ContentId.Create("classic.action.food_aid");
				int satietyBeforeFood = state.Character.Satiety;
				AutoSaveCommandResult food = await autoSave.HandleAsync(
					session,
					actionHandler,
					new PerformActionCommand(foodAidId, GetEffectiveActionDuration(actionQuery, foodAidId), CreateOperationId(4)));
				AssertSuccessfulSave(food);
				Assert.Greater(state.Character.Satiety, satietyBeforeFood);

				ContentId sleepId = ContentId.Create("classic.rest.2");
				int energyBeforeSleep = state.Character.Energy;
				AutoSaveCommandResult sleep = await autoSave.HandleAsync(
					session,
					actionHandler,
					new PerformActionCommand(sleepId, GetEffectiveActionDuration(actionQuery, sleepId), CreateOperationId(5)));
				AssertSuccessfulSave(sleep);
				Assert.Greater(state.Character.Energy, energyBeforeSleep);

				GameSessionSaveData expected = session.CaptureSaveData();
				Assert.Greater(expected.Character.Xp, 0);
				Assert.Greater(expected.TotalMinutes, 480);
				Assert.AreEqual(1, expected.FinancialJournal.Entries.Count);
				Assert.AreEqual(1, expected.Courses.StudyProgress.Count);
				Assert.AreEqual(60, expected.Courses.StudyProgress[0].RemainingMinutes);

				newGameLifecycle.Dispose();
				continueLifecycle = new GameSessionLifecycleService(new GameSession(), sessionFactory, savePort, autoSave);
				SessionTransitionResult continued = await continueLifecycle.ContinueAsync();

				Assert.AreEqual(SessionTransitionStatus.Succeeded, continued.Status);
				Assert.AreNotSame(session, continued.Session);
				Assert.IsTrue(session.IsDisposed);
				AssertVerticalSliceSaveDataEqual(expected, continued.Session.CaptureSaveData());
			}
			finally
			{
				continueLifecycle?.Dispose();
				newGameLifecycle.Dispose();
			}
		}

		[Test]
		public async Task Progression_RealCommandsReachRankTen()
		{
			string report = await RunCareerPath(false, StrategySeed);
			Assert.Pass(report);
		}

		[Test, Explicit("Long late-game balance probe using the real command handlers")]
		public async Task LateGame_RealCommandsReachCorporationWithoutInjectedFunds()
		{
			List<string> reports = new List<string>();

			foreach (bool includeLateGame in new[] { false, true })
			{
				foreach (double decisionSeconds in new[] { 2d, DefaultDecisionSeconds, 12d })
				{
					reports.Add(await RunCareerPath(includeLateGame, StrategySeed, decisionSeconds));
				}
			}

			Assert.Pass(string.Join(Environment.NewLine, reports));
		}

		[Test, Explicit("Long headless strategy simulation using the real command handlers")]
		public async Task BalanceStrategies_IdenticalSeedProducesRepeatableReports()
		{
			SimulationStrategy[] strategies = new[]
			{
				SimulationStrategy.CareerProgression,
				SimulationStrategy.GigIncome,
				SimulationStrategy.BusinessInvestment
			};
			List<string> reports = new List<string>();

			for (int index = 0; index < strategies.Length; index++)
			{
				string firstReport = await RunStrategy(strategies[index], StrategySeed);
				string secondReport = await RunStrategy(strategies[index], StrategySeed);

				Assert.AreEqual(firstReport, secondReport, strategies[index].ToString());
				StringAssert.Contains("deadEnds=0", firstReport);
				StringAssert.Contains("milestones=", firstReport);
				reports.Add(firstReport);
			}

			Assert.Pass(string.Join(Environment.NewLine, reports));
		}

		[Test, Explicit("Long living world balance probe using the real command handlers")]
		public async Task LivingWorld_StrategiesReachGoalsOnSeveralSeeds()
		{
			List<string> reports = new List<string>();

			foreach (long seed in new[] { 1L, 1970L, StrategySeed })
			{
				foreach (WorldBalanceProbe.ChoiceGoal goal in new[] { WorldBalanceProbe.ChoiceGoal.Money, WorldBalanceProbe.ChoiceGoal.Experience })
				{
					foreach (bool includeLateGame in new[] { false, true })
					{
						string report = await RunCareerPath(includeLateGame, seed, DefaultDecisionSeconds, goal);
						StringAssert.Contains("deadEnds=0", report);
						reports.Add(goal + ": " + report);
					}
				}
			}

			Assert.Pass(string.Join(Environment.NewLine, reports));
		}

		private static Task<string> RunStrategy(SimulationStrategy strategy, long seed)
		{
			switch (strategy)
			{
				case SimulationStrategy.CareerProgression:
					return RunCareerPath(false, seed);
				case SimulationStrategy.GigIncome:
					return RunGigIncomeStrategy(seed);
				case SimulationStrategy.BusinessInvestment:
					return RunCareerPath(true, seed);
				default:
					throw new ArgumentOutOfRangeException(nameof(strategy), strategy, null);
			}
		}

		private static async Task<string> RunCareerPath(
			bool includeLateGame,
			long seed,
			double decisionSeconds = DefaultDecisionSeconds,
			WorldBalanceProbe.ChoiceGoal? choiceGoal = null)
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionState session = await sessionFactory.CreateNewAsync(seed);
			ClassicCatalog catalog = catalogProvider.Catalog;
			GameState state = session.State;
			long startingMinute = state.Clock.TotalMinutes;
			RunMetrics metrics = new RunMetrics(
				startingMinute,
				decisionSeconds,
				new BusinessIncomeCommandHandler(state, catalog.Businesses));

			if (choiceGoal.HasValue)
			{
				metrics.World = await WorldBalanceProbe.CreateAsync(source, state, catalog.Ranks, seed, choiceGoal.Value);
			}

			ActionCommandHandler actionHandler = new ActionCommandHandler(
				state,
				catalog.Actions,
				presets: catalog.Presets,
				rest: catalog.Rest,
				housing: catalog.Housing,
				transports: catalog.Transports);
			GigWorkCommandHandler gigHandler = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				transports: catalog.Transports,
				housing: catalog.Housing,
				market: metrics.World?.Market);
			CoursePurchaseCommandHandler coursePurchaseHandler = new CoursePurchaseCommandHandler(state, catalog.Courses);
			CourseStudyCommandHandler courseStudyHandler = new CourseStudyCommandHandler(state, catalog.Courses);
			PcEquipmentTradeCommandHandler equipmentTradeHandler = new PcEquipmentTradeCommandHandler(state, catalog.Equipment);
			SoftwarePurchaseCommandHandler softwarePurchaseHandler = new SoftwarePurchaseCommandHandler(state, catalog.Software);
			TournamentPlayCommandHandler tournamentHandler = new TournamentPlayCommandHandler(state, catalog.Tournaments, catalog.QuizQuestions);
			PromotionCommandHandler promotionHandler = new PromotionCommandHandler(state, catalog.Ranks);
			BusinessPurchaseCommandHandler businessPurchaseHandler = new BusinessPurchaseCommandHandler(state, catalog.Businesses, catalog.Ranks);
			BusinessUpgradeCommandHandler businessUpgradeHandler = new BusinessUpgradeCommandHandler(state, catalog.Businesses);

			Assert.AreEqual("classic.rank.01", state.Career.CurrentRankId.Value);

			CareerRankDefinition rankTwo = catalog.Ranks.Get(ContentId.Create("classic.rank.02"));
			EarnExperienceUntil(state, catalog, gigHandler, actionHandler, rankTwo.XpRequired, metrics);

			long moneyBeforeMissingCourse = state.Character.MoneyMinor;
			long xpBeforeMissingCourse = state.Character.Xp;
			long minuteBeforeMissingCourse = state.Clock.TotalMinutes;
			CommandResult missingCourse = promotionHandler.Handle(new PromoteCareerCommand(rankTwo.Id, Guid.NewGuid()));
			metrics.Observe(state);

			Assert.AreEqual(CommandStatus.RequirementNotMet, missingCourse.Status);
			Assert.AreEqual(RequirementFailure.CourseMissing, missingCourse.Failure);
			Assert.AreEqual("classic.rank.01", state.Career.CurrentRankId.Value);
			Assert.AreEqual(moneyBeforeMissingCourse, state.Character.MoneyMinor);
			Assert.AreEqual(xpBeforeMissingCourse, state.Character.Xp);
			Assert.AreEqual(minuteBeforeMissingCourse, state.Clock.TotalMinutes);

			CompleteCourse(
				ContentId.Create("classic.course.basics"),
				state,
				catalog,
				gigHandler,
				actionHandler,
				coursePurchaseHandler,
				courseStudyHandler,
				metrics);
			Promote(promotionHandler, state, rankTwo, metrics);

			for (int rankNumber = 3; rankNumber <= 10; rankNumber++)
			{
				ContentId rankId = ContentId.Create("classic.rank." + rankNumber.ToString("00", CultureInfo.InvariantCulture));
				CareerRankDefinition targetRank = catalog.Ranks.Get(rankId);

				Assert.AreEqual(rankNumber - 1, catalog.Ranks.Get(state.Career.CurrentRankId).Rank);

				if (targetRank.Rank == 3)
				{
					EarnExperienceUntil(state, catalog, gigHandler, actionHandler, targetRank.XpRequired, metrics);

					long rankThreeMoneyBeforeMissingCourse = state.Character.MoneyMinor;
					long rankThreeXpBeforeMissingCourse = state.Character.Xp;
					long rankThreeMinuteBeforeMissingCourse = state.Clock.TotalMinutes;
					CommandResult rankThreeMissingCourse = promotionHandler.Handle(new PromoteCareerCommand(targetRank.Id, Guid.NewGuid()));
					metrics.Observe(state);

					Assert.AreEqual(CommandStatus.RequirementNotMet, rankThreeMissingCourse.Status);
					Assert.AreEqual(RequirementFailure.CourseMissing, rankThreeMissingCourse.Failure);
					Assert.AreEqual("classic.rank.02", state.Career.CurrentRankId.Value);
					Assert.AreEqual(rankThreeMoneyBeforeMissingCourse, state.Character.MoneyMinor);
					Assert.AreEqual(rankThreeXpBeforeMissingCourse, state.Character.Xp);
					Assert.AreEqual(rankThreeMinuteBeforeMissingCourse, state.Clock.TotalMinutes);
				}

				if (targetRank.RequiredCourseId.HasValue)
				{
					CompleteCourse(
						targetRank.RequiredCourseId.Value,
						state,
						catalog,
						gigHandler,
						actionHandler,
						coursePurchaseHandler,
						courseStudyHandler,
						metrics);
				}

				EnsurePcRating(
					targetRank.MinPcRating,
					state,
					catalog,
					gigHandler,
					actionHandler,
					equipmentTradeHandler,
					metrics);
				EarnExperienceUntil(state, catalog, gigHandler, actionHandler, targetRank.XpRequired, metrics);

				if (targetRank.TournamentWinsRequired > state.Career.TournamentWins)
				{
					long moneyBeforeMissingWin = state.Character.MoneyMinor;
					long xpBeforeMissingWin = state.Character.Xp;
					long minuteBeforeMissingWin = state.Clock.TotalMinutes;
					CommandResult missingWin = promotionHandler.Handle(new PromoteCareerCommand(targetRank.Id, Guid.NewGuid()));
					metrics.Observe(state);

					Assert.AreEqual(CommandStatus.RequirementNotMet, missingWin.Status);
					Assert.AreEqual(RequirementFailure.TournamentWinsTooLow, missingWin.Failure);
					Assert.AreEqual("classic.rank.09", state.Career.CurrentRankId.Value);
					Assert.AreEqual(moneyBeforeMissingWin, state.Character.MoneyMinor);
					Assert.AreEqual(xpBeforeMissingWin, state.Character.Xp);
					Assert.AreEqual(minuteBeforeMissingWin, state.Clock.TotalMinutes);

					WinTournament(state, catalog, tournamentHandler, metrics);
				}

				Promote(promotionHandler, state, targetRank, metrics);

				if (includeLateGame)
				{
					PurchaseUnlockedCorporationBusinesses(state, catalog, gigHandler, actionHandler, businessPurchaseHandler, metrics);
					InvestInBusinesses(state, catalog, businessPurchaseHandler, businessUpgradeHandler, metrics);
				}

				if (targetRank.Rank == 3)
				{
					EnsureSoftwareOwned(
						ContentId.Create("classic.software.editor"),
						state,
						catalog,
						gigHandler,
						actionHandler,
						softwarePurchaseHandler,
						metrics);
				}

				if (targetRank.Rank == 5)
				{
					EnsureSoftwareOwned(
						ContentId.Create("classic.software.ide"),
						state,
						catalog,
						gigHandler,
						actionHandler,
						softwarePurchaseHandler,
						metrics);
					EnsureSoftwareOwned(
						ContentId.Create("classic.software.testing"),
						state,
						catalog,
						gigHandler,
						actionHandler,
						softwarePurchaseHandler,
						metrics);
				}

				if (targetRank.Rank == 6)
				{
					EnsureAllSoftwareOwned(state, catalog, gigHandler, actionHandler, softwarePurchaseHandler, metrics);
				}
			}

			Assert.AreEqual("classic.rank.10", state.Career.CurrentRankId.Value);
			Assert.GreaterOrEqual(state.Character.Xp, catalog.Ranks.Get(state.Career.CurrentRankId).XpRequired);
			Assert.AreEqual(85, state.PcRating);
			Assert.AreEqual(1, state.Career.TournamentWins);

			if (includeLateGame)
			{
				OpenCorporationCommandHandler corporationHandler = new OpenCorporationCommandHandler(state, catalog.CorporationRequirements);

				while (state.Character.MoneyMinor < catalog.CorporationRequirements.MinimumCapitalMinor)
				{
					Assert.Less(state.Log.TotalRecorded, MaximumWorkCommandCount, "The corporation capital took too many commands");
					InvestInBusinesses(state, catalog, businessPurchaseHandler, businessUpgradeHandler, metrics);
					PerformBestAvailableGig(state, catalog, gigHandler, actionHandler, true, metrics);
				}

				CommandResult corporationResult = corporationHandler.Handle(new OpenCorporationCommand(Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(corporationResult.Succeeded, corporationResult.ToString());
				Assert.IsTrue(state.Corporation.IsCreated);
				Assert.GreaterOrEqual(state.Character.MoneyMinor + state.Bank.DepositBalance.Cents, catalog.CorporationRequirements.MinimumCapitalMinor);
				Assert.GreaterOrEqual(state.Businesses.OwnedBusinesses.Count, 3);
				metrics.RecordMilestone("corporation", state);
			}

			long elapsedMinutes = state.Clock.TotalMinutes - startingMinute;
			long availableCapitalMinor = checked(state.Character.MoneyMinor + state.Bank.DepositBalance.Cents);
			Assert.Greater(elapsedMinutes, 0);
			Assert.Greater(metrics.IncomeMinor, 0);

			return string.Format(
				CultureInfo.InvariantCulture,
				"Strategy report: seed={0}; strategy={1}; elapsedGameMinutes={2}; commandCount={3}; cumulativeIncomeMinor={4}; availableCapitalMinor={5}; ownedBusinesses={6}; deadEnds={7}; milestones={8}; decisionSeconds={9}; realMinutes={10:F1}",
				seed,
				includeLateGame ? "business_investment" : "career_progression",
				elapsedMinutes,
				state.Log.TotalRecorded,
				metrics.IncomeMinor,
				availableCapitalMinor,
				state.Businesses.OwnedBusinesses.Count,
				metrics.DeadEndCount,
				metrics.DescribeMilestones(),
				decisionSeconds,
				metrics.RealSeconds / 60d);
		}

		private static async Task<string> RunGigIncomeStrategy(long seed)
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionState session = await sessionFactory.CreateNewAsync(seed);
			ClassicCatalog catalog = catalogProvider.Catalog;
			GameState state = session.State;
			long startingMinute = state.Clock.TotalMinutes;
			RunMetrics metrics = new RunMetrics(startingMinute);
			ActionCommandHandler actionHandler = new ActionCommandHandler(
				state,
				catalog.Actions,
				presets: catalog.Presets,
				rest: catalog.Rest,
				housing: catalog.Housing,
				transports: catalog.Transports);
			GigWorkCommandHandler gigHandler = new GigWorkCommandHandler(
				state,
				catalog.Gigs,
				catalog.Ranks,
				transports: catalog.Transports,
				housing: catalog.Housing);

			int completedGigCommands = 0;

			for (int commandIndex = 0; commandIndex < GigStrategyWorkCommandCount; commandIndex++)
			{
				PerformBestAvailableGig(state, catalog, gigHandler, actionHandler, true, metrics);
				completedGigCommands++;
			}

			long elapsedMinutes = state.Clock.TotalMinutes - startingMinute;
			long availableCapitalMinor = checked(state.Character.MoneyMinor + state.Bank.DepositBalance.Cents);

			Assert.Greater(elapsedMinutes, 0);
			Assert.Greater(metrics.IncomeMinor, 0);
			Assert.AreEqual(GigStrategyWorkCommandCount, completedGigCommands);

			return string.Format(
				CultureInfo.InvariantCulture,
				"Strategy report: seed={0}; strategy=gig_income; completedGigCommands={1}; elapsedGameMinutes={2}; commandCount={3}; cumulativeIncomeMinor={4}; availableCapitalMinor={5}; ownedBusinesses={6}; deadEnds={7}; milestones={8}",
				seed,
				GigStrategyWorkCommandCount,
				elapsedMinutes,
				state.Log.TotalRecorded,
				metrics.IncomeMinor,
				availableCapitalMinor,
				state.Businesses.OwnedBusinesses.Count,
				metrics.DeadEndCount,
				metrics.DescribeMilestones());
		}

		private static void CompleteCourse(
			ContentId courseId,
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			CoursePurchaseCommandHandler coursePurchaseHandler,
			CourseStudyCommandHandler courseStudyHandler,
			RunMetrics metrics)
		{
			if (ContainsCourse(state.Career.CompletedCourseIds, courseId))
			{
				return;
			}

			CourseDefinition course = catalog.Courses.Get(courseId);

			if (!state.Courses.HasCourse(courseId))
			{
				EarnMoneyUntil(state, catalog, gigHandler, actionHandler, course.CostMinor, metrics);
				CommandResult purchase = coursePurchaseHandler.Handle(new CoursePurchaseCommand(courseId, Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(purchase.Succeeded, purchase.ToString());
			}

			int remainingMinutes = 0;

			while (state.Courses.TryGetRemainingMinutes(courseId, out remainingMinutes) && remainingMinutes > 0)
			{
				PrepareNeeds(state, catalog, actionHandler, 5, metrics);
				CommandResult study = courseStudyHandler.Handle(new CourseStudyCommand(courseId, Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(study.Succeeded, study.ToString());
			}

			Assert.IsTrue(ContainsCourse(state.Career.CompletedCourseIds, courseId), courseId.Value);
			Assert.AreEqual(0, remainingMinutes);
		}

		private static void EnsurePcRating(
			int minimumRating,
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			PcEquipmentTradeCommandHandler equipmentTradeHandler,
			RunMetrics metrics)
		{
			if (state.PcRating < minimumRating && state.PcRating < 25)
			{
				ActionDefinition upgrade = catalog.Actions.Get(ContentId.Create("classic.action.pc_upgrade_office"));
				EarnMoneyUntil(state, catalog, gigHandler, actionHandler, upgrade.CostMinor, metrics);
				CommandResult result = actionHandler.Handle(new PerformActionCommand(upgrade.Id, upgrade.DurationMinutes, Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(result.Succeeded, result.ToString());
				metrics.RecordMilestone("first_upgrade", state);
				Assert.AreEqual(25, state.PcRating);
			}

			if (state.PcRating < minimumRating && state.PcRating < 50)
			{
				PurchaseEquipmentTier(3, 50, state, catalog, gigHandler, actionHandler, equipmentTradeHandler, metrics);
			}

			if (state.PcRating < minimumRating && state.PcRating < 85)
			{
				PurchaseEquipmentTier(4, 85, state, catalog, gigHandler, actionHandler, equipmentTradeHandler, metrics);
			}

			Assert.GreaterOrEqual(state.PcRating, minimumRating);
		}

		private static void PurchaseEquipmentTier(
			int tier,
			int expectedRating,
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			PcEquipmentTradeCommandHandler equipmentTradeHandler,
			RunMetrics metrics)
		{
			HashSet<PcEquipmentSlot> purchasedSlots = new HashSet<PcEquipmentSlot>();

			foreach (PcEquipmentDefinition item in catalog.Equipment.All)
			{
				if (item.Tier != tier)
				{
					continue;
				}

				EarnMoneyUntil(state, catalog, gigHandler, actionHandler, item.PriceMinor, metrics);
				CommandResult purchase = equipmentTradeHandler.Handle(new PcEquipmentTradeCommand(
					PcEquipmentTradeKind.Purchase,
					item.Id,
					Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(purchase.Succeeded, purchase.ToString());
				metrics.RecordMilestone("first_upgrade", state);
				purchasedSlots.Add(item.Slot);
			}

			Assert.AreEqual(Enum.GetValues(typeof(PcEquipmentSlot)).Length, purchasedSlots.Count);
			Assert.AreEqual(expectedRating, state.PcRating);
		}

		private static void EnsureSoftwareOwned(
			ContentId softwareId,
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			SoftwarePurchaseCommandHandler softwarePurchaseHandler,
			RunMetrics metrics)
		{
			if (state.Software.HasSoftware(softwareId))
			{
				return;
			}

			SoftwareDefinition software = catalog.Software.Get(softwareId);
			EarnMoneyUntil(state, catalog, gigHandler, actionHandler, software.PriceMinor, metrics);
			CommandResult purchase = softwarePurchaseHandler.Handle(new SoftwarePurchaseCommand(softwareId, Guid.NewGuid()));
			metrics.Observe(state);

			Assert.IsTrue(purchase.Succeeded, purchase.ToString());
			Assert.IsTrue(state.Software.HasSoftware(softwareId));
		}

		private static void EnsureAllSoftwareOwned(
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			SoftwarePurchaseCommandHandler softwarePurchaseHandler,
			RunMetrics metrics)
		{
			foreach (SoftwareDefinition software in catalog.Software.All)
			{
				EnsureSoftwareOwned(software.Id, state, catalog, gigHandler, actionHandler, softwarePurchaseHandler, metrics);
			}
		}

		private static void EarnMoneyUntil(
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			long minimumBalance,
			RunMetrics metrics)
		{
			int workCommandCount = 0;

			while (state.Character.MoneyMinor < minimumBalance)
			{
				Assert.Less(workCommandCount++, MaximumWorkCommandCount, "The career path could not earn enough money from available gigs");
				PerformBestAvailableGig(state, catalog, gigHandler, actionHandler, true, metrics);
			}
		}

		private static void EarnExperienceUntil(
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			long minimumXp,
			RunMetrics metrics)
		{
			int workCommandCount = 0;

			while (state.Character.Xp < minimumXp)
			{
				Assert.Less(workCommandCount++, MaximumWorkCommandCount, "The career path could not earn enough XP from available gigs");
				PerformBestAvailableGig(state, catalog, gigHandler, actionHandler, false, metrics);
			}
		}

		private static void PerformBestAvailableGig(
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			bool prioritizeMoney,
			RunMetrics metrics)
		{
			GigDefinition gig = FindBestAvailableGig(state, catalog, prioritizeMoney, metrics.World?.Market);

			if (gig == null)
			{
				metrics.RecordDeadEnd();
			}

			Assert.IsNotNull(gig, "No career gig is available to progress the current state");
			PrepareNeeds(state, catalog, actionHandler, Math.Max(15, gig.EnergyCost), metrics);

			if (metrics.World != null)
			{
				GigDefinition refreshed = FindBestAvailableGig(state, catalog, prioritizeMoney, metrics.World.Market);

				while (refreshed.Id != gig.Id)
				{
					gig = refreshed;
					PrepareNeeds(state, catalog, actionHandler, Math.Max(15, gig.EnergyCost), metrics);
					refreshed = FindBestAvailableGig(state, catalog, prioritizeMoney, metrics.World.Market);
				}
			}

			CommandResult result = gigHandler.Handle(new PerformGigCommand(gig.Id, Guid.NewGuid()));
			metrics.Observe(state);

			Assert.IsTrue(result.Succeeded, result.ToString());
			metrics.RecordMilestone("first_order", state);
		}

		private static GigDefinition FindBestAvailableGig(GameState state, ClassicCatalog catalog, bool prioritizeMoney, WorldMarket market)
		{
			RequirementContext context = new RequirementContext(
				state.Character,
				catalog.Ranks,
				state.Career.CurrentRankId,
				state.Career.CompletedCourseIds,
				state.Software.OwnedSoftwareIds,
				state.PcRating,
				state.Career.TournamentWins);
			GigDefinition selected = null;

			foreach (GigDefinition gig in GetOffers(state, catalog, market))
			{
				RequirementResult requirement = RequirementEvaluator.Evaluate(RequirementEvaluator.ForGig(gig), context);

				if (!requirement.IsMet)
				{
					continue;
				}

				bool hasHigherValue = selected != null
					&& (prioritizeMoney
						? gig.RewardMinor > selected.RewardMinor || (gig.RewardMinor == selected.RewardMinor && gig.RewardXp > selected.RewardXp)
						: gig.RewardXp > selected.RewardXp || (gig.RewardXp == selected.RewardXp && gig.RewardMinor > selected.RewardMinor));

				if (selected == null || hasHigherValue)
				{
					selected = gig;
				}
			}

			return selected;
		}

		private static IEnumerable<GigDefinition> GetOffers(GameState state, ClassicCatalog catalog, WorldMarket market)
		{
			foreach (GigDefinition gig in catalog.Gigs.All)
			{
				yield return market == null ? gig : market.GetOffer(gig, state.Clock.TotalMinutes).Gig;
			}

			if (market == null)
			{
				yield break;
			}

			foreach (WorldGigOffer vacancy in market.GetVacancies(catalog.Ranks.Get(state.Career.CurrentRankId), state.Clock.TotalMinutes))
			{
				yield return vacancy.Gig;
			}
		}

		private static void PrepareNeeds(GameState state, ClassicCatalog catalog, ActionCommandHandler actionHandler, int minimumEnergy, RunMetrics metrics)
		{
			metrics.ApplyBusinessIncome();

			if (metrics.World != null && metrics.World.TryTakeChoice())
			{
				metrics.Observe(state);
			}

			while (state.Character.Energy < minimumEnergy)
			{
				PerformAction(actionHandler, catalog, "classic.rest.2", state, metrics);
			}

			while (state.Character.Satiety < MinimumSatietyForWork)
			{
				PerformAction(actionHandler, catalog, "classic.action.food_aid", state, metrics);
			}
		}

		private static void PerformAction(ActionCommandHandler actionHandler, ClassicCatalog catalog, string actionId, GameState state, RunMetrics metrics)
		{
			ActionDefinition action = catalog.Actions.Get(ContentId.Create(actionId));
			ActionQueryService actionQuery = new ActionQueryService(
				state,
				catalog.Actions,
				catalog.Rest,
				catalog.Housing,
				catalog.Transports);
			int effectiveDurationMinutes = action.DurationMinutes;
			bool foundEffectiveAction = false;

			foreach (ActionQueryResult actionResult in actionQuery.GetActions())
			{
				if (actionResult.ActionId != action.Id)
				{
					continue;
				}

				effectiveDurationMinutes = actionResult.DurationMinutes;
				foundEffectiveAction = true;
				break;
			}

			Assert.IsTrue(foundEffectiveAction, actionId);
			CommandResult result = actionHandler.Handle(new PerformActionCommand(action.Id, effectiveDurationMinutes, Guid.NewGuid()));
			metrics.Observe(state);

			Assert.IsTrue(result.Succeeded, result.ToString());
		}

		private static void WinTournament(GameState state, ClassicCatalog catalog, TournamentPlayCommandHandler tournamentHandler, RunMetrics metrics)
		{
			TournamentDefinition tournament = catalog.Tournaments.Get(ContentId.Create("classic.tournament.3"));
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (QuizQuestionDefinition question in catalog.QuizQuestions.All)
			{
				if (question.Difficulty == tournament.Difficulty && answers.Count < tournament.QuestionCount)
				{
					answers.Add(new TournamentAnswer(question.Id, question.CorrectIndex));
				}
			}

			Assert.AreEqual(tournament.QuestionCount, answers.Count);

			long moneyBefore = state.Character.MoneyMinor;
			long xpBefore = state.Character.Xp;
			TournamentPlayResult result = tournamentHandler.Handle(new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid()));
			metrics.Observe(state);

			Assert.IsTrue(result.Succeeded, result.CommandResult.ToString());
			Assert.IsTrue(result.Won);
			Assert.AreEqual(tournament.QuestionCount, result.CorrectAnswers);
			Assert.AreEqual(tournament.RewardMinor, state.Character.MoneyMinor - moneyBefore);
			Assert.AreEqual(tournament.RewardXp, state.Character.Xp - xpBefore);
		}

		private static void Promote(PromotionCommandHandler promotionHandler, GameState state, CareerRankDefinition targetRank, RunMetrics metrics)
		{
			CommandResult result = promotionHandler.Handle(new PromoteCareerCommand(targetRank.Id, Guid.NewGuid()));
			metrics.Observe(state);

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(targetRank.Id, state.Career.CurrentRankId);

			if (targetRank.Rank == 5)
			{
				metrics.RecordMilestone("junior", state);
			}

			if (targetRank.Rank == 10)
			{
				metrics.RecordMilestone("expert", state);
			}
		}

		private static Guid CreateOperationId(int value)
		{
			return Guid.Parse("00000000-0000-0000-0000-" + value.ToString("D12", CultureInfo.InvariantCulture));
		}

		private static int GetEffectiveActionDuration(ActionQueryService actionQuery, ContentId actionId)
		{
			foreach (ActionQueryResult result in actionQuery.GetActions())
			{
				if (result.ActionId == actionId)
				{
					return result.DurationMinutes;
				}
			}

			Assert.Fail("Action was missing from the projection: " + actionId.Value);

			return 0;
		}

		private static void AssertSuccessfulSave(AutoSaveCommandResult result)
		{
			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
		}

		private static void AssertVerticalSliceSaveDataEqual(GameSessionSaveData expected, GameSessionSaveData actual)
		{
			Assert.AreEqual(expected.ContentVersion, actual.ContentVersion);
			Assert.AreEqual(expected.GameSeed, actual.GameSeed);
			Assert.AreEqual(expected.TotalMinutes, actual.TotalMinutes);
			Assert.AreEqual(expected.RandomState, actual.RandomState);
			Assert.AreEqual(expected.PcRating, actual.PcRating);
			Assert.AreEqual(expected.Character.Money.Cents, actual.Character.Money.Cents);
			Assert.AreEqual(expected.Character.Xp, actual.Character.Xp);
			Assert.AreEqual(expected.Character.Karma, actual.Character.Karma);
			Assert.AreEqual(expected.Character.Satiety, actual.Character.Satiety);
			Assert.AreEqual(expected.Character.SatietyRemainder, actual.Character.SatietyRemainder);
			Assert.AreEqual(expected.Character.Energy, actual.Character.Energy);
			Assert.AreEqual(expected.Career.CurrentRankId, actual.Career.CurrentRankId);
			CollectionAssert.AreEqual(expected.Career.CompletedCourseIds, actual.Career.CompletedCourseIds);
			CollectionAssert.AreEqual(expected.Courses.OwnedCourseIds, actual.Courses.OwnedCourseIds);
			Assert.AreEqual(expected.Courses.HasStudyProgress, actual.Courses.HasStudyProgress);
			Assert.AreEqual(expected.Courses.StudyProgress.Count, actual.Courses.StudyProgress.Count);

			for (int index = 0; index < expected.Courses.StudyProgress.Count; index++)
			{
				Assert.AreEqual(expected.Courses.StudyProgress[index].CourseId, actual.Courses.StudyProgress[index].CourseId);
				Assert.AreEqual(expected.Courses.StudyProgress[index].RemainingMinutes, actual.Courses.StudyProgress[index].RemainingMinutes);
			}

			Assert.AreEqual(expected.FinancialJournal.Entries.Count, actual.FinancialJournal.Entries.Count);

			for (int index = 0; index < expected.FinancialJournal.Entries.Count; index++)
			{
				FinancialTransactionSnapshot expectedEntry = expected.FinancialJournal.Entries[index];
				FinancialTransactionSnapshot actualEntry = actual.FinancialJournal.Entries[index];
				Assert.AreEqual(expectedEntry.OperationId, actualEntry.OperationId);
				Assert.AreEqual(expectedEntry.Type, actualEntry.Type);
				Assert.AreEqual(expectedEntry.SourceKey, actualEntry.SourceKey);
				Assert.AreEqual(expectedEntry.Minute, actualEntry.Minute);
				Assert.AreEqual(expectedEntry.AmountCents, actualEntry.AmountCents);
				Assert.AreEqual(expectedEntry.WalletDeltaCents, actualEntry.WalletDeltaCents);
				Assert.AreEqual(expectedEntry.DepositDeltaCents, actualEntry.DepositDeltaCents);
			}

			CollectionAssert.AreEqual(expected.ProcessedOperationIds, actual.ProcessedOperationIds);
		}

		private static void PurchaseUnlockedCorporationBusinesses(
			GameState state,
			ClassicCatalog catalog,
			GigWorkCommandHandler gigHandler,
			ActionCommandHandler actionHandler,
			BusinessPurchaseCommandHandler businessPurchaseHandler,
			RunMetrics metrics)
		{
			int currentRank = catalog.Ranks.Get(state.Career.CurrentRankId).Rank;
			int visited = 0;

			foreach (BusinessDefinition business in catalog.Businesses.All)
			{
				if (visited++ >= catalog.CorporationRequirements.MinimumBusinessCount)
				{
					return;
				}

				if (state.Businesses.Owns(business.Id) || catalog.Ranks.Get(business.RequiredRankId).Rank > currentRank)
				{
					continue;
				}

				EarnMoneyUntil(state, catalog, gigHandler, actionHandler, business.SetupCostMinor, metrics);
				CommandResult purchase = businessPurchaseHandler.Handle(new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(purchase.Succeeded, purchase.ToString());
				metrics.RecordMilestone("first_business", state);
			}
		}

		private static void InvestInBusinesses(
			GameState state,
			ClassicCatalog catalog,
			BusinessPurchaseCommandHandler purchaseHandler,
			BusinessUpgradeCommandHandler upgradeHandler,
			RunMetrics metrics)
		{
			long targetMinor = catalog.CorporationRequirements.MinimumCapitalMinor;
			GigDefinition gig = FindBestAvailableGig(state, catalog, true, metrics.World?.Market);
			double gigPerMinuteMinor = gig.RewardMinor * 60d / metrics.GetCommandSeconds(gig.DurationMinutes) * GigCommandShare;

			while (true)
			{
				BusinessProjection projection = new BusinessProjectionQueryService(state, catalog.Businesses, catalog.Ranks).GetProjection();
				double currentRate = projection.OwnedNetPerMinuteMinor + gigPerMinuteMinor;
				double bestMinutes = (targetMinor - state.Character.MoneyMinor) / currentRate;
				BusinessOptionProjection selected = null;

				foreach (BusinessOptionProjection option in projection.Businesses)
				{
					if (!option.CanPurchase && !option.CanUpgrade)
					{
						continue;
					}

					long costMinor = option.IsOwnedByPlayer ? option.NextUpgradeCostMinor : option.Definition.SetupCostMinor;
					option.Definition.GetAmountsPerMinute(option.CurrentLevel + 1, out long grossMinor, out long upkeepMinor);
					long gainMinor = grossMinor - upkeepMinor - (option.IsOwnedByPlayer ? option.NetPerMinuteMinor : 0);
					double minutes = (targetMinor - state.Character.MoneyMinor + costMinor) / (currentRate + gainMinor);

					if (minutes < bestMinutes)
					{
						bestMinutes = minutes;
						selected = option;
					}
				}

				if (selected == null)
				{
					return;
				}

				CommandResult result = selected.IsOwnedByPlayer
					? upgradeHandler.Handle(new UpgradeBusinessCommand(selected.Definition.Id, Guid.NewGuid()))
					: purchaseHandler.Handle(new PurchaseBusinessCommand(selected.Definition.Id, Guid.NewGuid()));
				metrics.Observe(state);

				Assert.IsTrue(result.Succeeded, result.ToString());
			}
		}

		private static bool ContainsCourse(IReadOnlyCollection<ContentId> courseIds, ContentId courseId)
		{
			foreach (ContentId completedCourseId in courseIds)
			{
				if (completedCourseId == courseId)
				{
					return true;
				}
			}

			return false;
		}

		private static void AssertRequiredCourse(ClassicCatalog catalog, string rankId, string courseId)
		{
			CareerRankDefinition rank = catalog.Ranks.Get(ContentId.Create(rankId));

			Assert.IsTrue(rank.RequiredCourseId.HasValue, rankId);
			Assert.AreEqual(ContentId.Create(courseId), rank.RequiredCourseId.Value);
		}
	}
}