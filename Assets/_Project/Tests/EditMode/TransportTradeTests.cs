using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TransportTradeTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, 480);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 101);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TransportTradeCommandHandler(null, catalog.Transports));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullTransports_ThrowsArgumentNullException()
		{
			GameState state = CreateState(0);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new TransportTradeCommandHandler(state, null));

			Assert.AreEqual("transports", exception.ParamName);
		}

		[Test]
		public void Handle_PurchaseAndSale_UsesConfiguredPriceAndResaleWithoutProfit()
		{
			ClassicCatalog catalog = LoadCatalog();
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			long startingMoney = vehicle.PriceMinor + 500;
			GameState state = CreateState(startingMoney);
			TransportTradeCommandHandler handler = new TransportTradeCommandHandler(state, catalog.Transports);
			CommandResult purchase = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid()));

			Assert.IsTrue(purchase.Succeeded);
			Assert.AreEqual(-vehicle.PriceMinor, purchase.MoneyDeltaMinor);
			Assert.AreEqual(500, state.Character.MoneyMinor);
			Assert.AreEqual(vehicle.Id, state.Transport.ActiveTransportId.Value);
			Assert.AreEqual("finance.journal.source.transport_purchase", state.FinancialJournal.Capture().Entries[0].SourceKey);

			CommandResult secondPurchase = handler.Handle(new TransportTradeCommand(
				catalog.Transports.All[1].Id,
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid()));
			CommandResult sale = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Sell,
				true,
				Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.TransportAlreadyOwned, secondPurchase.Status);
			Assert.IsTrue(sale.Succeeded);
			Assert.AreEqual(vehicle.GetResaleValueMinor(), sale.MoneyDeltaMinor);
			Assert.Less(sale.MoneyDeltaMinor, vehicle.PriceMinor);
			Assert.AreEqual(500 + vehicle.GetResaleValueMinor(), state.Character.MoneyMinor);
			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);
			Assert.AreEqual("finance.journal.source.transport_sale", state.FinancialJournal.Capture().Entries[1].SourceKey);
		}

		[Test]
		public void Handle_UnconfirmedPurchaseAndSale_DoNotMutateStateAndCanReuseOperationId()
		{
			ClassicCatalog catalog = LoadCatalog();
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			GameState state = CreateState(vehicle.PriceMinor);
			TransportTradeCommandHandler handler = new TransportTradeCommandHandler(state, catalog.Transports);
			Guid purchaseOperationId = Guid.NewGuid();

			CommandResult cancelledPurchase = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Purchase,
				false,
				purchaseOperationId));

			Assert.AreEqual(CommandStatus.TransportPurchaseCancelled, cancelledPurchase.Status);
			Assert.AreEqual(vehicle.PriceMinor, state.Character.MoneyMinor);
			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);

			CommandResult purchase = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Purchase,
				true,
				purchaseOperationId));
			Guid saleOperationId = Guid.NewGuid();
			CommandResult cancelledSale = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Sell,
				false,
				saleOperationId));

			Assert.IsTrue(purchase.Succeeded);
			Assert.AreEqual(CommandStatus.TransportSaleCancelled, cancelledSale.Status);
			Assert.AreEqual(vehicle.Id, state.Transport.ActiveTransportId.Value);

			CommandResult sale = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Sell,
				true,
				saleOperationId));

			Assert.IsTrue(sale.Succeeded);
			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);
		}

		[Test]
		public void Handle_InsufficientFundsUnownedAndWalletOverflow_AreAtomic()
		{
			ClassicCatalog catalog = LoadCatalog();
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			GameState state = CreateState(vehicle.PriceMinor - 1);
			TransportTradeCommandHandler handler = new TransportTradeCommandHandler(state, catalog.Transports);

			CommandResult insufficient = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid()));
			CommandResult unownedSale = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Sell,
				true,
				Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.InsufficientFunds, insufficient.Status);
			Assert.AreEqual(CommandStatus.TransportNotOwned, unownedSale.Status);
			Assert.AreEqual(vehicle.PriceMinor - 1, state.Character.MoneyMinor);
			Assert.IsFalse(state.Transport.ActiveTransportId.HasValue);

			state.Character.Wallet.Restore(Money.FromCents(vehicle.PriceMinor));
			Assert.IsTrue(handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Purchase,
				true,
				Guid.NewGuid())).Succeeded);
			state.Character.Wallet.Restore(Money.FromCents(long.MaxValue));

			CommandResult overflow = handler.Handle(new TransportTradeCommand(
				vehicle.Id,
				TransportTradeAction.Sell,
				true,
				Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.WalletLimitExceeded, overflow.Status);
			Assert.AreEqual(long.MaxValue, state.Character.MoneyMinor);
			Assert.AreEqual(vehicle.Id, state.Transport.ActiveTransportId.Value);
		}

		[Test]
		public async Task Purchase_AutosavesAndReloadsOwnedTransport()
		{
			ClassicCatalog catalog = LoadCatalog();
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			GameState state = CreateState(vehicle.PriceMinor + 500);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 101, 1));
				InMemorySavePort rawSavePort = new InMemorySavePort();
				GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(rawSavePort);
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				TransportTradeCommandHandler handler = new TransportTradeCommandHandler(state, catalog.Transports);
				AutoSaveCommandResult commandResult = await autoSave.HandleAsync(
					session,
					handler,
					new TransportTradeCommand(vehicle.Id, TransportTradeAction.Purchase, true, Guid.NewGuid()));
				SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

				Assert.IsTrue(commandResult.CommandResult.Succeeded);
				Assert.AreEqual(SaveStatus.Succeeded, commandResult.SaveStatus);
				Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
				Assert.AreEqual(vehicle.Id, loaded.Data.Transport.ActiveTransportId.Value);
				Assert.AreEqual(500, loaded.Data.Character.Money.Cents);
			}
		}
	}
}