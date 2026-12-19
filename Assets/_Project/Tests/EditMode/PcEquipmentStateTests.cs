using System.Collections.Generic;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentStateTests
	{
		[TestCase(PcEquipmentSlot.Cpu)]
		[TestCase(PcEquipmentSlot.Gpu)]
		[TestCase(PcEquipmentSlot.Ram)]
		[TestCase(PcEquipmentSlot.Ssd)]
		[TestCase(PcEquipmentSlot.Monitor)]
		[TestCase(PcEquipmentSlot.Internet)]
		public void Equip_MatchingSlot_StoresOneActiveItem(PcEquipmentSlot slot)
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition item = Equipment(slot, 1);
			state.TryAddOwnedItem(item);

			PcEquipmentChangeResult result = state.Equip(slot, item.Id);

			Assert.AreEqual(PcEquipmentChangeResult.Equipped, result);
			Assert.AreEqual(1, state.EquippedItemCount);
			Assert.IsTrue(state.TryGetEquippedItem(slot, out ContentId equippedItemId));
			Assert.AreEqual(item.Id, equippedItemId);
		}

		[Test]
		public void Equip_AllSlots_StoresExactlySixActiveItems()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentSlot[] slots =
			{
				PcEquipmentSlot.Cpu,
				PcEquipmentSlot.Gpu,
				PcEquipmentSlot.Ram,
				PcEquipmentSlot.Ssd,
				PcEquipmentSlot.Monitor,
				PcEquipmentSlot.Internet
			};

			foreach (PcEquipmentSlot slot in slots)
			{
				PcEquipmentDefinition item = Equipment(slot, 1);
				state.TryAddOwnedItem(item);

				Assert.AreEqual(PcEquipmentChangeResult.Equipped, state.Equip(slot, item.Id));
			}

			Assert.AreEqual(6, state.EquippedItemCount);
		}

		[Test]
		public void Rating_AllEquippedSlots_SumsWeightedContributions()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition[] items =
			{
				Equipment(PcEquipmentSlot.Cpu, 1, 2.5m),
				Equipment(PcEquipmentSlot.Gpu, 1, 1.5m),
				Equipment(PcEquipmentSlot.Ram, 1, 2m),
				Equipment(PcEquipmentSlot.Ssd, 1, 1.5m),
				Equipment(PcEquipmentSlot.Monitor, 1, 1m),
				Equipment(PcEquipmentSlot.Internet, 1, 1.5m)
			};

			foreach (PcEquipmentDefinition item in items)
			{
				state.TryAddOwnedItem(item);
				state.Equip(item.Slot, item.Id);
			}

			Assert.AreEqual(10m, state.RatingPoints);
			Assert.AreEqual(10, state.Rating);
		}

		[Test]
		public void Rating_ReplacingComponent_UsesOnlyTheNewWeightedContribution()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition[] items =
			{
				Equipment(PcEquipmentSlot.Cpu, 1, 2.5m),
				Equipment(PcEquipmentSlot.Gpu, 1, 1.5m),
				Equipment(PcEquipmentSlot.Ram, 1, 2m),
				Equipment(PcEquipmentSlot.Ssd, 1, 1.5m),
				Equipment(PcEquipmentSlot.Monitor, 1, 1m),
				Equipment(PcEquipmentSlot.Internet, 1, 1.5m)
			};

			foreach (PcEquipmentDefinition item in items)
			{
				state.TryAddOwnedItem(item);
				state.Equip(item.Slot, item.Id);
			}

			PcEquipmentDefinition upgradedCpu = Equipment(PcEquipmentSlot.Cpu, 2, 6.25m);
			state.TryAddOwnedItem(upgradedCpu);

			Assert.AreEqual(PcEquipmentChangeResult.Replaced, state.Equip(PcEquipmentSlot.Cpu, upgradedCpu.Id));
			Assert.AreEqual(13.75m, state.RatingPoints);
			Assert.AreEqual(14, state.Rating);
			Assert.AreEqual(6, state.EquippedItemCount);
		}

		[Test]
		public void ApplyPreset_AllOwnedComponents_ReplacesAllSlotsWithoutAddingPresetBonus()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition[] firstTier = EquipmentSet(1);
			PcEquipmentDefinition[] secondTier = EquipmentSet(2);

			foreach (PcEquipmentDefinition item in firstTier)
			{
				state.TryAddOwnedItem(item);
			}

			foreach (PcEquipmentDefinition item in secondTier)
			{
				state.TryAddOwnedItem(item);
			}

			PcPresetDefinition firstPreset = Preset(firstTier, 6);
			PcPresetDefinition secondPreset = Preset(secondTier, 12);

			Assert.AreEqual(PcEquipmentPresetResult.Applied, state.ApplyPreset(firstPreset));
			Assert.AreEqual(PcEquipmentPresetResult.Applied, state.ApplyPreset(secondPreset));
			Assert.AreEqual(PcEquipmentPresetResult.AlreadyApplied, state.ApplyPreset(secondPreset));
			Assert.AreEqual(6, state.EquippedItemCount);
			Assert.AreEqual(12m, state.RatingPoints);
			Assert.AreEqual(12, state.Rating);

			foreach (PcEquipmentDefinition item in secondTier)
			{
				Assert.IsTrue(state.TryGetEquippedItem(item.Slot, out ContentId equippedItemId));
				Assert.AreEqual(item.Id, equippedItemId);
			}
		}

		[Test]
		public void ApplyPreset_MissingOwnedComponent_LeavesCurrentLoadoutUnchanged()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition[] firstTier = EquipmentSet(1);
			PcEquipmentDefinition[] secondTier = EquipmentSet(2);

			foreach (PcEquipmentDefinition item in firstTier)
			{
				state.TryAddOwnedItem(item);
			}

			for (int index = 0; index < secondTier.Length - 1; index++)
			{
				state.TryAddOwnedItem(secondTier[index]);
			}

			state.ApplyPreset(Preset(firstTier, 6));

			Assert.AreEqual(PcEquipmentPresetResult.NotOwned, state.ApplyPreset(Preset(secondTier, 12)));
			Assert.AreEqual(6, state.EquippedItemCount);
			Assert.AreEqual(6, state.Rating);

			foreach (PcEquipmentDefinition item in firstTier)
			{
				Assert.IsTrue(state.TryGetEquippedItem(item.Slot, out ContentId equippedItemId));
				Assert.AreEqual(item.Id, equippedItemId);
			}
		}

		[Test]
		public void ApplyPreset_MismatchedExpectedRating_LeavesCurrentLoadoutUnchanged()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition[] firstTier = EquipmentSet(1);
			PcEquipmentDefinition[] secondTier = EquipmentSet(2);

			foreach (PcEquipmentDefinition item in firstTier)
			{
				state.TryAddOwnedItem(item);
			}

			foreach (PcEquipmentDefinition item in secondTier)
			{
				state.TryAddOwnedItem(item);
			}

			state.ApplyPreset(Preset(firstTier, 6));

			Assert.AreEqual(PcEquipmentPresetResult.InvalidPreset, state.ApplyPreset(Preset(secondTier, 13)));
			Assert.AreEqual(6, state.EquippedItemCount);
			Assert.AreEqual(6, state.Rating);

			foreach (PcEquipmentDefinition item in firstTier)
			{
				Assert.IsTrue(state.TryGetEquippedItem(item.Slot, out ContentId equippedItemId));
				Assert.AreEqual(item.Id, equippedItemId);
			}
		}

		[TestCase(0, 10000)]
		[TestCase(10, 10000)]
		[TestCase(25, 10682)]
		[TestCase(50, 11818)]
		[TestCase(85, 13409)]
		[TestCase(120, 15000)]
		[TestCase(121, 15000)]
		[TestCase(int.MaxValue, 15000)]
		public void EquipmentMultiplierBps_RatingBoundsAndProgression_AreDeterministic(int pcRating, int expectedMultiplierBps)
		{
			Assert.AreEqual(expectedMultiplierBps, PcRatingCalculator.EquipmentMultiplierBps(pcRating));
		}

		[Test]
		public void EquipmentMultiplierBps_NegativeRating_IsRejected()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => PcRatingCalculator.EquipmentMultiplierBps(-1));
		}

		[TestCase(0.49, 0)]
		[TestCase(0.5, 1)]
		[TestCase(13.5, 14)]
		[TestCase(119.49, 119)]
		[TestCase(119.5, 120)]
		[TestCase(500, 120)]
		public void Calculate_RatingPoints_RoundsAwayFromZeroAndClamps(decimal ratingPoints, int expectedRating)
		{
			Assert.AreEqual(expectedRating, PcRatingCalculator.Calculate(ratingPoints));
		}

		[Test]
		public void Calculate_NegativeRatingPoints_IsRejected()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => PcRatingCalculator.Calculate(-0.1m));
		}

		[Test]
		public void Equip_WrongSlot_LeavesLoadoutUnchanged()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition item = Equipment(PcEquipmentSlot.Cpu, 1);
			state.TryAddOwnedItem(item);

			PcEquipmentChangeResult result = state.Equip(PcEquipmentSlot.Gpu, item.Id);

			Assert.AreEqual(PcEquipmentChangeResult.WrongSlot, result);
			Assert.AreEqual(0, state.EquippedItemCount);
			Assert.IsFalse(state.TryGetEquippedItem(PcEquipmentSlot.Gpu, out ContentId equippedItemId));
		}

		[Test]
		public void Equip_Replacement_ReplacesOnlyTheMatchingSlot()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition oldCpu = Equipment(PcEquipmentSlot.Cpu, 1);
			PcEquipmentDefinition newCpu = Equipment(PcEquipmentSlot.Cpu, 2);
			PcEquipmentDefinition gpu = Equipment(PcEquipmentSlot.Gpu, 1);
			state.TryAddOwnedItem(oldCpu);
			state.TryAddOwnedItem(newCpu);
			state.TryAddOwnedItem(gpu);
			state.Equip(PcEquipmentSlot.Cpu, oldCpu.Id);
			state.Equip(PcEquipmentSlot.Gpu, gpu.Id);

			PcEquipmentChangeResult result = state.Equip(PcEquipmentSlot.Cpu, newCpu.Id);

			Assert.AreEqual(PcEquipmentChangeResult.Replaced, result);
			Assert.AreEqual(2, state.EquippedItemCount);
			Assert.IsTrue(state.TryGetEquippedItem(PcEquipmentSlot.Cpu, out ContentId equippedCpuId));
			Assert.AreEqual(newCpu.Id, equippedCpuId);
			Assert.IsTrue(state.TryGetEquippedItem(PcEquipmentSlot.Gpu, out ContentId equippedGpuId));
			Assert.AreEqual(gpu.Id, equippedGpuId);
		}

		[Test]
		public void TryAddOwnedItem_RepeatedId_DoesNotDuplicateOwnedOrEquippedItem()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition item = Equipment(PcEquipmentSlot.Cpu, 1);

			Assert.IsTrue(state.TryAddOwnedItem(item));
			Assert.IsFalse(state.TryAddOwnedItem(item));
			Assert.AreEqual(1, state.OwnedItemCount);
			Assert.AreEqual(PcEquipmentChangeResult.Equipped, state.Equip(PcEquipmentSlot.Cpu, item.Id));
			Assert.AreEqual(PcEquipmentChangeResult.AlreadyEquipped, state.Equip(PcEquipmentSlot.Cpu, item.Id));
			Assert.AreEqual(1, state.EquippedItemCount);
		}

		[Test]
		public void Equip_UnownedItem_IsRefusedWithoutChangingLoadout()
		{
			PcEquipmentState state = new PcEquipmentState();
			PcEquipmentDefinition item = Equipment(PcEquipmentSlot.Cpu, 1);

			PcEquipmentChangeResult result = state.Equip(PcEquipmentSlot.Cpu, item.Id);

			Assert.AreEqual(PcEquipmentChangeResult.NotOwned, result);
			Assert.AreEqual(0, state.EquippedItemCount);
		}

		[Test]
		public void Equip_UndefinedSlot_IsRejected()
		{
			PcEquipmentState state = new PcEquipmentState();

			Assert.Throws<System.ArgumentOutOfRangeException>(() => state.Equip((PcEquipmentSlot)0, ContentId.Create("classic.pc.cpu.1")));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => state.TryGetEquippedItem((PcEquipmentSlot)7, out ContentId itemId));
		}

		[Test]
		public void Definition_BoundaryValuesAreAcceptedAndInvalidValuesAreRejected()
		{
			PcEquipmentDefinition freeItem = new PcEquipmentDefinition(
				ContentId.Create("classic.pc.cpu.1"),
				"classic.pc.cpu.1.name",
				PcEquipmentSlot.Cpu,
				1,
				0,
				0.1m);

			Assert.AreEqual(0, freeItem.PriceMinor);
			Assert.AreEqual(0.1m, freeItem.RatingPoints);
			Assert.Throws<System.ArgumentException>(() => new PcEquipmentDefinition(
				ContentId.Create("classic.pc.cpu.invalid"),
				"classic.pc.cpu.invalid.name",
				(PcEquipmentSlot)0,
				1,
				0,
				1m));
			Assert.Throws<System.ArgumentException>(() => new PcEquipmentDefinition(
				ContentId.Create("classic.pc.cpu.invalid"),
				"classic.pc.cpu.invalid.name",
				PcEquipmentSlot.Cpu,
				0,
				0,
				1m));
			Assert.Throws<System.ArgumentException>(() => new PcEquipmentDefinition(
				ContentId.Create("classic.pc.cpu.invalid"),
				"classic.pc.cpu.invalid.name",
				PcEquipmentSlot.Cpu,
				1,
				-1,
				1m));
			Assert.Throws<System.ArgumentException>(() => new PcEquipmentDefinition(
				ContentId.Create("classic.pc.cpu.invalid"),
				"classic.pc.cpu.invalid.name",
				PcEquipmentSlot.Cpu,
				1,
				0,
				0m));
		}

		private static PcEquipmentDefinition Equipment(PcEquipmentSlot slot, int tier)
		{
			return Equipment(slot, tier, 1m);
		}

		private static PcEquipmentDefinition Equipment(PcEquipmentSlot slot, int tier, decimal ratingPoints)
		{
			string slotId = slot.ToString().ToLowerInvariant();

			return new PcEquipmentDefinition(
				ContentId.Create("classic.pc." + slotId + "." + tier),
				"classic.pc." + slotId + "." + tier + ".name",
				slot,
				tier,
				0,
				ratingPoints);
		}

		private static PcEquipmentDefinition[] EquipmentSet(int tier)
		{
			PcEquipmentSlot[] slots =
			{
				PcEquipmentSlot.Cpu,
				PcEquipmentSlot.Gpu,
				PcEquipmentSlot.Ram,
				PcEquipmentSlot.Ssd,
				PcEquipmentSlot.Monitor,
				PcEquipmentSlot.Internet
			};
			PcEquipmentDefinition[] items = new PcEquipmentDefinition[slots.Length];

			for (int index = 0; index < slots.Length; index++)
			{
				items[index] = Equipment(slots[index], tier, tier);
			}

			return items;
		}

		private static PcPresetDefinition Preset(PcEquipmentDefinition[] items, int expectedRating)
		{
			List<ContentId> equipmentIds = new List<ContentId>();

			foreach (PcEquipmentDefinition item in items)
			{
				equipmentIds.Add(item.Id);
			}

			return new PcPresetDefinition(
				ContentId.Create("test.preset." + items[0].Tier),
				"test.preset." + items[0].Tier + ".name",
				items[0].Tier,
				0,
				expectedRating,
				equipmentIds);
		}
	}
}