using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TransportCatalogTests
	{
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		[Test]
		public void Load_ContainsTenUniqueTransportsWithExpectedPricesAndEffects()
		{
			long[] expectedPrices = { 8000, 35000, 150000, 500000, 1200000, 1800000, 3000000, 7500000, 15000000, 40000000 };
			int[] expectedEffects = { 400, 800, 1200, 1600, 2000, 2400, 2800, 3200, 3600, 4000 };
			long[] expectedMaintenanceMinorMonthly = { 80, 350, 1500, 5000, 12000, 18000, 30000, 75000, 150000, 400000 };

			Assert.AreEqual(10, Catalog.Transports.Count);

			for (int index = 0; index < Catalog.Transports.Count; index++)
			{
				TransportDefinition definition = Catalog.Transports.All[index];

				Assert.AreEqual(ContentId.Create("classic.transport." + (index + 1).ToString("00")), definition.Id);
				Assert.AreEqual(expectedPrices[index], definition.PriceMinor);
				Assert.AreEqual(expectedEffects[index], definition.TravelTimeReductionBps);
				Assert.AreEqual(4000, definition.ResaleBps);
				Assert.AreEqual(expectedMaintenanceMinorMonthly[index], definition.MaintenanceMinorMonthly);
				Assert.AreEqual(expectedPrices[index] * 40 / 100, definition.GetResaleValueMinor());

				for (int otherIndex = index + 1; otherIndex < Catalog.Transports.Count; otherIndex++)
				{
					Assert.AreNotEqual(definition.Id, Catalog.Transports.All[otherIndex].Id);
				}
			}
		}

		[Test]
		public void Definition_ValidatesPriceAndTravelReductionBoundaries()
		{
			TransportDefinition minimum = new TransportDefinition(ContentId.Create("test.transport.minimum"), "test.transport.minimum", 1, 1, 4000, 1);
			TransportDefinition maximum = new TransportDefinition(
				ContentId.Create("test.transport.maximum"),
				"test.transport.maximum",
				1,
				TransportDefinition.MaximumTravelTimeReductionBps,
				4000,
				1);

			Assert.AreEqual(1, minimum.TravelTimeReductionBps);
			Assert.AreEqual(TransportDefinition.MaximumTravelTimeReductionBps, maximum.TravelTimeReductionBps);
			Assert.Throws<ArgumentException>(() => new TransportDefinition(ContentId.Create("test.transport.zero-price"), "name", 0, 1));
			Assert.Throws<ArgumentException>(() => new TransportDefinition(ContentId.Create("test.transport.negative-price"), "name", -1, 1));
			Assert.Throws<ArgumentException>(() => new TransportDefinition(ContentId.Create("test.transport.zero-effect"), "name", 1, 0));
			Assert.Throws<ArgumentException>(() => new TransportDefinition(
				ContentId.Create("test.transport.over-limit"),
				"name",
				1,
				TransportDefinition.MaximumTravelTimeReductionBps + 1));
			Assert.Throws<ArgumentException>(() => new TransportDefinition(
				ContentId.Create("test.transport.invalid-resale"),
				"name",
				1,
				1,
				10000,
				1));
			Assert.Throws<ArgumentException>(() => new TransportDefinition(
				ContentId.Create("test.transport.negative-maintenance"),
				"name",
				1,
				1,
				4000,
				-1));
		}

		[Test]
		public void GetEffectiveTravelDurationMinutes_AppliesReductionAndRoundsUp()
		{
			TransportDefinition definition = Catalog.Transports.Get(ContentId.Create("classic.transport.01"));

			int effectiveDurationMinutes = definition.GetEffectiveTravelDurationMinutes(60);

			Assert.AreEqual(58, effectiveDurationMinutes);
		}

		[Test]
		public void GetEffectiveTravelDurationMinutes_MinimumPositiveDuration_ReturnsOne()
		{
			TransportDefinition definition = new TransportDefinition(
				ContentId.Create("test.transport.maximum"),
				"test.transport.maximum",
				1,
				TransportDefinition.MaximumTravelTimeReductionBps,
				4000,
				1);

			int effectiveDurationMinutes = definition.GetEffectiveTravelDurationMinutes(1);

			Assert.AreEqual(1, effectiveDurationMinutes);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void GetEffectiveTravelDurationMinutes_NonPositiveDuration_ThrowsArgumentOutOfRangeException(int durationMinutes)
		{
			TransportDefinition definition = Catalog.Transports.Get(ContentId.Create("classic.transport.01"));

			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => definition.GetEffectiveTravelDurationMinutes(durationMinutes));

			Assert.AreEqual("durationMinutes", exception.ParamName);
		}

		[Test]
		public void State_AllowsOneActiveTransportAndRefusesUnknownIdsAtomically()
		{
			TransportState state = new TransportState();
			ContentId firstId = ContentId.Create("classic.transport.01");
			ContentId secondId = ContentId.Create("classic.transport.02");

			Assert.IsNull(state.ActiveTransportId);
			Assert.IsTrue(state.SetActiveTransport(firstId, Catalog.Transports));
			Assert.AreEqual(firstId, state.ActiveTransportId.Value);
			Assert.IsFalse(state.SetActiveTransport(ContentId.Create("classic.transport.unknown"), Catalog.Transports));
			Assert.AreEqual(firstId, state.ActiveTransportId.Value);
			Assert.IsTrue(state.SetActiveTransport(secondId, Catalog.Transports));
			Assert.AreEqual(secondId, state.Capture().ActiveTransportId.Value);
			Assert.IsTrue(state.SetActiveTransport(null, Catalog.Transports));
			Assert.IsFalse(state.ActiveTransportId.HasValue);
		}
	}
}