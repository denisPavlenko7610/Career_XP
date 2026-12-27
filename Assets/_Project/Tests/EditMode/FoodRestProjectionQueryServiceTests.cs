using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class FoodRestProjectionQueryServiceTests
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
				new StartingConfig(15000, 0, 0, 80, 85, 480),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				17);
		}

		private static ContentCatalog<ActionDefinition> CreateActionCatalog(
			ContentId actionId,
			bool includeAction,
			long? costMinor = null,
			int? durationMinutes = null)
		{
			List<ActionDefinition> actions = new List<ActionDefinition>();

			foreach (ActionDefinition action in Catalog.Actions.All)
			{
				ActionDefinition catalogAction = action;

				if (action.Id == actionId)
				{
					if (!includeAction)
					{
						continue;
					}

					catalogAction = new ActionDefinition(
						action.Id,
						action.NameKey,
						durationMinutes ?? action.DurationMinutes,
						costMinor ?? action.CostMinor,
						action.Requirements,
						action.Effects,
						action.CooldownMinutes,
						action.HandlerId,
						action.RequiresTravel);
				}

				actions.Add(catalogAction);
			}

			return new ContentCatalog<ActionDefinition>(actions);
		}

		private static ClassicCatalog WithActions(ContentCatalog<ActionDefinition> actions)
		{
			return new ClassicCatalog(
				actions,
				Catalog.Food,
				Catalog.Rest,
				Catalog.Housing,
				Catalog.Ranks,
				Catalog.Gigs,
				Catalog.Equipment,
				Catalog.Presets,
				Catalog.Software,
				Catalog.Education,
				Catalog.Courses,
				Catalog.QuizQuestions,
				Catalog.Tournaments,
				Catalog.Transports,
				Catalog.Businesses,
				Catalog.CorporationRequirements);
		}

		private static void AssertProjectionThrows(ClassicCatalog catalog, string messagePrefix)
		{
			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => new FoodRestProjectionQueryService(NewGame(), catalog).GetProjection());

			StringAssert.StartsWith(messagePrefix, exception.Message);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new FoodRestProjectionQueryService(null, Catalog));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new FoodRestProjectionQueryService(NewGame(), null));

			Assert.AreEqual("catalog", exception.ParamName);
		}

		[Test]
		public void GetProjection_ValidCatalog_ProjectsFoodAndRestOptions()
		{
			FoodRestProjection projection = new FoodRestProjectionQueryService(NewGame(), Catalog).GetProjection();

			Assert.AreEqual(Catalog.Food.Count, projection.Food.Count);
			Assert.AreEqual(Catalog.Rest.Count, projection.Rest.Count);

			for (int index = 0; index < Catalog.Food.Count; index++)
			{
				FoodDefinition definition = Catalog.Food.All[index];
				FoodRestOptionProjection option = projection.Food[index];

				Assert.AreEqual(definition.Id, option.Id);
				Assert.AreEqual(definition.PriceMinor, option.CostMinor);
				Assert.AreEqual(definition.DurationMinutes, option.DurationMinutes);
			}

			for (int index = 0; index < Catalog.Rest.Count; index++)
			{
				RestDefinition definition = Catalog.Rest.All[index];
				FoodRestOptionProjection option = projection.Rest[index];

				Assert.AreEqual(definition.Id, option.Id);
				Assert.AreEqual(definition.PriceMinor, option.CostMinor);
				Assert.Greater(option.DurationMinutes, 0);
			}
		}

		[Test]
		public void GetProjection_FoodActionMissing_ThrowsInvalidOperationException()
		{
			ContentId foodId = Catalog.Food.All[0].Id;
			ClassicCatalog catalog = WithActions(CreateActionCatalog(foodId, false));

			AssertProjectionThrows(catalog, "Food catalog does not match its action: ");
		}

		[Test]
		public void GetProjection_FoodActionCostMismatch_ThrowsInvalidOperationException()
		{
			FoodDefinition food = Catalog.Food.All[0];
			ContentCatalog<ActionDefinition> actions = CreateActionCatalog(food.Id, true, costMinor: food.PriceMinor + 1);

			AssertProjectionThrows(WithActions(actions), "Food catalog does not match its action: ");
		}

		[Test]
		public void GetProjection_FoodActionDurationMismatch_ThrowsInvalidOperationException()
		{
			FoodDefinition food = Catalog.Food.All[0];
			ContentCatalog<ActionDefinition> actions = CreateActionCatalog(food.Id, true, durationMinutes: food.DurationMinutes + 1);

			AssertProjectionThrows(WithActions(actions), "Food catalog does not match its action: ");
		}

		[Test]
		public void GetProjection_RestActionMissing_ThrowsInvalidOperationException()
		{
			ContentId restId = Catalog.Rest.All[0].Id;
			ClassicCatalog catalog = WithActions(CreateActionCatalog(restId, false));

			AssertProjectionThrows(catalog, "Rest catalog does not match its action: ");
		}

		[Test]
		public void GetProjection_RestActionCostMismatch_ThrowsInvalidOperationException()
		{
			RestDefinition rest = Catalog.Rest.All[0];
			ContentCatalog<ActionDefinition> actions = CreateActionCatalog(rest.Id, true, costMinor: rest.PriceMinor + 1);

			AssertProjectionThrows(WithActions(actions), "Rest catalog does not match its action: ");
		}
	}
}