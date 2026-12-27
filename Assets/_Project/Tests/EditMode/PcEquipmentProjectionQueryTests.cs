using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentProjectionQueryTests
	{
		private static PcEquipmentProjection CreateProjection(
			int currentRating,
			long balanceMinor,
			IEnumerable<PcEquipmentSlotProjection> slots,
			IEnumerable<PcPresetProjection> presets)
		{
			ConstructorInfo constructor = typeof(PcEquipmentProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(int),
					typeof(long),
					typeof(IEnumerable<PcEquipmentSlotProjection>),
					typeof(IEnumerable<PcPresetProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "PcEquipmentProjection constructor was not found");

			return (PcEquipmentProjection)constructor.Invoke(new object[]
			{
				currentRating,
				balanceMinor,
				slots,
				presets
			});
		}

		private static TException AssertConstructorThrows<TException>(
			int currentRating,
			long balanceMinor,
			IEnumerable<PcEquipmentSlotProjection> slots,
			IEnumerable<PcPresetProjection> presets)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(currentRating, balanceMinor, slots, presets));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static ClassicCatalog LoadCatalog()
		{
			string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(gameDataRoot, path), Encoding.UTF8));

			return loader.Load();
		}

		private static PcEquipmentState CreateEquipment(ClassicCatalog catalog, int tier)
		{
			ContentId presetId = ContentId.Create("classic.preset." + tier.ToString(CultureInfo.InvariantCulture));
			PcPresetDefinition preset = catalog.Presets.Get(presetId);
			PcEquipmentState equipment = new PcEquipmentState(catalog.Equipment.All);

			foreach (ContentId itemId in preset.EquipmentIds)
			{
				Assert.IsTrue(equipment.TryAddOwnedItem(catalog.Equipment.Get(itemId)));
			}

			Assert.AreEqual(PcEquipmentPresetResult.Applied, equipment.ApplyPreset(preset));

			return equipment;
		}

		private static GameState CreateState(ClassicCatalog catalog, long moneyMinor, int tier)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, tier));
		}

		private static PcEquipmentDefinition GetItem(ClassicCatalog catalog, PcEquipmentSlot slot, int tier)
		{
			foreach (PcEquipmentDefinition item in catalog.Equipment.All)
			{
				if (item.Slot == slot && item.Tier == tier)
				{
					return item;
				}
			}

			Assert.Fail("The equipment catalog is missing the requested slot tier");

			return null;
		}

		private static PcEquipmentItemProjection GetItemProjection(
			PcEquipmentProjection projection,
			PcEquipmentSlot slot,
			ContentId itemId)
		{
			foreach (PcEquipmentSlotProjection slotProjection in projection.Slots)
			{
				if (slotProjection.Slot != slot)
				{
					continue;
				}

				foreach (PcEquipmentItemProjection item in slotProjection.Items)
				{
					if (item.Id == itemId)
					{
						return item;
					}
				}
			}

			Assert.Fail("The equipment projection is missing the requested item");

			return null;
		}

		private static PcPresetProjection GetPresetProjection(PcEquipmentProjection projection, ContentId presetId)
		{
			foreach (PcPresetProjection preset in projection.Presets)
			{
				if (preset.Id == presetId)
				{
					return preset;
				}
			}

			Assert.Fail("The equipment projection is missing the requested preset");

			return null;
		}

		[Test]
		public void Constructor_MinimumValues_ProjectsEmptyCollections()
		{
			PcEquipmentProjection projection = CreateProjection(
				0,
				0,
				new PcEquipmentSlotProjection[0],
				new PcPresetProjection[0]);

			Assert.AreEqual(0, projection.CurrentRating);
			Assert.AreEqual(0, projection.BalanceMinor);
			Assert.AreEqual(0, projection.Slots.Count);
			Assert.AreEqual(0, projection.Presets.Count);
		}

		[Test]
		public void Constructor_NegativeCurrentRating_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				-1,
				0,
				new PcEquipmentSlotProjection[0],
				new PcPresetProjection[0]);

			Assert.AreEqual("currentRating", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeBalanceMinor_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				0,
				-1,
				new PcEquipmentSlotProjection[0],
				new PcPresetProjection[0]);

			Assert.AreEqual("balanceMinor", exception.ParamName);
		}

		[Test]
		public void Constructor_NullSlots_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				0,
				0,
				null,
				new PcPresetProjection[0]);

			Assert.AreEqual("slots", exception.ParamName);
		}

		[Test]
		public void Constructor_NullPresets_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				0,
				0,
				new PcEquipmentSlotProjection[0],
				null);

			Assert.AreEqual("presets", exception.ParamName);
		}

		[Test]
		public void GetProjection_StartingPc_PredictsActualPurchaseRatingAndBalance()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 15000, 1);
			PcEquipmentProjection projection = new PcEquipmentProjectionQueryService(state, catalog.Equipment, catalog.Presets).GetProjection();
			PcEquipmentDefinition candidate = GetItem(catalog, PcEquipmentSlot.Cpu, 2);
			PcEquipmentItemProjection forecast = GetItemProjection(projection, PcEquipmentSlot.Cpu, candidate.Id);

			Assert.AreEqual(6, projection.Slots.Count);
			Assert.AreEqual(10, projection.CurrentRating);
			Assert.AreEqual(15000, projection.BalanceMinor);
			Assert.AreEqual(6250, forecast.PriceMinor);
			Assert.AreEqual(0, forecast.SaleRefundMinor);
			Assert.AreEqual(6250, forecast.NetCostMinor);
			Assert.AreEqual(14, forecast.ProjectedPcRating);
			Assert.IsTrue(forecast.CanPurchase);

			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(state, catalog.Equipment);
			CommandResult result = handler.Handle(new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				candidate.Id,
				Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(forecast.ProjectedPcRating, state.Equipment.Rating);
			Assert.AreEqual(-forecast.NetCostMinor, result.MoneyDeltaMinor);
			Assert.AreEqual(projection.BalanceMinor - forecast.NetCostMinor, state.Character.MoneyMinor);
		}

		[Test]
		public void GetProjection_ExposesPresetsAndMarksOnlyExactCurrentBuildWithoutBonus()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 15000, 1);
			PcEquipmentProjection projection = new PcEquipmentProjectionQueryService(state, catalog.Equipment, catalog.Presets).GetProjection();
			int currentPresetCount = 0;

			Assert.AreEqual(5, projection.Presets.Count);
			Assert.AreEqual(10, projection.CurrentRating);

			foreach (PcPresetDefinition definition in catalog.Presets.All)
			{
				PcPresetProjection preset = GetPresetProjection(projection, definition.Id);
				Assert.AreEqual(definition.Tier, preset.Tier);
				Assert.AreEqual(definition.ExpectedPriceMinor, preset.ExpectedPriceMinor);
				Assert.AreEqual(definition.ExpectedRating, preset.ExpectedRating);

				if (preset.IsCurrentConfiguration)
				{
					currentPresetCount++;
					Assert.AreEqual(ContentId.Create("classic.preset.1"), preset.Id);
				}
			}

			foreach (PcEquipmentSlotProjection slot in projection.Slots)
			{
				Assert.AreEqual(1, slot.CurrentItemTier);
			}

			Assert.AreEqual(1, currentPresetCount);
		}

		[Test]
		public void GetProjection_MixedBuildDoesNotMatchPresetOrAddPresetRating()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 15000, 1);
			PcEquipmentDefinition upgradedCpu = GetItem(catalog, PcEquipmentSlot.Cpu, 2);
			Assert.IsTrue(state.Equipment.TryAddOwnedItem(upgradedCpu));
			Assert.AreEqual(PcEquipmentChangeResult.Replaced, state.Equipment.Equip(PcEquipmentSlot.Cpu, upgradedCpu.Id));
			PcEquipmentProjection projection = new PcEquipmentProjectionQueryService(state, catalog.Equipment, catalog.Presets).GetProjection();

			Assert.AreEqual(14, projection.CurrentRating);
			Assert.IsFalse(projection.Presets[0].IsCurrentConfiguration);
			Assert.IsFalse(projection.Presets[1].IsCurrentConfiguration);
			Assert.IsFalse(projection.Presets[2].IsCurrentConfiguration);
			Assert.IsFalse(projection.Presets[3].IsCurrentConfiguration);
			Assert.IsFalse(projection.Presets[4].IsCurrentConfiguration);
		}

		[TestCase(6249, false)]
		[TestCase(6250, true)]
		public void GetProjection_ReplacementAtFullPriceBoundary_MatchesPurchase(long balanceMinor, bool expectedCanPurchase)
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, balanceMinor, 5);
			PcEquipmentDefinition candidate = GetItem(catalog, PcEquipmentSlot.Cpu, 2);
			PcEquipmentProjection projection = new PcEquipmentProjectionQueryService(state, catalog.Equipment, catalog.Presets).GetProjection();
			PcEquipmentItemProjection forecast = GetItemProjection(projection, PcEquipmentSlot.Cpu, candidate.Id);

			Assert.AreEqual(60000, forecast.SaleRefundMinor);
			Assert.AreEqual(-53750, forecast.NetCostMinor);
			Assert.AreEqual(96, forecast.ProjectedPcRating);
			Assert.AreEqual(expectedCanPurchase, forecast.CanPurchase);

			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(state, catalog.Equipment);
			CommandResult result = handler.Handle(new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				candidate.Id,
				Guid.NewGuid()));

			Assert.AreEqual(expectedCanPurchase, result.Succeeded);

			if (expectedCanPurchase)
			{
				Assert.AreEqual(forecast.ProjectedPcRating, state.Equipment.Rating);
				Assert.AreEqual(-forecast.NetCostMinor, result.MoneyDeltaMinor);
				Assert.AreEqual(balanceMinor - forecast.NetCostMinor, state.Character.MoneyMinor);
			}
			else
			{
				Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
				Assert.AreEqual(120, state.Equipment.Rating);
				Assert.AreEqual(balanceMinor, state.Character.MoneyMinor);
			}
		}
	}
}