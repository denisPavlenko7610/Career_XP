using System;
using System.Collections.Generic;
using System.IO;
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