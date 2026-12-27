using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentProjectionQueryServiceTests
	{
		private static GameState CreateState()
		{
			return GameState.StartNew(
				new StartingConfig(0, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				1);
		}

		private static ContentCatalog<PcEquipmentDefinition> CreateEquipmentCatalog()
		{
			return new ContentCatalog<PcEquipmentDefinition>(new PcEquipmentDefinition[0]);
		}

		private static ContentCatalog<PcPresetDefinition> CreatePresetCatalog()
		{
			return new ContentCatalog<PcPresetDefinition>(new PcPresetDefinition[0]);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PcEquipmentProjectionQueryService(
					null,
					CreateEquipmentCatalog(),
					CreatePresetCatalog()));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullEquipmentCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PcEquipmentProjectionQueryService(
					CreateState(),
					null,
					CreatePresetCatalog()));

			Assert.AreEqual("equipment", exception.ParamName);
		}

		[Test]
		public void Constructor_NullPresetCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PcEquipmentProjectionQueryService(
					CreateState(),
					CreateEquipmentCatalog(),
					null));

			Assert.AreEqual("presets", exception.ParamName);
		}

		[Test]
		public void GetProjection_MissingEquipmentState_ThrowsInvalidOperationException()
		{
			PcEquipmentProjectionQueryService service = new PcEquipmentProjectionQueryService(
				CreateState(),
				CreateEquipmentCatalog(),
				CreatePresetCatalog());

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => service.GetProjection());

			Assert.AreEqual("The game state has no PC equipment state", exception.Message);
		}
	}
}