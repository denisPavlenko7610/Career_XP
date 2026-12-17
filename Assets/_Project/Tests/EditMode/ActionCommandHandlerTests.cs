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

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame(int satiety = 80, int energy = 85, long money = 15000)
		{
			return GameState.StartNew(new StartingConfig(money, 0, 0, satiety, energy, 480), NeedsConfigLoader.Load(Read), GameCalendarLoader.Load(Read), 1);
		}

		private static PerformActionCommand Command(string id)
		{
			ActionDefinition action = Catalog.Actions.Get(ContentId.Create(id));

			return new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid());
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
		public void Work_SpendsEnergyForItsDuration()
		{
			GameState state = NewGame();

			new ActionCommandHandler(state, Catalog.Actions).Handle(Command("classic.action.work_2"));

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
	}
}
