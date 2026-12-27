using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PropertyProjectionQueryServiceTests
	{
		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ContentCatalog<HousingDefinition> housing = new ContentCatalog<HousingDefinition>(Array.Empty<HousingDefinition>());
			ContentCatalog<TransportDefinition> transport = new ContentCatalog<TransportDefinition>(Array.Empty<TransportDefinition>());
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PropertyProjectionQueryService(null, housing, transport));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullHousing_ThrowsArgumentNullException()
		{
			GameState state = CreateState();
			ContentCatalog<TransportDefinition> transport = new ContentCatalog<TransportDefinition>(Array.Empty<TransportDefinition>());
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PropertyProjectionQueryService(state, null, transport));

			Assert.AreEqual("housing", exception.ParamName);
		}

		[Test]
		public void Constructor_NullTransport_ThrowsArgumentNullException()
		{
			GameState state = CreateState();
			ContentCatalog<HousingDefinition> housing = new ContentCatalog<HousingDefinition>(Array.Empty<HousingDefinition>());
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PropertyProjectionQueryService(state, housing, null));

			Assert.AreEqual("transport", exception.ParamName);
		}

		private static GameState CreateState()
		{
			return GameState.StartNew(
				new StartingConfig(0, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}
	}
}