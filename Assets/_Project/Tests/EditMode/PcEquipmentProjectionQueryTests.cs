using System;
using System.Globalization;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentProjectionQueryTests
	{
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

		[Test]
		public void GetProjection_StartingPc_PredictsActualPurchaseRatingAndBalance()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 15000, 1);
			PcEquipmentProjection projection = new PcEquipmentProjectionQueryService(state, catalog.Equipment).GetProjection();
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

		[TestCase(6249, false)]
		[TestCase(6250, true)]
		public void GetProjection_ReplacementAtFullPriceBoundary_MatchesPurchase(long balanceMinor, bool expectedCanPurchase)
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, balanceMinor, 5);
			PcEquipmentDefinition candidate = GetItem(catalog, PcEquipmentSlot.Cpu, 2);
			PcEquipmentProjection projection = new PcEquipmentProjectionQueryService(state, catalog.Equipment).GetProjection();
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