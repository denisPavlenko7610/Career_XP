using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ActionQueryServiceTests
	{
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame(int satiety = 80, int energy = 85, long money = 15000)
		{
			return GameState.StartNew(new StartingConfig(money, 0, 0, satiety, energy, 480), NeedsConfigLoader.Load(Read), GameCalendarLoader.Load(Read), 1);
		}

		private static ActionQueryResult FindAction(IReadOnlyList<ActionQueryResult> actions, string id)
		{
			ContentId actionId = ContentId.Create(id);

			foreach (ActionQueryResult action in actions)
			{
				if (action.ActionId == actionId)
				{
					return action;
				}
			}

			Assert.Fail("Action was not returned: " + id);

			return default;
		}

		private static ActionDefinition InvokeGetEffectiveAction(ActionQueryService queries, ContentId actionId)
		{
			MethodInfo method = typeof(ActionQueryService).GetMethod(
				"GetEffectiveAction",
				BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.IsNotNull(method);

			return (ActionDefinition)method.Invoke(queries, new object[] { actionId });
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new ActionQueryService(null, Catalog.Actions));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullActions_ThrowsArgumentNullException()
		{
			GameState state = NewGame();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new ActionQueryService(state, null));

			Assert.AreEqual("actions", exception.ParamName);
		}

		[Test]
		public void GetEffectiveAction_ExistingAction_ReturnsEffectiveDefinition()
		{
			ActionQueryService queries = new ActionQueryService(NewGame(), Catalog.Actions);
			ContentId actionId = ContentId.Create("classic.action.simple_order");
			ActionDefinition expected = Catalog.Actions.Get(actionId);

			ActionDefinition actual = InvokeGetEffectiveAction(queries, actionId);

			Assert.AreSame(expected, actual);
		}

		[Test]
		public void GetEffectiveAction_UnknownAction_ReturnsNull()
		{
			ActionQueryService queries = new ActionQueryService(NewGame(), Catalog.Actions);

			ActionDefinition action = InvokeGetEffectiveAction(queries, ContentId.Create("test.action.unknown"));

			Assert.IsNull(action);
		}

		[Test]
		public void GetSnapshot_CapturesStateWithoutMutation()
		{
			GameState state = NewGame();
			state.Character.DecaySatiety(10, 3);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions);

			GameSnapshot snapshot = queries.GetSnapshot();

			Assert.AreEqual(480, snapshot.TotalMinutes);
			Assert.AreEqual(15000, snapshot.MoneyMinor);
			Assert.AreEqual(0, snapshot.Xp);
			Assert.AreEqual(80, snapshot.Satiety);
			Assert.AreEqual(30, snapshot.SatietyRemainder);
			Assert.AreEqual(85, snapshot.Energy);
			Assert.AreEqual(10, snapshot.PcRating);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(30, state.Character.SatietyRemainder);
		}

		[Test]
		public void GetActions_OfficePcUpgradeUsesExactBalanceAndOwnedRating()
		{
			GameState state = NewGame(money: 24999);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions);
			ActionQueryResult upgrade = FindAction(queries.GetActions(), "classic.action.pc_upgrade_office");

			Assert.IsFalse(upgrade.IsAvailable);
			Assert.AreEqual(RequirementFailure.NotEnoughMoney, upgrade.Failure);
			Assert.AreEqual(25, upgrade.TargetPcRating.Value);

			state = NewGame(money: 25000);
			queries = new ActionQueryService(state, Catalog.Actions);
			upgrade = FindAction(queries.GetActions(), "classic.action.pc_upgrade_office");

			Assert.IsTrue(upgrade.IsAvailable);
			ActionForecast forecast = queries.Preview(upgrade.ActionId);

			Assert.IsTrue(forecast.Succeeded);
			Assert.AreEqual(25, forecast.After.PcRating);
			Assert.AreEqual(10, forecast.Before.PcRating);
		}

		[Test]
		public void GetActions_ReturnsReadOnlyAvailabilityResults()
		{
			GameState state = NewGame(money: 299);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions);

			IReadOnlyList<ActionQueryResult> actions = queries.GetActions();
			ActionQueryResult entertainment = FindAction(actions, "classic.rest.3");
			ActionQueryResult study = FindAction(actions, "classic.action.study");

			Assert.AreEqual(Catalog.Actions.Count, actions.Count);
			Assert.IsFalse(entertainment.IsAvailable);
			Assert.AreEqual(RequirementFailure.NotEnoughMoney, entertainment.Failure);
			Assert.IsTrue(study.IsAvailable);
			Assert.AreEqual(RequirementFailure.None, study.Failure);
			Assert.Throws<NotSupportedException>(() => ((IList<ActionQueryResult>)actions).Clear());
			Assert.AreEqual(299, state.Character.MoneyMinor);
		}

		[TestCase("classic.action.work_1", 60, 800L, 10, -8)]
		[TestCase("classic.action.work_2", 120, 1600L, 20, -16)]
		[TestCase("classic.action.work_4", 240, 3200L, 40, -32)]
		public void GetActions_RankWorkBlocksForecastCurrentRankPayAndEffects(
			string actionId,
			int durationMinutes,
			long expectedRewardMinor,
			int expectedXp,
			int expectedEnergyDelta)
		{
			GameState state = NewGame();
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions, ranks: Catalog.Ranks);
			ActionQueryResult block = FindAction(queries.GetActions(), actionId);

			Assert.IsTrue(block.IsAvailable);
			Assert.AreEqual(durationMinutes, block.DurationMinutes);
			Assert.AreEqual(expectedRewardMinor, block.RewardMinor);
			Assert.AreEqual(expectedXp, block.RewardXp);
			Assert.AreEqual(expectedEnergyDelta, block.EnergyDelta);
			Assert.AreEqual(0, block.CostMinor);

			ActionForecast forecast = queries.Preview(block.ActionId);

			Assert.IsTrue(forecast.Succeeded);
			Assert.AreEqual(15000 + expectedRewardMinor, forecast.After.MoneyMinor);
			Assert.AreEqual(expectedXp, forecast.After.Xp);
			Assert.AreEqual(480 + durationMinutes, forecast.After.TotalMinutes);
			Assert.AreEqual(85 + expectedEnergyDelta, forecast.After.Energy);
			Assert.AreEqual(80 - durationMinutes / 60 * 3, forecast.After.Satiety);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(480, state.Clock.TotalMinutes);

			ActionCommandHandler handler = new ActionCommandHandler(
				state,
				Catalog.Actions,
				new IActionStep[] { new RankWorkActionStep(Catalog.Ranks) });
			CommandResult result = handler.Handle(new PerformActionCommand(block.ActionId, durationMinutes, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(expectedRewardMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(expectedXp, result.XpDelta);
			Assert.AreEqual(forecast.After.MoneyMinor, state.Character.MoneyMinor);
			Assert.AreEqual(forecast.After.Xp, state.Character.Xp);
			Assert.AreEqual(forecast.After.TotalMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(forecast.After.Energy, state.Character.Energy);
			Assert.AreEqual(forecast.After.Satiety, state.Character.Satiety);
		}

		[TestCase(32, true, RequirementFailure.None)]
		[TestCase(31, false, RequirementFailure.EnergyTooLow)]
		public void GetActions_FourHourWorkBlockAvailabilityUsesExactEnergyBoundary(
			int energy,
			bool expectedAvailable,
			RequirementFailure expectedFailure)
		{
			GameState state = NewGame(energy: energy);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions, ranks: Catalog.Ranks);
			GameSnapshot before = queries.GetSnapshot();
			ActionQueryResult block = FindAction(queries.GetActions(), "classic.action.work_4");

			Assert.AreEqual(expectedAvailable, block.IsAvailable);
			Assert.AreEqual(expectedFailure, block.Failure);

			ActionForecast forecast = queries.Preview(block.ActionId);

			Assert.AreEqual(expectedAvailable, forecast.Succeeded);

			if (!expectedAvailable)
			{
				Assert.AreEqual(expectedFailure, forecast.Failure);
				Assert.AreEqual(before.MoneyMinor, forecast.After.MoneyMinor);
				Assert.AreEqual(before.Xp, forecast.After.Xp);
				Assert.AreEqual(before.TotalMinutes, forecast.After.TotalMinutes);
				Assert.AreEqual(before.Energy, forecast.After.Energy);
				Assert.AreEqual(before.Satiety, forecast.After.Satiety);
			}

			Assert.AreEqual(before.MoneyMinor, state.Character.MoneyMinor);
			Assert.AreEqual(before.TotalMinutes, state.Clock.TotalMinutes);
		}

		[TestCase(15, true, RequirementFailure.None)]
		[TestCase(14, false, RequirementFailure.EnergyTooLow)]
		public void GetActions_OneHourWorkBlockAvailabilityUsesMinimumEnergyBoundary(
			int energy,
			bool expectedAvailable,
			RequirementFailure expectedFailure)
		{
			GameState state = NewGame(energy: energy);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions, ranks: Catalog.Ranks);
			ActionQueryResult block = FindAction(queries.GetActions(), "classic.action.work_1");

			Assert.AreEqual(expectedAvailable, block.IsAvailable);
			Assert.AreEqual(expectedFailure, block.Failure);
		}

		[Test]
		public void GetActions_RankWorkIncomeUsesCurrentPromotedRank()
		{
			GameState state = NewGame();
			state.Character.AddXp(80);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			PromotionCommandHandler promotionHandler = new PromotionCommandHandler(state, Catalog.Ranks);
			CommandResult promotion = promotionHandler.Handle(new PromoteCareerCommand(
				ContentId.Create("classic.rank.02"),
				Guid.NewGuid()));

			Assert.IsTrue(promotion.Succeeded, promotion.ToString());

			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions, ranks: Catalog.Ranks);
			ActionQueryResult block = FindAction(queries.GetActions(), "classic.action.work_1");

			Assert.AreEqual(1200, block.RewardMinor);
		}

		[Test]
		public void PreviewAction_DeterministicForecastMatchesCommit()
		{
			GameState state = NewGame();
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions);
			ulong randomBefore = state.Random.State;
			ContentId actionId = ContentId.Create("classic.action.simple_order");

			ActionForecast forecast = queries.Preview(actionId);

			Assert.IsTrue(forecast.Succeeded);
			Assert.AreEqual(480, forecast.Before.TotalMinutes);
			Assert.AreEqual(540, forecast.After.TotalMinutes);
			Assert.AreEqual(16200, forecast.After.MoneyMinor);
			Assert.AreEqual(10, forecast.After.Xp);
			Assert.AreEqual(77, forecast.After.Energy);
			Assert.AreEqual(77, forecast.After.Satiety);
			Assert.AreEqual(randomBefore, state.Random.State);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Character.Xp);

			ActionDefinition action = Catalog.Actions.Get(actionId);
			CommandResult commit = new ActionCommandHandler(state, Catalog.Actions).Handle(new PerformActionCommand(actionId, action.DurationMinutes, Guid.NewGuid()));

			Assert.IsTrue(commit.Succeeded, commit.ToString());
			Assert.AreEqual(forecast.After.TotalMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(forecast.After.MoneyMinor, state.Character.MoneyMinor);
			Assert.AreEqual(forecast.After.Xp, state.Character.Xp);
			Assert.AreEqual(forecast.After.Energy, state.Character.Energy);
			Assert.AreEqual(forecast.After.Satiety, state.Character.Satiety);
		}

		[Test]
		public void PreviewAction_InsufficientFundsRefusesWithoutMutation()
		{
			GameState state = NewGame(money: 299);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions);
			GameSnapshot before = queries.GetSnapshot();

			ActionForecast forecast = queries.Preview(ContentId.Create("classic.rest.3"));

			Assert.AreEqual(CommandStatus.RequirementNotMet, forecast.Status);
			Assert.AreEqual(RequirementFailure.NotEnoughMoney, forecast.Failure);
			Assert.AreEqual(before.TotalMinutes, forecast.After.TotalMinutes);
			Assert.AreEqual(before.MoneyMinor, forecast.After.MoneyMinor);
			Assert.AreEqual(before.Xp, forecast.After.Xp);
			Assert.AreEqual(before.Energy, forecast.After.Energy);
			Assert.AreEqual(before.Satiety, forecast.After.Satiety);
			Assert.AreEqual(before.MoneyMinor, state.Character.MoneyMinor);
			Assert.AreEqual(before.TotalMinutes, state.Clock.TotalMinutes);
		}

		[Test]
		public void PreviewAction_ExactCostBoundaryMatchesCommit()
		{
			GameState state = NewGame(money: 300);
			ActionQueryService queries = new ActionQueryService(state, Catalog.Actions);
			ContentId actionId = ContentId.Create("classic.rest.3");

			ActionForecast forecast = queries.Preview(actionId);

			Assert.IsTrue(forecast.Succeeded);
			Assert.AreEqual(0, forecast.After.MoneyMinor);
			Assert.AreEqual(540, forecast.After.TotalMinutes);

			ActionDefinition action = Catalog.Actions.Get(actionId);
			CommandResult commit = new ActionCommandHandler(state, Catalog.Actions).Handle(new PerformActionCommand(actionId, action.DurationMinutes, Guid.NewGuid()));

			Assert.IsTrue(commit.Succeeded, commit.ToString());
			Assert.AreEqual(forecast.After.MoneyMinor, state.Character.MoneyMinor);
			Assert.AreEqual(forecast.After.TotalMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(forecast.After.Satiety, state.Character.Satiety);
			Assert.AreEqual(forecast.After.Energy, state.Character.Energy);
		}
	}
}