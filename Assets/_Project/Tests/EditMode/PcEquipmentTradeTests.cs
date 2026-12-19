using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentTradeTests
	{
		private static PcEquipmentDefinition OldCpu
		{
			get { return Equipment("test.cpu.old", 1, 1000, 2.5m); }
		}

		private static PcEquipmentDefinition NewCpu
		{
			get { return Equipment("test.cpu.new", 2, 5000, 5m); }
		}

		private static PcEquipmentDefinition Equipment(string id, int tier, long priceMinor, decimal ratingPoints)
		{
			return new PcEquipmentDefinition(
				ContentId.Create(id),
				id + ".name",
				PcEquipmentSlot.Cpu,
				tier,
				priceMinor,
				ratingPoints);
		}

		private static PcEquipmentState CreateEquipmentState(PcEquipmentDefinition oldCpu, PcEquipmentDefinition newCpu)
		{
			PcEquipmentState equipment = new PcEquipmentState(new[] { oldCpu, newCpu });
			equipment.TryAddOwnedItem(oldCpu);
			equipment.Equip(oldCpu.Slot, oldCpu.Id);

			return equipment;
		}

		private static GameState CreateGameState(long balanceMinor, PcEquipmentState equipment)
		{
			StartingConfig starting = new StartingConfig(balanceMinor, 0, 0, 80, 85, 480);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 1, equipment);
		}

		[Test]
		public void Purchase_ReplacesAndSellsOldItem_ChargesFullPriceBeforeRefund()
		{
			PcEquipmentDefinition oldCpu = OldCpu;
			PcEquipmentDefinition newCpu = NewCpu;
			PcEquipmentState equipment = CreateEquipmentState(oldCpu, newCpu);
			Wallet wallet = new Wallet(Money.FromCents(10000));

			PcEquipmentTradeResult result = equipment.Purchase(newCpu, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(PcEquipmentTradeResult.Purchased, result);
			Assert.AreEqual(-4600, moneyDeltaMinor);
			Assert.AreEqual(5400, wallet.Balance.Cents);
			Assert.IsFalse(equipment.IsOwned(oldCpu.Id));
			Assert.IsTrue(equipment.IsOwned(newCpu.Id));
			Assert.IsTrue(equipment.TryGetEquippedItem(PcEquipmentSlot.Cpu, out ContentId equippedId));
			Assert.AreEqual(newCpu.Id, equippedId);
			Assert.AreEqual(5m, equipment.RatingPoints);
		}

		[Test]
		public void Purchase_InsufficientFullPrice_LeavesWalletAndLoadoutUnchanged()
		{
			PcEquipmentDefinition oldCpu = OldCpu;
			PcEquipmentDefinition newCpu = NewCpu;
			PcEquipmentState equipment = CreateEquipmentState(oldCpu, newCpu);
			Wallet wallet = new Wallet(Money.FromCents(4999));

			PcEquipmentTradeResult result = equipment.Purchase(newCpu, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(PcEquipmentTradeResult.InsufficientFunds, result);
			Assert.AreEqual(0, moneyDeltaMinor);
			Assert.AreEqual(4999, wallet.Balance.Cents);
			Assert.IsTrue(equipment.IsOwned(oldCpu.Id));
			Assert.IsFalse(equipment.IsOwned(newCpu.Id));
			Assert.IsTrue(equipment.TryGetEquippedItem(PcEquipmentSlot.Cpu, out ContentId equippedId));
			Assert.AreEqual(oldCpu.Id, equippedId);
		}

		[Test]
		public void Purchase_AlreadyOwnedItem_IsRefusedWithoutCharging()
		{
			PcEquipmentDefinition oldCpu = OldCpu;
			PcEquipmentState equipment = CreateEquipmentState(oldCpu, NewCpu);
			Wallet wallet = new Wallet(Money.FromCents(10000));

			PcEquipmentTradeResult result = equipment.Purchase(oldCpu, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(PcEquipmentTradeResult.AlreadyOwned, result);
			Assert.AreEqual(0, moneyDeltaMinor);
			Assert.AreEqual(10000, wallet.Balance.Cents);
			Assert.AreEqual(1, equipment.OwnedItemCount);
		}

		[Test]
		public void Sell_EquippedItem_RefundsFortyPercentAndUnequipsIt()
		{
			PcEquipmentDefinition item = Equipment("test.cpu.price", 2, 6251, 5m);
			PcEquipmentState equipment = new PcEquipmentState(new[] { item });
			equipment.TryAddOwnedItem(item);
			equipment.Equip(item.Slot, item.Id);
			Wallet wallet = new Wallet(Money.Zero);

			PcEquipmentTradeResult result = equipment.Sell(item.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(PcEquipmentTradeResult.Sold, result);
			Assert.AreEqual(2500, moneyDeltaMinor);
			Assert.AreEqual(2500, wallet.Balance.Cents);
			Assert.IsFalse(equipment.IsOwned(item.Id));
			Assert.AreEqual(0, equipment.EquippedItemCount);
			Assert.AreEqual(0m, equipment.RatingPoints);
		}

		[Test]
		public void PurchaseThenSell_LosesSixtyPercentOfPurchasePrice()
		{
			PcEquipmentDefinition item = Equipment("test.cpu.cycle", 2, 6251, 5m);
			PcEquipmentState equipment = new PcEquipmentState(new[] { item });
			Wallet wallet = new Wallet(Money.FromCents(10000));

			Assert.AreEqual(PcEquipmentTradeResult.Purchased, equipment.Purchase(item, wallet, out long purchaseDelta));
			Assert.AreEqual(PcEquipmentTradeResult.Sold, equipment.Sell(item.Id, wallet, out long saleDelta));

			Assert.AreEqual(-6251, purchaseDelta);
			Assert.AreEqual(2500, saleDelta);
			Assert.AreEqual(6249, wallet.Balance.Cents);
		}

		[Test]
		public void Sell_WhenRefundWouldOverflowWallet_LeavesEquipmentAndBalanceUnchanged()
		{
			PcEquipmentDefinition item = Equipment("test.cpu.overflow", 2, 4, 5m);
			PcEquipmentState equipment = new PcEquipmentState(new[] { item });
			equipment.TryAddOwnedItem(item);
			equipment.Equip(item.Slot, item.Id);
			Wallet wallet = new Wallet(Money.FromCents(long.MaxValue));

			PcEquipmentTradeResult result = equipment.Sell(item.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(PcEquipmentTradeResult.WalletLimitExceeded, result);
			Assert.AreEqual(0, moneyDeltaMinor);
			Assert.AreEqual(long.MaxValue, wallet.Balance.Cents);
			Assert.IsTrue(equipment.IsOwned(item.Id));
			Assert.AreEqual(1, equipment.EquippedItemCount);
		}

		[Test]
		public void CaptureAndRestore_PreserveInventoryAndLoadout()
		{
			PcEquipmentDefinition oldCpu = OldCpu;
			PcEquipmentDefinition newCpu = NewCpu;
			PcEquipmentState source = CreateEquipmentState(oldCpu, newCpu);
			source.TryAddOwnedItem(newCpu);
			PcEquipmentSnapshot snapshot = source.Capture();
			PcEquipmentState restored = new PcEquipmentState(new[] { oldCpu, newCpu });

			restored.Restore(snapshot);

			Assert.AreEqual(2, restored.OwnedItemCount);
			Assert.AreEqual(1, restored.EquippedItemCount);
			Assert.IsTrue(restored.IsOwned(oldCpu.Id));
			Assert.IsTrue(restored.IsOwned(newCpu.Id));
			Assert.IsTrue(restored.TryGetEquippedItem(PcEquipmentSlot.Cpu, out ContentId equippedId));
			Assert.AreEqual(oldCpu.Id, equippedId);
		}

		[Test]
		public void CommandHandler_PurchaseReplay_DoesNotChargeTwice()
		{
			PcEquipmentDefinition oldCpu = OldCpu;
			PcEquipmentDefinition newCpu = NewCpu;
			PcEquipmentState equipment = CreateEquipmentState(oldCpu, newCpu);
			GameState state = CreateGameState(10000, equipment);
			ContentCatalog<PcEquipmentDefinition> catalog = new ContentCatalog<PcEquipmentDefinition>(new[] { oldCpu, newCpu });
			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(state, catalog);
			Guid operationId = Guid.NewGuid();
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(PcEquipmentTradeKind.Purchase, newCpu.Id, operationId);

			CommandResult first = handler.Handle(command);
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(5400, state.Character.MoneyMinor);
			Assert.AreEqual(1, state.Equipment.OwnedItemCount);
			FinancialTransactionSnapshot entry = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(operationId.ToString("N"), entry.OperationId);
			Assert.AreEqual(FinancialTransactionType.Expense, entry.Type);
			Assert.AreEqual(-4600, entry.WalletDeltaCents);
		}
	}
}