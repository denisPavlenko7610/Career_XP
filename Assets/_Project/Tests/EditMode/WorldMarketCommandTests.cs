using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class WorldMarketCommandTests
	{
		private ClassicCatalog _catalog;
		private WorldMarket _market;

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static long Minute(int day)
		{
			return (long)day * GameCalendar.MinutesPerDay;
		}

		[SetUp]
		public void LoadCatalogs()
		{
			_catalog = new ClassicCatalogLoader(Read).Load();
			_market = new WorldMarket(new WorldTimeline(new WorldCatalogLoader(Read).Load(), 5));
		}

		private GameState CreateState(int day, int energy = 85, long moneyMinor = 200000)
		{
			GameState state = GameState.StartNew(
				new StartingConfig(moneyMinor, 4000, 0, 100, energy, 480, 50),
				new NeedsConfig(3),
				new GameCalendar(30),
				1,
				null,
				new SoftwareState(_catalog.Software),
				new CourseState(_catalog.Courses));
			state.Clock.Advance(Minute(day));
			ContentId firstRank = ContentId.Create("classic.rank.01");

			if (state.Career.CurrentRankId != firstRank)
			{
				new PromotionCommandHandler(state, _catalog.Ranks).Handle(new PromoteCareerCommand(firstRank, Guid.NewGuid()));
			}

			return state;
		}

		private GigWorkCommandHandler CreateGigHandler(GameState state)
		{
			return new GigWorkCommandHandler(state, _catalog.Gigs, _catalog.Ranks, market: _market);
		}

		private WorldChoiceCommandHandler CreateChoiceHandler(GameState state)
		{
			return new WorldChoiceCommandHandler(state, _catalog.Ranks, _market);
		}

		private WorldChoiceDefinition FindChoice(Func<WorldChoiceOption, bool> matches, out int day, out int option)
		{
			for (day = WorldTimeline.ChoiceSlotDays; day < 400; day += WorldTimeline.ChoiceSlotDays)
			{
				if (!_market.Timeline.TryGetChoice(Minute(day) + 480, out WorldChoiceDefinition choice, out _))
				{
					continue;
				}

				for (option = 0; option < WorldChoiceDefinition.OptionCount; option++)
				{
					if (matches(choice.GetOption(option)))
					{
						return choice;
					}
				}
			}

			throw new AssertionException("No matching choice in the first 400 days");
		}

		[Test]
		public void Vacancy_WhileOpen_PaysTheProjectedRewardAndXp()
		{
			GameState state = CreateState(0);
			CareerWorkProjection work = new CareerWorkProjectionQueryService(
				state,
				_catalog.Ranks,
				_catalog.Gigs,
				_catalog.Transports,
				_market).GetProjection();
			CareerGigProjection vacancy = work.Gigs[0];
			long money = state.Character.MoneyMinor;

			Assert.IsTrue(vacancy.IsVacancy);
			Assert.IsTrue(vacancy.IsAvailable);

			CommandResult result = CreateGigHandler(state).Handle(new PerformGigCommand(vacancy.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.Succeeded, result.Status);
			Assert.AreEqual(vacancy.RewardMinor, state.Character.MoneyMinor - money);
			Assert.AreEqual(vacancy.RewardXp, result.XpDelta);
		}

		[Test]
		public void Vacancy_AfterItCloses_IsUnknownAndChangesNothing()
		{
			ContentId closed = default;
			int day = 0;

			for (; day < 40 && closed == default; day += WorldTimeline.VacancySlotDays)
			{
				foreach (WorldVacancyDefinition vacancy in _market.Timeline.GetVacancies(Minute(day)))
				{
					bool isOpenLater = false;

					foreach (WorldVacancyDefinition next in _market.Timeline.GetVacancies(Minute(day + WorldTimeline.VacancySlotDays)))
					{
						isOpenLater |= next.Id == vacancy.Id;
					}

					closed = isOpenLater ? closed : vacancy.Id;
				}
			}

			GameState state = CreateState(day);
			long money = state.Character.MoneyMinor;
			long minute = state.Clock.TotalMinutes;
			CommandResult result = CreateGigHandler(state).Handle(new PerformGigCommand(closed, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.UnknownGig, result.Status);
			Assert.AreEqual(money, state.Character.MoneyMinor);
			Assert.AreEqual(minute, state.Clock.TotalMinutes);
		}

		[Test]
		public void Gig_ChangesNameWithTheEraAndPayWithDemand()
		{
			GigDefinition gig = _catalog.Gigs.Get(ContentId.Create("classic.gig.09"));
			WorldGigOffer start = _market.GetOffer(gig, 0);
			WorldGigOffer web = _market.GetOffer(gig, Minute((1994 - 1970) * 2));

			Assert.AreNotEqual(gig.NameKey, start.Gig.NameKey, "There are no web pages in 1970");
			Assert.AreEqual(gig.NameKey, web.Gig.NameKey);
			Assert.AreEqual(gig.RewardMinor * web.DemandBps / 10000d, web.Gig.RewardMinor, 1d);
			Assert.AreEqual(gig.RewardXp, web.Gig.RewardXp);
		}

		[Test]
		public void Choice_AffordableOption_AppliesOnceEvenAfterReload()
		{
			WorldChoiceDefinition choice = FindChoice(item => item.MoneyHours > 0 && item.Energy >= 0, out int day, out int option);
			GameState state = CreateState(day);
			WorldChoiceOutcome outcome = WorldChoiceOutcome.Create(choice.GetOption(option), _catalog.Ranks.Get(state.Career.CurrentRankId));
			long money = state.Character.MoneyMinor;
			WorldChoiceCommand command = new WorldChoiceCommand(choice.Id, option);

			CommandResult first = CreateChoiceHandler(state).Handle(command);
			state.Restore(state.Capture());
			CommandResult second = CreateChoiceHandler(state).Handle(new WorldChoiceCommand(choice.Id, 1 - option));

			Assert.AreEqual(CommandStatus.Succeeded, first.Status);
			Assert.AreEqual(outcome.MoneyMinor, state.Character.MoneyMinor - money);
			Assert.IsTrue(second.IsReplay, "One window allows one decision");
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
			WorldProjection projection = new WorldProjectionQueryService(state, _catalog.Ranks, _market).GetProjection();
			Assert.IsTrue(projection.Choice.IsResolved);
		}

		[Test]
		public void Choice_ReplayAfterTwentyThousandOtherCommands_DoesNotGrantRewardAgain()
		{
			WorldChoiceDefinition choice = FindChoice(item => item.MoneyHours > 0 && item.Energy >= 0, out int day, out int option);
			GameState state = CreateState(day);
			Assert.IsTrue(_market.Timeline.TryGetChoice(state.Clock.TotalMinutes, out _, out Guid choiceOperationId));
			WorldChoiceCommandHandler handler = CreateChoiceHandler(state);
			WorldChoiceCommand command = new WorldChoiceCommand(choice.Id, option);
			CommandResult first = handler.Handle(command);
			long moneyAfterFirst = state.Character.MoneyMinor;
			long xpAfterFirst = state.Character.Xp;
			int karmaAfterFirst = state.Character.Karma;

			for (int index = 0; index < 20000; index++)
			{
				state.RecordProcessedOperation(Guid.NewGuid());
			}

			state.Restore(state.Capture());
			CommandResult replay = handler.Handle(new WorldChoiceCommand(choice.Id, 1 - option));
			GameStateSnapshot snapshot = state.Capture();

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(moneyAfterFirst, state.Character.MoneyMinor);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(karmaAfterFirst, state.Character.Karma);
			Assert.AreEqual(1024, snapshot.ProcessedOperationIds.Count);
			CollectionAssert.Contains(snapshot.WorldChoiceOperationIds, choiceOperationId);
		}

		[Test]
		public void Choice_AfterWorkInTheSameWindow_DoesNotGrantRewardAgain()
		{
			WorldChoiceDefinition choice = FindChoice(item => item.MoneyHours > 0 && item.Energy >= 0, out int day, out int option);
			GameState state = CreateState(day);
			CommandResult first = CreateChoiceHandler(state).Handle(new WorldChoiceCommand(choice.Id, option));
			CommandResult work = CreateGigHandler(state).Handle(
				new PerformGigCommand(ContentId.Create("classic.gig.01"), Guid.NewGuid()));
			Assert.IsTrue(_market.Timeline.TryGetChoice(state.Clock.TotalMinutes, out WorldChoiceDefinition current, out _));
			Assert.AreEqual(choice.Id, current.Id);
			long moneyAfterWork = state.Character.MoneyMinor;
			CommandResult replay = CreateChoiceHandler(state).Handle(new WorldChoiceCommand(choice.Id, option));

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(work.Succeeded, work.ToString());
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(moneyAfterWork, state.Character.MoneyMinor);
		}

		[Test]
		public void Choice_WithoutMoneyOrEnergy_IsRefusedWithoutChanges()
		{
			WorldChoiceDefinition paid = FindChoice(item => item.MoneyHours < 0, out int paidDay, out int paidOption);
			GameState poor = CreateState(paidDay, moneyMinor: 0);
			CommandResult noMoney = CreateChoiceHandler(poor).Handle(new WorldChoiceCommand(paid.Id, paidOption));

			Assert.AreEqual(CommandStatus.RequirementNotMet, noMoney.Status);
			Assert.AreEqual(RequirementFailure.NotEnoughMoney, noMoney.Failure);
			Assert.AreEqual(0, poor.Character.MoneyMinor);

			WorldChoiceDefinition tiring = FindChoice(item => item.Energy < 0 && item.MoneyHours >= 0, out int tiringDay, out int tiringOption);
			GameState tired = CreateState(tiringDay, energy: 0);
			long xp = tired.Character.Xp;
			CommandResult noEnergy = CreateChoiceHandler(tired).Handle(new WorldChoiceCommand(tiring.Id, tiringOption));

			Assert.AreEqual(RequirementFailure.EnergyTooLow, noEnergy.Failure);
			Assert.AreEqual(xp, tired.Character.Xp);
			Assert.IsTrue(
				CreateChoiceHandler(tired).Handle(new WorldChoiceCommand(tiring.Id, 1 - tiringOption)).Succeeded,
				"The free option stays available after a refusal");
		}

		[Test]
		public void Choice_WrongIdOrOption_IsRefused()
		{
			WorldChoiceDefinition choice = FindChoice(item => true, out int day, out _);
			GameState state = CreateState(day);
			WorldChoiceCommandHandler handler = CreateChoiceHandler(state);

			Assert.AreEqual(
				CommandStatus.UnknownWorldChoice,
				handler.Handle(new WorldChoiceCommand(ContentId.Create("world.choice.missing"), 0)).Status);
			Assert.AreEqual(CommandStatus.InvalidOperation, handler.Handle(new WorldChoiceCommand(choice.Id, 2)).Status);
			Assert.AreEqual(
				CommandStatus.UnknownWorldChoice,
				CreateChoiceHandler(CreateState(0)).Handle(new WorldChoiceCommand(choice.Id, 0)).Status,
				"The first days have no choice");
		}
	}
}
