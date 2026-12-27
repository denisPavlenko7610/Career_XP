using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentTradeCommandHandlerTests
	{
		private static GameState CreateGameState()
		{
			StartingConfig starting = new StartingConfig(0, 0, 0, 80, 85, 480);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 1);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new PcEquipmentTradeCommandHandler(null, null));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullEquipment_ThrowsArgumentNullException()
		{
			GameState state = CreateGameState();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new PcEquipmentTradeCommandHandler(state, null));

			Assert.AreEqual("equipment", exception.ParamName);
		}
	}
}