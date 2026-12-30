using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ActionCommandHandlerTests
	{
		private static ClassicCatalog _catalog;

		private static ClassicCatalog Catalog
		{
			get
			{
				if (_catalog == null)
				{
					_catalog = new ClassicCatalogLoader(Read).Load();
				}

				return _catalog;
			}
		}

		[OneTimeSetUp]
		public void ResetCatalog()
		{
			_catalog = null;
		}

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame(int satiety = 80, int energy = 85, long money = 15000, PcEquipmentState equipment = null, int karma = 0)
		{
			return GameState.StartNew(new StartingConfig(money, 0, karma, satiety, energy, 480), NeedsConfigLoader.Load(Read), GameCalendarLoader.Load(Read), 1, equipment);
		}

		private static CharacterState CreateCharacter()
		{
			return CharacterState.StartNew(new StartingConfig(15000, 0, 0, 80, 85, 480));
		}

		private static GameClock CreateClock()
		{
			return new GameClock(new GameCalendar(30), 480);
		}

		private static GameState CreateGameState(int pcRating)
		{
			return new GameState(CreateCharacter(), CreateClock(), GameRandom.FromSeed(1), new CommandLog(), new NeedsConfig(3), pcRating);
		}

		private static GameState CreateGameStateWithNullArgument(int nullArgumentIndex)
		{
			CharacterState character = nullArgumentIndex == 0 ? null : CreateCharacter();
			GameClock clock = nullArgumentIndex == 1 ? null : CreateClock();
			GameRandom random = nullArgumentIndex == 2 ? null : GameRandom.FromSeed(1);
			CommandLog log = nullArgumentIndex == 3 ? null : new CommandLog();
			NeedsConfig needs = nullArgumentIndex == 4 ? null : new NeedsConfig(3);

			return new GameState(character, clock, random, log, needs);
		}

		private static PcEquipmentState EquipmentLoadout(int tier)
		{
			PcEquipmentState equipment = new PcEquipmentState();
			PcEquipmentSlot[] slots =
			{
				PcEquipmentSlot.Cpu,
				PcEquipmentSlot.Gpu,
				PcEquipmentSlot.Ram,
				PcEquipmentSlot.Ssd,
				PcEquipmentSlot.Monitor,
				PcEquipmentSlot.Internet
			};

			foreach (PcEquipmentSlot slot in slots)
			{
				PcEquipmentDefinition item = Catalog.Equipment.Get(ContentId.Create("classic.pc." + slot.ToString().ToLowerInvariant() + "." + tier));
				equipment.TryAddOwnedItem(item);
				equipment.Equip(slot, item.Id);
			}

			return equipment;
		}

		private static PerformActionCommand Command(string id)
		{
			ActionDefinition action = Catalog.Actions.Get(ContentId.Create(id));

			return new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
		}

		private static ActionCommandHandler WorkHandler(GameState state)
		{
			return new ActionCommandHandler(
				state,
				Catalog.Actions,
				new IActionStep[] { new RankWorkActionStep(Catalog.Ranks) });
		}

		[Test]
		public void CommandResult_AsReplay_SuccessfulResult_PreservesFields()
		{
			CommandResult result = CommandResult.Success(540, 1200, 10).AsReplay();

			Assert.AreEqual(CommandStatus.Succeeded, result.Status);
			Assert.AreEqual(RequirementFailure.None, result.Failure);
			Assert.AreEqual(default(ContentId), result.Reference);
			Assert.AreEqual(540, result.MinuteAfter);
			Assert.AreEqual(1200, result.MoneyDeltaMinor);
			Assert.AreEqual(10, result.XpDelta);
			Assert.IsTrue(result.Succeeded);
			Assert.IsTrue(result.IsReplay);
		}

		[Test]
		public void CommandResult_AsReplay_RefusedBoundaryResult_PreservesFields()
		{
			ContentId reference = ContentId.Create("classic.action.simple_order");
			CommandResult result = CommandResult.Refused(
				CommandStatus.RequirementNotMet,
				RequirementFailure.KarmaTooLow,
				reference,
				0).AsReplay();

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.KarmaTooLow, result.Failure);
			Assert.AreEqual(reference, result.Reference);
			Assert.AreEqual(0, result.MinuteAfter);
			Assert.AreEqual(0, result.MoneyDeltaMinor);
			Assert.AreEqual(0, result.XpDelta);
			Assert.IsFalse(result.Succeeded);
			Assert.IsTrue(result.IsReplay);
		}

		[TestCase("classic.action.work_1", 15, 7)]
		[TestCase("classic.action.work_2", 16, 0)]
		[TestCase("classic.action.work_4", 32, 0)]
		public void WorkShift_AtEnergyBoundary_ChargesFullCost(string id, int requiredEnergy, int energyAfter)
		{
			GameState state = NewGame(energy: requiredEnergy);

			CommandResult result = WorkHandler(state).Handle(Command(id));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(energyAfter, state.Character.Energy);
		}

		[TestCase("classic.action.work_1", 15)]
		[TestCase("classic.action.work_2", 16)]
		[TestCase("classic.action.work_4", 32)]
		public void WorkShift_BelowEnergyBoundary_IsRefusedWithoutChanges(string id, int requiredEnergy)
		{
			GameState state = NewGame(energy: requiredEnergy - 1);

			CommandResult result = WorkHandler(state).Handle(Command(id));

			Assert.AreEqual(RequirementFailure.EnergyTooLow, result.Failure);
			Assert.AreEqual(requiredEnergy - 1, state.Character.Energy);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void WorkShift_FromZeroNeedsAndMoney_IsReachableWithFreeSleepAndAid()
		{
			GameState state = NewGame(satiety: 0, energy: 0, money: 0);
			ActionCommandHandler handler = WorkHandler(state);

			Assert.IsTrue(handler.Handle(Command("classic.rest.2")).Succeeded);

			for (int attempt = 0; attempt < 5 && state.Character.Satiety < 20; attempt++)
			{
				Assert.IsTrue(handler.Handle(Command("classic.action.food_aid")).Succeeded);
			}

			Assert.IsTrue(handler.Handle(Command("classic.action.work_4")).Succeeded);
		}

		[Test]
		public void FirstSixActions_ApplyGddValues()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult order = handler.Handle(Command("classic.action.simple_order"));

			Assert.IsTrue(order.Succeeded, order.ToString());
			Assert.AreEqual(1200, order.MoneyDeltaMinor);
			Assert.AreEqual(10, order.XpDelta);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(16200, state.Character.MoneyMinor);
			Assert.AreEqual(10, state.Character.Xp);
			Assert.AreEqual(77, state.Character.Energy);
			Assert.AreEqual(77, state.Character.Satiety);

			CommandResult study = handler.Handle(Command("classic.action.study"));

			Assert.IsTrue(study.Succeeded, study.ToString());
			Assert.AreEqual(0, study.MoneyDeltaMinor);
			Assert.AreEqual(12, study.XpDelta);
			Assert.AreEqual(600, state.Clock.TotalMinutes);
			Assert.AreEqual(16200, state.Character.MoneyMinor);
			Assert.AreEqual(22, state.Character.Xp);
			Assert.AreEqual(72, state.Character.Energy);
			Assert.AreEqual(74, state.Character.Satiety);

			CommandResult food = handler.Handle(Command("classic.food.1"));

			Assert.IsTrue(food.Succeeded, food.ToString());
			Assert.AreEqual(-500, food.MoneyDeltaMinor);
			Assert.AreEqual(0, food.XpDelta);
			Assert.AreEqual(630, state.Clock.TotalMinutes);
			Assert.AreEqual(15700, state.Character.MoneyMinor);
			Assert.AreEqual(100, state.Character.Satiety);

			CommandResult rest = handler.Handle(Command("classic.rest.1"));

			Assert.IsTrue(rest.Succeeded, rest.ToString());
			Assert.AreEqual(750, state.Clock.TotalMinutes);
			Assert.AreEqual(97, state.Character.Energy);
			Assert.AreEqual(94, state.Character.Satiety);

			CommandResult sleep = handler.Handle(Command("classic.rest.2"));

			Assert.IsTrue(sleep.Succeeded, sleep.ToString());
			Assert.AreEqual(1230, state.Clock.TotalMinutes);
			Assert.AreEqual(100, state.Character.Energy);
			Assert.AreEqual(70, state.Character.Satiety);

			CommandResult entertainment = handler.Handle(Command("classic.rest.3"));

			Assert.IsTrue(entertainment.Succeeded, entertainment.ToString());
			Assert.AreEqual(1290, state.Clock.TotalMinutes);
			Assert.AreEqual(15400, state.Character.MoneyMinor);
			Assert.AreEqual(22, state.Character.Xp);
			Assert.AreEqual(100, state.Character.Energy);
			Assert.AreEqual(67, state.Character.Satiety);
		}

		[TestCase("classic.rest.1", 120, 25)]
		[TestCase("classic.rest.2", 480, 85)]
		public void FreeRestAndSleep_AtZeroEnergyAndMoney_RemainAvailable(string actionId, int durationMinutes, int energyGain)
		{
			GameState state = NewGame(satiety: 0, energy: 0, money: 0);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult result = handler.Handle(Command(actionId));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(480 + durationMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(energyGain, state.Character.Energy);
			Assert.AreEqual(0, state.Character.Satiety);
		}

		[Test]
		public void Entertainment_Humor_OnlyRestoresEnergy()
		{
			GameState state = NewGame(energy: 50);
			PerformActionCommand command = new PerformActionCommand(ContentId.Create("classic.action.humor"), 15, Guid.NewGuid());

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(command);

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(495, state.Clock.TotalMinutes);
			Assert.AreEqual(55, state.Character.Energy);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, result.MoneyDeltaMinor);
			Assert.AreEqual(0, result.XpDelta);
		}

		[Test]
		public void Entertainment_Humor_InvalidDuration_IsRefusedWithoutMutation()
		{
			GameState state = NewGame(energy: 50);

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(
				new PerformActionCommand(ContentId.Create("classic.action.humor"), 14, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InvalidDuration, result.Status);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(50, state.Character.Energy);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
		}

		[Test]
		public void Entertainment_Humor_EnergyGainIsClampedAtMaximum()
		{
			GameState state = NewGame(energy: 98);
			PerformActionCommand command = new PerformActionCommand(ContentId.Create("classic.action.humor"), 15, Guid.NewGuid());

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(command);

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(100, state.Character.Energy);
		}

		[Test]
		public void SuccessfulAction_PreservesBankAccountState()
		{
			GameState state = NewGame();
			state.Bank.TryDeposit(Money.FromCents(2500));
			state.Bank.BeginMonth();
			state.Bank.TryWithdraw(Money.FromCents(500));

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.action.study"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(13000, state.Character.MoneyMinor);
			Assert.AreEqual(2000, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(2000, state.Bank.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void PcUpgrade_AtExactPrice_IncreasesRatingAndPreventsRepeatPurchase()
		{
			GameState state = NewGame(money: 25000);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult purchase = handler.Handle(Command("classic.action.pc_upgrade_office"));

			Assert.IsTrue(purchase.Succeeded, purchase.ToString());
			Assert.AreEqual(-25000, purchase.MoneyDeltaMinor);
			Assert.AreEqual(25, state.PcRating);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(485, state.Clock.TotalMinutes);

			CommandResult repeatedPurchase = handler.Handle(Command("classic.action.pc_upgrade_office"));

			Assert.AreEqual(CommandStatus.RequirementNotMet, repeatedPurchase.Status);
			Assert.AreEqual(RequirementFailure.PcUpgradeAlreadyOwned, repeatedPurchase.Failure);
			Assert.AreEqual(25, state.PcRating);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(485, state.Clock.TotalMinutes);
		}

		[Test]
		public void Entertainment_InsufficientFunds_IsRefusedWithoutMutation()
		{
			GameState state = NewGame(money: 299);
			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.rest.3"));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.NotEnoughMoney, result.Failure);
			Assert.AreEqual(0, result.MoneyDeltaMinor);
			Assert.AreEqual(0, result.XpDelta);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(299, state.Character.MoneyMinor);
			Assert.AreEqual(85, state.Character.Energy);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(0, state.Character.Xp);
		}

		[Test]
		public void Entertainment_ExactCostBoundary_IsAccepted()
		{
			GameState state = NewGame(money: 300);
			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.rest.3"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(97, state.Character.Energy);
			Assert.AreEqual(77, state.Character.Satiety);
		}

		[Test]
		public void FoodAndSleep_NeedsClampAtTheirMaximum()
		{
			GameState state = NewGame(satiety: 99, energy: 100);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult food = handler.Handle(Command("classic.food.1"));

			Assert.IsTrue(food.Succeeded, food.ToString());
			Assert.AreEqual(100, state.Character.Satiety);
			Assert.AreEqual(100, state.Character.Energy);

			CommandResult sleep = handler.Handle(Command("classic.rest.2"));

			Assert.IsTrue(sleep.Succeeded, sleep.ToString());
			Assert.AreEqual(990, state.Clock.TotalMinutes);
			Assert.AreEqual(76, state.Character.Satiety);
			Assert.AreEqual(100, state.Character.Energy);
		}

		[Test]
		public void SimpleOrder_RewardOverflow_RestoresState()
		{
			GameState state = NewGame(money: long.MaxValue - 1199);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			Assert.Throws<OverflowException>(() => handler.Handle(Command("classic.action.simple_order")));

			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(long.MaxValue - 1199, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(85, state.Character.Energy);
			Assert.AreEqual(80, state.Character.Satiety);
		}

		[Test]
		public void Study_Success_ChangesTimeAndResourcesOnce()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult result = handler.Handle(Command("classic.action.study"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(540, result.MinuteAfter);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(12, state.Character.Xp);
			Assert.AreEqual(80, state.Character.Energy);
			Assert.AreEqual(77, state.Character.Satiety);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
		}

		[Test]
		public void FoodAid_Success_RaisesSatietyAfterDecay()
		{
			GameState state = NewGame(satiety: 10);

			new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.action.food_aid"));

			Assert.AreEqual(10 - 3 + 15, state.Character.Satiety);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
		}

		[Test]
		public void FoodAid_NearFull_ClampsAtHundred()
		{
			GameState state = NewGame(satiety: 99);

			new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.action.food_aid"));

			Assert.AreEqual(100, state.Character.Satiety);
		}

		[Test]
		public void EmergencyAid_FromZeroResources_CanReturnToWorkWithoutAdvertising()
		{
			GameState state = NewGame(satiety: 0, energy: 0, money: 0);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult firstAid = handler.Handle(Command("classic.action.food_aid"));

			Assert.IsTrue(firstAid.Succeeded, firstAid.ToString());
			Assert.AreEqual(15, state.Character.Satiety);
			Assert.AreEqual(0, state.Character.Energy);
			Assert.AreEqual(0, state.Character.MoneyMinor);

			CommandResult secondAid = handler.Handle(Command("classic.action.food_aid"));

			Assert.IsTrue(secondAid.Succeeded, secondAid.ToString());
			Assert.AreEqual(27, state.Character.Satiety);

			CommandResult sleep = handler.Handle(Command("classic.rest.2"));

			Assert.IsTrue(sleep.Succeeded, sleep.ToString());
			Assert.AreEqual(3, state.Character.Satiety);
			Assert.AreEqual(85, state.Character.Energy);
			Assert.AreEqual(0, state.Character.MoneyMinor);

			for (int mealIndex = 0; mealIndex < 2; mealIndex++)
			{
				CommandResult aid = handler.Handle(Command("classic.action.food_aid"));

				Assert.IsTrue(aid.Succeeded, aid.ToString());
			}

			Assert.AreEqual(27, state.Character.Satiety);

			CommandResult work = WorkHandler(state).Handle(Command("classic.action.work_1"));

			Assert.IsTrue(work.Succeeded, work.ToString());
			Assert.Greater(work.MoneyDeltaMinor, 0L);
			Assert.AreEqual(1260, state.Clock.TotalMinutes);
			Assert.AreEqual(24, state.Character.Satiety);
			Assert.AreEqual(77, state.Character.Energy);
		}

		[Test]
		public void EmergencyAid_AtFullSatiety_IsRefusedWithoutMutation()
		{
			GameState state = NewGame(satiety: 100, energy: 0, money: 0);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult result = handler.Handle(Command("classic.action.food_aid"));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.SatietyTooHigh, result.Failure);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(100, state.Character.Satiety);
			Assert.AreEqual(0, state.Character.Energy);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
		}

		[Test]
		public void Work_SpendsEnergyForItsDuration()
		{
			GameState state = NewGame();

			CommandResult result = WorkHandler(state).Handle(Command("classic.action.work_2"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(1600, result.MoneyDeltaMinor);
			Assert.AreEqual(20, result.XpDelta);
			Assert.AreEqual(85 - 16, state.Character.Energy);
			Assert.AreEqual(480 + 120, state.Clock.TotalMinutes);
			Assert.AreEqual(80 - 6, state.Character.Satiety);
		}

		[Test]
		public void Handle_SameCommandTwice_AppliesTwoSeparateEffects()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			handler.Handle(Command("classic.action.study"));
			handler.Handle(Command("classic.action.study"));

			Assert.AreEqual(24, state.Character.Xp);
			Assert.AreEqual(600, state.Clock.TotalMinutes);
		}

		[Test]
		public void Refusal_LowEnergy_ChangesNothingAndReportsReason()
		{
			GameState state = NewGame(energy: 14);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult result = handler.Handle(Command("classic.action.work_1"));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.EnergyTooLow, result.Failure);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(14, state.Character.Energy);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
		}

		[Test]
		public void Refusal_LowSatiety_IsReported()
		{
			GameState state = NewGame(satiety: 19);

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.action.work_1"));

			Assert.AreEqual(RequirementFailure.SatietyTooLow, result.Failure);
		}

		[TestCase(-60)]
		[TestCase(-1)]
		[TestCase(0)]
		[TestCase(59)]
		[TestCase(61)]
		public void Refusal_InvalidDuration_ChangesNothing(int duration)
		{
			GameState state = NewGame();
			PerformActionCommand command = new PerformActionCommand(ContentId.Create("classic.action.study"), duration, Guid.NewGuid());

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(command);

			Assert.AreEqual(CommandStatus.InvalidDuration, result.Status);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(85, state.Character.Energy);
		}

		[Test]
		public void Refusal_UnknownAction_IsReported()
		{
			GameState state = NewGame();

			CommandResult unknown = new ActionCommandHandler(state, Catalog.Actions).Handle(new PerformActionCommand(ContentId.Create("classic.action.missing"), 60, Guid.NewGuid()));
			CommandResult invalid = new ActionCommandHandler(state, Catalog.Actions).Handle(new PerformActionCommand(default, 60, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.UnknownAction, unknown.Status);
			Assert.AreEqual(CommandStatus.UnknownAction, invalid.Status);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void Log_RecordsSuccessAndRefusalWithMinute()
		{
			GameState state = NewGame(energy: 10);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			handler.Handle(Command("classic.action.work_1"));
			handler.Handle(Command("classic.action.study"));

			System.Collections.Generic.IReadOnlyList<CommandLogEntry> entries = state.Log.Snapshot();

			Assert.AreEqual(2, entries.Count);
			Assert.AreEqual(CommandOutcome.Refused, entries[0].Outcome);
			Assert.AreEqual("EnergyTooLow", entries[0].Detail);
			Assert.AreEqual(480, entries[0].Minute);
			Assert.AreEqual(CommandOutcome.Success, entries[1].Outcome);
			Assert.AreEqual(540, entries[1].Minute);
		}

		[Test]
		public void Handle_Deterministic_SameCommandsGiveSameState()
		{
			GameState first = NewGame();
			GameState second = NewGame();

			foreach (GameState state in new[] { first, second })
			{
				ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

				handler.Handle(Command("classic.action.study"));
				handler.Handle(Command("classic.action.work_2"));
				handler.Handle(Command("classic.action.food_aid"));
			}

			Assert.AreEqual(first.Clock.TotalMinutes, second.Clock.TotalMinutes);
			Assert.AreEqual(first.Character.Energy, second.Character.Energy);
			Assert.AreEqual(first.Character.Satiety, second.Character.Satiety);
			Assert.AreEqual(first.Character.SatietyRemainder, second.Character.SatietyRemainder);
		}

		[Test]
		public void Constructors_NullArguments_Throw()
		{
			GameState state = NewGame();

			Assert.Throws<ArgumentNullException>(() => new ActionCommandHandler(null, Catalog.Actions));
			Assert.Throws<ArgumentNullException>(() => new ActionCommandHandler(state, null));
			Assert.Throws<ArgumentNullException>(() => GameState.StartNew(null, new NeedsConfig(3), new GameCalendar(30), 1));
		}

		[TestCase(0, "character")]
		[TestCase(1, "clock")]
		[TestCase(2, "random")]
		[TestCase(3, "log")]
		[TestCase(4, "needs")]
		public void GameStateConstructor_NullRequiredArgument_ThrowsArgumentNullException(int nullArgumentIndex, string expectedParameterName)
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => CreateGameStateWithNullArgument(nullArgumentIndex));

			Assert.AreEqual(expectedParameterName, exception.ParamName);
		}

		[TestCase(-1)]
		[TestCase(StartingConfig.MaximumPcRating + 1)]
		public void GameStateConstructor_PcRatingOutsideSupportedRange_ThrowsArgumentOutOfRangeException(int pcRating)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateGameState(pcRating));

			Assert.AreEqual("pcRating", exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(StartingConfig.MaximumPcRating)]
		public void GameStateConstructor_PcRatingAtSupportedBoundary_CreatesState(int pcRating)
		{
			GameState state = CreateGameState(pcRating);

			Assert.AreEqual(pcRating, state.PcRating);
		}

		[Test]
		public void ProcessedOperations_RecordAndQueryOperationId()
		{
			GameState state = NewGame();
			Guid operationId = Guid.NewGuid();

			Assert.IsFalse(state.HasProcessedOperation(operationId));

			state.RecordProcessedOperation(operationId);

			Assert.IsTrue(state.HasProcessedOperation(operationId));
		}

		[Test]
		public void RecordProcessedOperation_EmptyId_ThrowsArgumentExceptionWithoutChangingState()
		{
			GameState state = NewGame();

			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => state.RecordProcessedOperation(Guid.Empty));

			Assert.AreEqual("operationId", exception.ParamName);
			StringAssert.StartsWith("operationId must not be empty", exception.Message);
			Assert.IsFalse(state.HasProcessedOperation(Guid.Empty));
		}

		[TestCase("classic.action.work_1", 60, 800L, 10L)]
		[TestCase("classic.action.work_2", 120, 1600L, 20L)]
		[TestCase("classic.action.work_4", 240, 3200L, 40L)]
		public void WorkBlock_Duration_UsesCurrentRankPayAndHourlyEffects(string actionId, int durationMinutes, long expectedPayMinor, long expectedXp)
		{
			GameState state = NewGame();
			PerformActionCommand command = new PerformActionCommand(ContentId.Create(actionId), durationMinutes, Guid.NewGuid());

			CommandResult result = WorkHandler(state).Handle(command);

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(expectedPayMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(expectedXp, result.XpDelta);
			Assert.AreEqual(480 + durationMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(85 - durationMinutes / 60 * 8, state.Character.Energy);
			Assert.AreEqual(80 - durationMinutes / 60 * 3, state.Character.Satiety);
		}

		[TestCase(1, 10, 800L)]
		[TestCase(2, 25, 855L)]
		[TestCase(3, 50, 945L)]
		[TestCase(4, 85, 1073L)]
		[TestCase(5, 120, 1200L)]
		public void WorkBlock_EquipmentRatingChangesPayWithinMultiplierLimit(int tier, int expectedRating, long expectedPayMinor)
		{
			GameState state = NewGame(equipment: EquipmentLoadout(tier));

			CommandResult result = WorkHandler(state).Handle(Command("classic.action.work_1"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(expectedRating, state.PcRating);
			Assert.AreEqual(expectedPayMinor, result.MoneyDeltaMinor);
		}

		[Test]
		public void WorkBlock_AfterPromotion_UsesPromotedRankPay()
		{
			GameState state = NewGame();
			state.Character.AddXp(80);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			PromotionCommandHandler promotionHandler = new PromotionCommandHandler(state, Catalog.Ranks);
			CommandResult promotion = promotionHandler.Handle(new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid()));

			Assert.IsTrue(promotion.Succeeded, promotion.ToString());

			CommandResult result = WorkHandler(state).Handle(Command("classic.action.work_1"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(1200, result.MoneyDeltaMinor);
			Assert.AreEqual(10, result.XpDelta);
		}

		[Test]
		public void WorkBlock_InsufficientEnergyForFullDuration_RefusesWithoutChangingState()
		{
			GameState state = NewGame(energy: 31);
			GameStateSnapshot before = state.Capture();

			CommandResult result = WorkHandler(state).Handle(Command("classic.action.work_4"));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.EnergyTooLow, result.Failure);
			Assert.AreEqual(before.Minute, state.Clock.TotalMinutes);
			Assert.AreEqual(before.Character.Money.Cents, state.Character.MoneyMinor);
			Assert.AreEqual(before.Character.Xp, state.Character.Xp);
			Assert.AreEqual(before.Character.Energy, state.Character.Energy);
			Assert.AreEqual(before.Character.Satiety, state.Character.Satiety);
		}

		[Test]
		public void WorkBlock_AtMinimumNeeds_ProcessesOneHour()
		{
			GameState state = NewGame(satiety: 20, energy: 15);

			CommandResult result = WorkHandler(state).Handle(Command("classic.action.work_1"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(800, result.MoneyDeltaMinor);
			Assert.AreEqual(10, result.XpDelta);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(7, state.Character.Energy);
			Assert.AreEqual(17, state.Character.Satiety);
		}

		[TestCase(0, false, 0)]
		[TestCase(15, false, 15)]
		[TestCase(20, true, 17)]
		[TestCase(100, true, 97)]
		public void WorkBlock_SatietyBoundaries_EnforceMinimumWithoutMutation(int satiety, bool expectedSuccess, int expectedSatiety)
		{
			GameState state = NewGame(satiety: satiety, energy: 15);
			long startingMoney = state.Character.MoneyMinor;
			long startingXp = state.Character.Xp;

			CommandResult result = WorkHandler(state).Handle(Command("classic.action.work_1"));

			Assert.AreEqual(expectedSuccess, result.Succeeded, result.ToString());
			Assert.That(state.Character.Satiety, Is.InRange(0, 100));
			Assert.That(state.Character.Energy, Is.InRange(0, 100));

			if (expectedSuccess)
			{
				Assert.AreEqual(540, state.Clock.TotalMinutes);
				Assert.AreEqual(7, state.Character.Energy);
				Assert.AreEqual(15800, state.Character.MoneyMinor);
				Assert.AreEqual(10, state.Character.Xp);
			}
			else
			{
				Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
				Assert.AreEqual(RequirementFailure.SatietyTooLow, result.Failure);
				Assert.AreEqual(480, state.Clock.TotalMinutes);
				Assert.AreEqual(15, state.Character.Energy);
				Assert.AreEqual(startingMoney, state.Character.MoneyMinor);
				Assert.AreEqual(startingXp, state.Character.Xp);
			}

			Assert.AreEqual(expectedSatiety, state.Character.Satiety);
		}

		[TestCase(0, 0, 0, 85)]
		[TestCase(15, 15, 0, 100)]
		[TestCase(20, 20, 0, 100)]
		[TestCase(100, 100, 76, 100)]
		public void LongSleep_AtNeedBoundaries_ClampsValuesWithoutBlockingRecovery(
			int satiety,
			int energy,
			int expectedSatiety,
			int expectedEnergy)
		{
			GameState state = NewGame(satiety: satiety, energy: energy, money: 0);

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.rest.2"));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(960, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(expectedSatiety, state.Character.Satiety);
			Assert.AreEqual(expectedEnergy, state.Character.Energy);
			Assert.That(state.Character.Satiety, Is.InRange(0, 100));
			Assert.That(state.Character.Energy, Is.InRange(0, 100));
		}

		[Test]
		public void ProjectRiskDecisions_ApplyConfiguredKarmaDeltas()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult accurateReport = handler.Handle(Command("classic.action.report_project_risk"));

			Assert.IsTrue(accurateReport.Succeeded, accurateReport.ToString());
			Assert.AreEqual(5, state.Character.Karma);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(15000, state.Character.MoneyMinor);

			CommandResult misleadingReport = handler.Handle(Command("classic.action.mark_project_risk_resolved"));

			Assert.IsTrue(misleadingReport.Succeeded, misleadingReport.ToString());
			Assert.AreEqual(0, state.Character.Karma);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
		}

		[Test]
		public void ProjectRiskDecision_RefusalDoesNotChangeKarmaOrTime()
		{
			GameState state = NewGame(karma: 10);
			ActionDefinition action = Catalog.Actions.Get(ContentId.Create("classic.action.report_project_risk"));
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			PerformActionCommand command = new PerformActionCommand(action.Id, action.DurationMinutes - 1, Guid.NewGuid());

			CommandResult result = handler.Handle(command);

			Assert.AreEqual(CommandStatus.InvalidDuration, result.Status);
			Assert.AreEqual(10, state.Character.Karma);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[TestCase(98, "classic.action.report_project_risk", 100)]
		[TestCase(-98, "classic.action.mark_project_risk_resolved", -100)]
		public void ProjectRiskDecision_KarmaIsClampedAtConfiguredBounds(int initialKarma, string actionId, int expectedKarma)
		{
			GameState state = NewGame(karma: initialKarma);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			CommandResult result = handler.Handle(Command(actionId));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(expectedKarma, state.Character.Karma);
		}

		[Test]
		public void AccurateProjectReport_MeetsSeniorKarmaRequirement()
		{
			GameState state = GameState.StartNew(
				new StartingConfig(15000, 4500, -5, 80, 85, 480, 50),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				1);
			state.Career.Restore(new CareerProgressionSnapshot(
				ContentId.Create("classic.rank.06"),
				new ContentId[] { ContentId.Create("classic.course.cpp") },
				0));
			PromotionCommandHandler promotionHandler = new PromotionCommandHandler(state, Catalog.Ranks);

			CommandResult refusedPromotion = promotionHandler.Handle(new PromoteCareerCommand(
				ContentId.Create("classic.rank.07"),
				Guid.NewGuid()));

			Assert.AreEqual(RequirementFailure.KarmaTooLow, refusedPromotion.Failure);

			CommandResult report = new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.action.report_project_risk"));

			Assert.IsTrue(report.Succeeded, report.ToString());
			Assert.AreEqual(0, state.Character.Karma);

			CommandResult promotion = promotionHandler.Handle(new PromoteCareerCommand(
				ContentId.Create("classic.rank.07"),
				Guid.NewGuid()));

			Assert.IsTrue(promotion.Succeeded, promotion.ToString());
			Assert.AreEqual(ContentId.Create("classic.rank.07"), state.Career.CurrentRankId);
		}

		[Test]
		public void Action_WhenRentIsUnpaid_RecordsShortfallInFinancialJournal()
		{
			GameState state = NewGame();
			ActionDefinition action = Catalog.Actions.Get(ContentId.Create("classic.action.simple_order"));
			long rentMinor = state.Character.MoneyMinor - action.CostMinor + 1;
			long rentDueMinute = state.Clock.TotalMinutes + action.DurationMinutes;
			state.Housing.SetAddress(ContentId.Create("classic.housing.02"), rentMinor, rentDueMinute);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			PerformActionCommand command = new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());

			CommandResult result = handler.Handle(command);
			CommandResult replay = handler.Handle(command);
			int unpaidRentEntryCount = 0;
			FinancialTransactionSnapshot unpaidRentEntry = default;

			foreach (FinancialTransactionSnapshot entry in state.FinancialJournal.Capture().Entries)
			{
				if (entry.SourceKey == "finance.journal.source.housing_rent_unpaid")
				{
					unpaidRentEntryCount++;
					unpaidRentEntry = entry;
				}
			}

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.IsTrue(replay.IsReplay);
			Assert.IsTrue(result.UnpaidRent.HasValue);
			Assert.IsTrue(replay.UnpaidRent.HasValue);
			Assert.AreEqual(1, result.UnpaidRent.Value.ShortfallMinor);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.AreEqual(1, unpaidRentEntryCount);
			Assert.AreEqual(FinancialTransactionType.UnpaidRent, unpaidRentEntry.Type);
			Assert.AreEqual(1, unpaidRentEntry.AmountCents);
			Assert.AreEqual(0, unpaidRentEntry.WalletDeltaCents);
			Assert.AreEqual(0, unpaidRentEntry.DepositDeltaCents);
		}

		[Test]
		public void WorkBlock_ReplayedCommand_PaysAndAwardsXpOnlyOnce()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = WorkHandler(state);
			PerformActionCommand command = Command("classic.action.work_1");

			CommandResult first = handler.Handle(command);
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(first.Succeeded, first.ToString());
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(800, state.Character.MoneyMinor - 15000);
			Assert.AreEqual(10, state.Character.Xp);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
		}
	}
}
