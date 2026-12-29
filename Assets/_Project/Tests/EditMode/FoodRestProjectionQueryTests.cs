using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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

		private static FoodRestOptionProjection CreateOption(
			ContentId id,
			string nameKey,
			long costMinor,
			int durationMinutes,
			GameSnapshot before,
			GameSnapshot after,
			bool isAvailable,
			RequirementFailure failure)
		{
			ConstructorInfo constructor = typeof(FoodRestOptionProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(ContentId),
					typeof(string),
					typeof(long),
					typeof(int),
					typeof(GameSnapshot),
					typeof(GameSnapshot),
					typeof(bool),
					typeof(RequirementFailure)
				},
				null);
			Assert.IsNotNull(constructor, "FoodRestOptionProjection constructor was not found");

			return (FoodRestOptionProjection)constructor.Invoke(new object[]
			{
				id,
				nameKey,
				costMinor,
				durationMinutes,
				before,
				after,
				isAvailable,
				failure
			});
		}

		private static TException AssertOptionThrows<TException>(
			ContentId id,
			string nameKey,
			long costMinor,
			int durationMinutes)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateOption(
					id,
					nameKey,
					costMinor,
					durationMinutes,
					default(GameSnapshot),
					default(GameSnapshot),
					true,
					RequirementFailure.None));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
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

			Assert.AreEqual(14, projection.Food.Count);
			Assert.AreEqual(12, projection.Rest.Count);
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
				Assert.AreEqual(14, projection.FoodRest.Food.Count);
				Assert.AreEqual(12, projection.FoodRest.Rest.Count);
			}
		}

		[Test]
		public void Constructor_ValidMinimumCostAndDuration_ProjectsValues()
		{
			ContentId id = ContentId.Create("classic.food.minimum");
			FoodRestOptionProjection projection = CreateOption(
				id,
				"classic.food.minimum.name",
				0,
				1,
				default(GameSnapshot),
				default(GameSnapshot),
				true,
				RequirementFailure.None);

			Assert.AreEqual(id, projection.Id);
			Assert.AreEqual("classic.food.minimum.name", projection.NameKey);
			Assert.AreEqual(0, projection.CostMinor);
			Assert.AreEqual(1, projection.DurationMinutes);
			Assert.AreEqual(0, projection.SatietyBefore);
			Assert.AreEqual(0, projection.SatietyAfter);
			Assert.AreEqual(0, projection.EnergyBefore);
			Assert.AreEqual(0, projection.EnergyAfter);
			Assert.IsTrue(projection.IsAvailable);
			Assert.AreEqual(RequirementFailure.None, projection.Failure);
		}

		[Test]
		public void Constructor_InvalidId_ThrowsArgumentException()
		{
			ArgumentException exception = AssertOptionThrows<ArgumentException>(default(ContentId), "food.name", 0, 1);

			Assert.AreEqual("id", exception.ParamName);
			StringAssert.Contains("A food or rest action requires a valid id", exception.Message);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Constructor_WhiteSpaceNameKey_ThrowsArgumentException(string nameKey)
		{
			ArgumentException exception = AssertOptionThrows<ArgumentException>(
				ContentId.Create("classic.food.test"),
				nameKey,
				0,
				1);

			Assert.AreEqual("nameKey", exception.ParamName);
			StringAssert.Contains("A food or rest action requires a name key", exception.Message);
		}

		[TestCase(-1L)]
		[TestCase(long.MinValue)]
		public void Constructor_NegativeCost_ThrowsArgumentOutOfRangeException(long costMinor)
		{
			ArgumentOutOfRangeException exception = AssertOptionThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.food.test"),
				"food.name",
				costMinor,
				1);

			Assert.AreEqual("costMinor", exception.ParamName);
			StringAssert.Contains("cost must not be negative", exception.Message);
		}

		[TestCase(0)]
		[TestCase(-1)]
		[TestCase(int.MinValue)]
		public void Constructor_NonPositiveDuration_ThrowsArgumentOutOfRangeException(int durationMinutes)
		{
			ArgumentOutOfRangeException exception = AssertOptionThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.food.test"),
				"food.name",
				0,
				durationMinutes);

			Assert.AreEqual("durationMinutes", exception.ParamName);
			StringAssert.Contains("duration must be positive", exception.Message);
		}
	}
}