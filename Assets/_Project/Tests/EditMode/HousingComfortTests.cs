using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class HousingComfortTests
	{
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame()
		{
			return GameState.StartNew(
				new StartingConfig(15000, 0, 0, 80, 0, 480),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				17);
		}

		private static FoodRestOptionProjection FindRestOption(FoodRestProjection projection, string id)
		{
			ContentId expectedId = ContentId.Create(id);

			foreach (FoodRestOptionProjection option in projection.Rest)
			{
				if (option.Id == expectedId)
				{
					return option;
				}
			}

			Assert.Fail("Rest option was not found: " + id);

			return null;
		}

		private static ActionQueryResult FindAction(IReadOnlyList<ActionQueryResult> actions, string id)
		{
			ContentId expectedId = ContentId.Create(id);

			foreach (ActionQueryResult action in actions)
			{
				if (action.ActionId == expectedId)
				{
					return action;
				}
			}

			Assert.Fail("Action was not found: " + id);

			return default;
		}

		private static ActionCommandHandler CreateHandler(GameState state)
		{
			return new ActionCommandHandler(
				state,
				Catalog.Actions,
				rest: Catalog.Rest,
				housing: Catalog.Housing);
		}

		[Test]
		public void GetEffectiveDurationMinutes_CapsBonusAndRoundsUpAtBoundaries()
		{
			RestDefinition sleep = Catalog.Rest.Get(ContentId.Create("classic.rest.2"));
			RestDefinition shortRest = new RestDefinition(
				ContentId.Create("test.rest.short"),
				"test.rest.short.name",
				0,
				1,
				1);

			Assert.AreEqual(480, sleep.GetEffectiveDurationMinutes(0));
			Assert.AreEqual(471, sleep.GetEffectiveDurationMinutes(10));
			Assert.AreEqual(384, sleep.GetEffectiveDurationMinutes(100));
			Assert.AreEqual(1, shortRest.GetEffectiveDurationMinutes(100));
			Assert.Throws<ArgumentOutOfRangeException>(() => sleep.GetEffectiveDurationMinutes(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => sleep.GetEffectiveDurationMinutes(101));
		}

		[Test]
		public void ProjectionAndCommands_UseActiveHousingComfortOnceForAllRestActions()
		{
			GameState state = NewGame();
			FoodRestProjection basicProjection = new FoodRestProjectionQueryService(state, Catalog).GetProjection();
			FoodRestOptionProjection basicSleep = FindRestOption(basicProjection, "classic.rest.2");
			HousingDefinition luxuryHousing = Catalog.Housing.Get(ContentId.Create("classic.housing.10"));
			state.Housing.SetAddress(luxuryHousing.Id, 0, 0);

			FoodRestProjectionQueryService projectionQuery = new FoodRestProjectionQueryService(state, Catalog);
			FoodRestProjection luxuryProjection = projectionQuery.GetProjection();
			FoodRestOptionProjection sleep = FindRestOption(luxuryProjection, "classic.rest.2");
			ActionQueryService actionQuery = new ActionQueryService(state, Catalog.Actions, Catalog.Rest, Catalog.Housing);
			ActionQueryResult sleepAction = FindAction(actionQuery.GetActions(), "classic.rest.2");
			ActionForecast forecast = actionQuery.Preview(sleep.Id);

			Assert.AreEqual(471, basicSleep.DurationMinutes);
			Assert.AreEqual(384, sleep.DurationMinutes);
			Assert.AreEqual(384, sleepAction.DurationMinutes);
			Assert.AreEqual(864, forecast.After.TotalMinutes);
			Assert.AreEqual(85, sleep.EnergyAfter);
			Assert.AreEqual(48, FindRestOption(luxuryProjection, "classic.rest.4").DurationMinutes);
			Assert.AreEqual(30, Catalog.Actions.Get(ContentId.Create("classic.food.1")).DurationMinutes);

			foreach (FoodRestOptionProjection option in luxuryProjection.Rest)
			{
				RestDefinition definition = Catalog.Rest.Get(option.Id);

				Assert.AreEqual(definition.GetEffectiveDurationMinutes(luxuryHousing.Comfort), option.DurationMinutes);
			}

			CommandResult firstRest = CreateHandler(state).Handle(
				new PerformActionCommand(sleep.Id, sleep.DurationMinutes, Guid.NewGuid()));
			CommandResult secondRest = CreateHandler(state).Handle(
				new PerformActionCommand(sleep.Id, sleep.DurationMinutes, Guid.NewGuid()));

			Assert.IsTrue(firstRest.Succeeded, firstRest.ToString());
			Assert.IsTrue(secondRest.Succeeded, secondRest.ToString());
			Assert.AreEqual(480 + sleep.DurationMinutes * 2, state.Clock.TotalMinutes);
			Assert.AreEqual(384, FindRestOption(projectionQuery.GetProjection(), "classic.rest.2").DurationMinutes);
		}

		[Test]
		public void Command_WithUnadjustedRestDuration_IsRefusedWithoutMutation()
		{
			GameState state = NewGame();
			HousingDefinition luxuryHousing = Catalog.Housing.Get(ContentId.Create("classic.housing.10"));
			state.Housing.SetAddress(luxuryHousing.Id, 0, 0);
			GameStateSnapshot before = state.Capture();

			CommandResult result = CreateHandler(state).Handle(
				new PerformActionCommand(ContentId.Create("classic.rest.2"), 480, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InvalidDuration, result.Status);
			Assert.AreEqual(before.Minute, state.Clock.TotalMinutes);
			Assert.AreEqual(before.Character.Money.Cents, state.Character.MoneyMinor);
			Assert.AreEqual(before.Character.Energy, state.Character.Energy);
			Assert.AreEqual(before.Character.Satiety, state.Character.Satiety);
			Assert.AreEqual(before.Housing.ActiveHousingId, state.Housing.ActiveHousingId);
			Assert.AreEqual(before.FinancialJournal.Entries.Count, state.FinancialJournal.Capture().Entries.Count);
		}
	}
}