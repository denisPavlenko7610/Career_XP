using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class AssetMaintenanceTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(long moneyMinor, int minute)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, minute);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 103);
		}

		[Test]
		public void Handle_CrossingMonthBoundaryChargesOwnedAssetsOnceAndLogsExpenses()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			GameCalendar calendar = new GameCalendar(30);
			long monthlyCost = home.MaintenanceMinorMonthly + vehicle.MaintenanceMinorMonthly;
			int minuteBeforeMonthClose = checked((int)(calendar.MinutesPerMonth - 10));
			GameState state = CreateState(monthlyCost + 1000, minuteBeforeMonthClose);
			Assert.IsTrue(state.Housing.Purchase(home.Id));
			Assert.IsTrue(state.Transport.SetActiveTransport(vehicle.Id, catalog.Transports));
			ContentId actionId = ContentId.Create("test.action.month_close");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.month_close.name",
				20,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0, 1200),
				0,
				"always");
			ContentCatalog<ActionDefinition> actions = new ContentCatalog<ActionDefinition>(new[] { action });
			ActionCommandHandler handler = new ActionCommandHandler(
				state,
				actions,
				housing: catalog.Housing,
				transports: catalog.Transports);
			Guid operationId = Guid.NewGuid();

			CommandResult result = handler.Handle(new PerformActionCommand(actionId, 20, operationId));

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(calendar.MinutesPerMonth + 10, state.Clock.TotalMinutes);
			Assert.AreEqual(2200, state.Character.MoneyMinor);
			Assert.AreEqual(-16380, result.MoneyDeltaMinor);
			Assert.AreEqual(3, state.FinancialJournal.Capture().Entries.Count);
			Assert.AreEqual("finance.journal.source.housing_maintenance", state.FinancialJournal.Capture().Entries[0].SourceKey);
			Assert.AreEqual("finance.journal.source.transport_maintenance", state.FinancialJournal.Capture().Entries[1].SourceKey);
			Assert.AreEqual(action.NameKey, state.FinancialJournal.Capture().Entries[2].SourceKey);
			Assert.AreEqual(calendar.MinutesPerMonth, state.FinancialJournal.Capture().Entries[0].Minute);
			Assert.AreEqual(calendar.MinutesPerMonth, state.FinancialJournal.Capture().Entries[1].Minute);

			CommandResult replay = handler.Handle(new PerformActionCommand(actionId, 20, operationId));

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(2200, state.Character.MoneyMinor);
			Assert.AreEqual(3, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Process_BelowBoundaryDoesNotChargeUntilBoundaryAndRepeatingClosedIntervalDoesNotChargeAgain()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			HousingSnapshot housing = new HousingSnapshot(home.Id, 0, 0, new[] { home.Id });
			TransportSnapshot transport = new TransportSnapshot(vehicle.Id);
			GameCalendar calendar = new GameCalendar(30);
			BankAccountSnapshot bank = new BankAccountSnapshot(Money.Zero, Money.Zero);

			BankAccountSnapshot beforeBoundary = PeriodScheduler.Process(
				calendar,
				0,
				calendar.MinutesPerMonth - 1,
				bank,
				housing,
				Money.FromCents(100000),
				transport,
				catalog.Housing,
				catalog.Transports,
				null,
				null,
				null,
				null,
				out HousingSnapshot housingBeforeBoundary,
				out Money walletBeforeBoundary);

			Assert.AreEqual(100000, walletBeforeBoundary.Cents);
			Assert.AreEqual(0, beforeBoundary.LastInterestMonth);

			BankAccountSnapshot afterBoundary = PeriodScheduler.Process(
				calendar,
				calendar.MinutesPerMonth - 1,
				calendar.MinutesPerMonth,
				beforeBoundary,
				housingBeforeBoundary,
				walletBeforeBoundary,
				transport,
				catalog.Housing,
				catalog.Transports,
				null,
				null,
				null,
				null,
				out HousingSnapshot housingAfterBoundary,
				out Money walletAfterBoundary);
			long expectedWallet = 100000 - home.MaintenanceMinorMonthly - vehicle.MaintenanceMinorMonthly;

			BankAccountSnapshot repeated = PeriodScheduler.Process(
				calendar,
				calendar.MinutesPerMonth - 1,
				calendar.MinutesPerMonth,
				afterBoundary,
				housingAfterBoundary,
				walletAfterBoundary,
				transport,
				catalog.Housing,
				catalog.Transports,
				null,
				null,
				null,
				null,
				out HousingSnapshot repeatedHousing,
				out Money repeatedWallet);

			Assert.AreEqual(expectedWallet, walletAfterBoundary.Cents);
			Assert.AreEqual(expectedWallet, repeatedWallet.Cents);
			Assert.AreEqual(1, afterBoundary.LastInterestMonth);
			Assert.AreEqual(1, repeated.LastInterestMonth);
		}

		[TestCase(0)]
		[TestCase(100)]
		public void Process_MaintenanceUsesDepositForWalletShortfall(long startingWallet)
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			HousingSnapshot housing = new HousingSnapshot(home.Id, 0, 0, new[] { home.Id });
			TransportSnapshot transport = new TransportSnapshot(vehicle.Id);
			GameCalendar calendar = new GameCalendar(30);
			long totalCost = home.MaintenanceMinorMonthly + vehicle.MaintenanceMinorMonthly;
			Money deposit = Money.FromCents(totalCost - startingWallet);
			long interest = BankAccount.CalculateMonthlyInterest(deposit).Cents;
			long charged = 0;

			BankAccountSnapshot after = PeriodScheduler.Process(
				calendar,
				0,
				calendar.MinutesPerMonth,
				new BankAccountSnapshot(deposit, deposit),
				housing,
				Money.FromCents(startingWallet),
				transport,
				catalog.Housing,
				catalog.Transports,
				null,
				null,
				(long month, ContentId id, Money amount) => charged += amount.Cents,
				(long month, ContentId id, Money amount) => charged += amount.Cents,
				out _,
				out Money walletAfter);

			Assert.AreEqual(totalCost, charged);
			Assert.AreEqual(0, walletAfter.Cents);
			Assert.AreEqual(interest, after.DepositBalance.Cents);
			Assert.AreEqual(interest, after.MinimumBalanceThisMonth.Cents);
		}

		[Test]
		public void Process_InsufficientMaintenanceFundsSkipThatAssetWithoutDebtOrRetry()
		{
			ClassicCatalog catalog = LoadCatalog();
			HousingDefinition home = catalog.Housing.Get(ContentId.Create("classic.housing.06"));
			TransportDefinition vehicle = catalog.Transports.Get(ContentId.Create("classic.transport.01"));
			HousingSnapshot housing = new HousingSnapshot(home.Id, 0, 0, new[] { home.Id });
			TransportSnapshot transport = new TransportSnapshot(vehicle.Id);
			GameCalendar calendar = new GameCalendar(30);
			long startingMoney = vehicle.MaintenanceMinorMonthly;
			int chargeCount = 0;

			BankAccountSnapshot after = PeriodScheduler.Process(
				calendar,
				0,
				calendar.MinutesPerMonth,
				new BankAccountSnapshot(Money.Zero, Money.Zero),
				housing,
				Money.FromCents(startingMoney),
				transport,
				catalog.Housing,
				catalog.Transports,
				null,
				null,
				(long month, ContentId id, Money amount) => chargeCount++,
				(long month, ContentId id, Money amount) => chargeCount++,
				out HousingSnapshot housingAfter,
				out Money walletAfter);

			BankAccountSnapshot repeated = PeriodScheduler.Process(
				calendar,
				0,
				calendar.MinutesPerMonth,
				after,
				housingAfter,
				walletAfter,
				transport,
				catalog.Housing,
				catalog.Transports,
				null,
				null,
				(long month, ContentId id, Money amount) => chargeCount++,
				(long month, ContentId id, Money amount) => chargeCount++,
				out HousingSnapshot repeatedHousing,
				out Money repeatedWallet);

			Assert.AreEqual(0, walletAfter.Cents);
			Assert.AreEqual(0, repeatedWallet.Cents);
			Assert.AreEqual(1, chargeCount);
			Assert.AreEqual(1, repeated.LastInterestMonth);
		}
	}
}