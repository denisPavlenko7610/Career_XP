using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class FoodRestProjectionQueryTests
	{
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame(int satiety = 80, int energy = 85, long moneyMinor = 15000)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, satiety, energy, 480),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				17);
		}

		private static FoodRestOptionProjection Find(
			IReadOnlyList<FoodRestOptionProjection> options,
			string id)
		{
			ContentId expectedId = ContentId.Create(id);

			foreach (FoodRestOptionProjection option in options)
			{
				if (option.Id == expectedId)
				{
					return option;
				}
			}

			Assert.Fail("Food or rest option was not found: " + id);

			return null;
		}

		[Test]
		public void GetProjection_UsesExactPostActionNeedsAndPreservesState()
		{
			GameState state = NewGame();
			FoodRestProjection projection = new FoodRestProjectionQueryService(state, Catalog).GetProjection();
			FoodRestOptionProjection sandwich = Find(projection.Food, "classic.food.2");
			FoodRestOptionProjection sleep = Find(projection.Rest, "classic.rest.2");

			Assert.AreEqual(8, projection.Food.Count);
			Assert.AreEqual(6, projection.Rest.Count);
			Assert.AreEqual(200, sandwich.CostMinor);
			Assert.AreEqual(15, sandwich.DurationMinutes);
			Assert.IsTrue(sandwich.IsAvailable);
			Assert.AreEqual(80, sandwich.SatietyBefore);
			Assert.AreEqual(98, sandwich.SatietyAfter);
			Assert.AreEqual(85, sandwich.EnergyBefore);
			Assert.AreEqual(85, sandwich.EnergyAfter);
			Assert.AreEqual(471, sleep.DurationMinutes);
			Assert.AreEqual(57, sleep.SatietyAfter);
			Assert.AreEqual(100, sleep.EnergyAfter);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(85, state.Character.Energy);
		}

		[Test]
		public void GetProjection_ExplainsInsufficientFundsAndAllowsExactCost()
		{
			GameState lowBalanceState = NewGame(moneyMinor: 199);
			FoodRestProjection lowBalanceProjection = new FoodRestProjectionQueryService(lowBalanceState, Catalog).GetProjection();
			FoodRestOptionProjection sandwich = Find(lowBalanceProjection.Food, "classic.food.2");
			FoodRestOptionProjection freeRest = Find(lowBalanceProjection.Rest, "classic.rest.1");

			Assert.IsFalse(sandwich.IsAvailable);
			Assert.AreEqual(RequirementFailure.NotEnoughMoney, sandwich.Failure);
			Assert.AreEqual(80, sandwich.SatietyAfter);
			Assert.IsTrue(freeRest.IsAvailable);
			Assert.AreEqual(480, lowBalanceState.Clock.TotalMinutes);
			Assert.AreEqual(199, lowBalanceState.Character.MoneyMinor);
			Assert.AreEqual(80, lowBalanceState.Character.Satiety);

			GameState exactBalanceState = NewGame(moneyMinor: 200);
			FoodRestProjection exactBalanceProjection = new FoodRestProjectionQueryService(exactBalanceState, Catalog).GetProjection();
			FoodRestOptionProjection exactCostSandwich = Find(exactBalanceProjection.Food, "classic.food.2");

			Assert.IsTrue(exactCostSandwich.IsAvailable);
			Assert.AreEqual(RequirementFailure.None, exactCostSandwich.Failure);
			Assert.AreEqual(200, exactCostSandwich.CostMinor);
		}

		[Test]
		public void TryGetProjection_WithClassicCatalogIncludesFoodAndRest()
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(NewGame(), 17, 1));
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, Catalog);

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);
				Assert.IsNotNull(projection.FoodRest);
				Assert.AreEqual(8, projection.FoodRest.Food.Count);
				Assert.AreEqual(6, projection.FoodRest.Rest.Count);
			}
		}
	}
}