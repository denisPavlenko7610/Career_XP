using System;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessMonthlyReportTests
	{
		private static readonly GameCalendar Calendar = new GameCalendar(30);

		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static BusinessOwnershipSnapshot Ownership(string businessId, long acquiredAtMinute, ContentId ownerId = default)
		{
			return new BusinessOwnershipSnapshot(
				ContentId.Create(businessId),
				1,
				ownerId.IsValid ? ownerId : BusinessSnapshot.PlayerOwnerId,
				acquiredAtMinute);
		}

		private static ContentCatalog<BusinessDefinition> CreateSingleBusinessCatalog(
			ContentId businessId,
			long setupCostMinor,
			long grossMonthlyMinor,
			long upkeepMonthlyMinor)
		{
			long configuredSetupCostMinor = Math.Max(100, setupCostMinor);
			BusinessDefinition business = new BusinessDefinition(
				businessId,
				"business.test.name",
				configuredSetupCostMinor,
				grossMonthlyMinor,
				upkeepMonthlyMinor,
				ContentId.Create("classic.rank.01"),
				1,
				configuredSetupCostMinor / 10,
				1000,
				700);

			return new ContentCatalog<BusinessDefinition>(new[] { business });
		}

		private static GameState CreateIntegratedGame(long startingMoneyMinor = 100000, bool seedClassicBusiness = true)
		{
			GameState state = GameState.StartNew(
				new StartingConfig(startingMoneyMinor, 0, 0, 100, 100, 0),
				new NeedsConfig(0),
				Calendar,
				7);
			state.Bank.Restore(new BankAccountSnapshot(Money.FromCents(10000), Money.FromCents(10000)));
			state.Housing.Restore(new HousingSnapshot(
				ContentId.Create("classic.housing.02"),
				1000,
				Calendar.MinutesPerMonth));
			if (seedClassicBusiness)
			{
				state.Businesses.TryPurchase(
					ContentId.Create("classic.business.01"),
					BusinessSnapshot.PlayerOwnerId,
					0);
			}

			return state;
		}

		private static void ConstructReport(
			long monthStartMinute,
			long monthCloseMinute,
			int businessCount,
			long grossIncomeMinor,
			long operatingExpensesMinor)
		{
			ConstructorInfo constructor = typeof(BusinessMonthlyReport).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new[] { typeof(long), typeof(long), typeof(int), typeof(long), typeof(long) },
				null);
			Assert.IsNotNull(constructor);

			try
			{
				constructor.Invoke(new object[]
				{
					monthStartMinute,
					monthCloseMinute,
					businessCount,
					grossIncomeMinor,
					operatingExpensesMinor
				});
			}
			catch (TargetInvocationException exception)
			{
				ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
				throw;
			}
		}

		private static ActionDefinition CreateMonthlyAction(ContentId actionId, int durationMinutes)
		{
			return new ActionDefinition(
				actionId,
				"test.action.monthly",
				durationMinutes,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0),
				0,
				"test_monthly_action");
		}

		private static GameState RunScheduledActions(ClassicCatalog catalog, bool splitMonths)
		{
			GameState state = CreateIntegratedGame();
			int monthCount = 3;
			int durationMinutes = splitMonths
				? (int)Calendar.MinutesPerMonth
				: checked((int)(Calendar.MinutesPerMonth * monthCount));
			ContentId actionId = ContentId.Create("test.action.monthly");
			ActionDefinition action = CreateMonthlyAction(actionId, durationMinutes);
			ContentCatalog<ActionDefinition> actions = new ContentCatalog<ActionDefinition>(new[] { action });
			ActionCommandHandler handler = new ActionCommandHandler(
				state,
				actions,
				housing: catalog.Housing,
				transports: catalog.Transports,
				businesses: catalog.Businesses);
			int actionCount = splitMonths ? monthCount : 1;

			for (int index = 0; index < actionCount; index++)
			{
				CommandResult result = handler.Handle(new PerformActionCommand(
					actionId,
					durationMinutes,
					Guid.NewGuid()));

				Assert.IsTrue(result.Succeeded, result.ToString());
			}

			return state;
		}

		[Test]
		public void BusinessMonthlyReport_NegativeMonthStart_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => ConstructReport(-1, 60, 0, 0, 0));
		}

		[Test]
		public void BusinessMonthlyReport_CloseAtMonthStart_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => ConstructReport(0, 0, 0, 0, 0));
		}

		[Test]
		public void BusinessMonthlyReport_NegativeBusinessCount_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => ConstructReport(0, 60, -1, 0, 0));
		}

		[Test]
		public void BusinessMonthlyReport_NegativeGrossIncome_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => ConstructReport(0, 60, 0, -1, 0));
		}

		[Test]
		public void BusinessMonthlyReport_NegativeOperatingExpenses_ThrowsArgumentOutOfRangeException()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => ConstructReport(0, 60, 0, 0, -1));
		}

		[Test]
		public void TryProcess_FullMonthOfPlayerOwnership_MatchesGrossExpensesAndNetReport()
		{
			ClassicCatalog catalog = LoadCatalog();
			ContentId businessId = ContentId.Create("classic.business.01");
			BusinessSnapshot businesses = new BusinessSnapshot(new[] { Ownership(businessId.Value, 0) });
			Wallet wallet = new Wallet(Money.FromCents(25000));

			bool processed = BusinessMonthlyPeriodProcessor.TryProcess(
				Calendar,
				Calendar.MinutesPerMonth,
				businesses,
				catalog.Businesses,
				wallet,
				out BusinessMonthlyReport report);

			Assert.IsTrue(processed);
			Assert.AreEqual(0, report.MonthStartMinute);
			Assert.AreEqual(Calendar.MinutesPerMonth, report.MonthCloseMinute);
			Assert.AreEqual(1, report.BusinessCount);
			Assert.AreEqual(8000, report.GrossIncomeMinor);
			Assert.AreEqual(3000, report.OperatingExpensesMinor);
			Assert.AreEqual(report.GrossIncomeMinor - report.OperatingExpensesMinor, report.NetIncomeMinor);
			Assert.AreEqual(5000, report.NetIncomeMinor);
			Assert.AreEqual(30000, wallet.Balance.Cents);
			Assert.AreEqual(report.NetIncomeMinor, wallet.Balance.Cents - 25000);
		}

		[Test]
		public void Calculate_UpgradedBusinessGrowthIsCappedByConfiguredNetReturn()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessDefinition business = catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			BusinessSnapshot businesses = new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(business.Id, business.MaxLevel, BusinessSnapshot.PlayerOwnerId, 0)
			});

			BusinessMonthlyReport report = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				Calendar.MinutesPerMonth,
				businesses,
				catalog.Businesses);

			Assert.AreEqual(11392, report.GrossIncomeMinor);
			Assert.AreEqual(4392, report.OperatingExpensesMinor);
			Assert.AreEqual(7000, report.NetIncomeMinor);
			Assert.AreEqual(business.SetupCostMinor * business.MaxNetReturnBps / 10000, report.NetIncomeMinor);
		}

		[Test]
		public void Calculate_AllCatalogBusinessesStayWithinConfiguredMonthlyReturnTarget()
		{
			ClassicCatalog catalog = LoadCatalog();

			for (int index = 0; index < catalog.Businesses.Count; index++)
			{
				BusinessDefinition business = catalog.Businesses.All[index];
				BusinessSnapshot baseLevelOwnership = new BusinessSnapshot(new[]
				{
					new BusinessOwnershipSnapshot(business.Id, 1, BusinessSnapshot.PlayerOwnerId, 0)
				});
				BusinessMonthlyReport baseLevelReport = BusinessMonthlyReportCalculator.Calculate(
					Calendar,
					Calendar.MinutesPerMonth,
					baseLevelOwnership,
					catalog.Businesses);
				long baseLevelNetBps = checked(baseLevelReport.NetIncomeMinor * 10000 / business.SetupCostMinor);

				Assert.GreaterOrEqual(baseLevelNetBps, 300);
				Assert.LessOrEqual(baseLevelNetBps, 700);
				Assert.AreEqual(business.SetupCostMinor / 10, business.UpgradeBaseCostMinor);

				BusinessSnapshot maximumLevelOwnership = new BusinessSnapshot(new[]
				{
					new BusinessOwnershipSnapshot(business.Id, business.MaxLevel, BusinessSnapshot.PlayerOwnerId, 0)
				});
				BusinessMonthlyReport maximumLevelReport = BusinessMonthlyReportCalculator.Calculate(
					Calendar,
					Calendar.MinutesPerMonth,
					maximumLevelOwnership,
					catalog.Businesses);
				long configuredNetCapMinor = checked((long)Math.Round(
					(decimal)business.SetupCostMinor * business.MaxNetReturnBps / 10000m,
					MidpointRounding.AwayFromZero));

				Assert.AreEqual(configuredNetCapMinor, maximumLevelReport.NetIncomeMinor);
			}
		}

		[Test]
		public void Calculate_PartialMonthOwnership_ReturnsProratedCents()
		{
			ClassicCatalog catalog = LoadCatalog();
			ContentId businessId = ContentId.Create("classic.business.01");
			long monthCloseMinute = Calendar.MinutesPerMonth;
			long acquiredAtMinute = monthCloseMinute - Calendar.MinutesPerMonth / 3;
			BusinessSnapshot businesses = new BusinessSnapshot(new[] { Ownership(businessId.Value, acquiredAtMinute) });

			BusinessMonthlyReport report = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				monthCloseMinute,
				businesses,
				catalog.Businesses);

			Assert.AreEqual(2667, report.GrossIncomeMinor);
			Assert.AreEqual(1000, report.OperatingExpensesMinor);
			Assert.AreEqual(1667, report.NetIncomeMinor);
		}

		[Test]
		public void Calculate_EmptyOwnership_ReturnsZeroIncomeAndExpenses()
		{
			ClassicCatalog catalog = LoadCatalog();
			Wallet wallet = new Wallet(Money.FromCents(12345));

			bool processed = BusinessMonthlyPeriodProcessor.TryProcess(
				Calendar,
				Calendar.MinutesPerMonth,
				BusinessSnapshot.Empty,
				catalog.Businesses,
				wallet,
				out BusinessMonthlyReport report);

			Assert.IsTrue(processed);
			Assert.AreEqual(0, report.BusinessCount);
			Assert.AreEqual(0, report.GrossIncomeMinor);
			Assert.AreEqual(0, report.OperatingExpensesMinor);
			Assert.AreEqual(0, report.NetIncomeMinor);
			Assert.AreEqual(12345, wallet.Balance.Cents);
		}

		[Test]
		public void TryProcess_InsufficientBalanceForNetCosts_LeavesWalletUnchanged()
		{
			ContentId businessId = ContentId.Create("test.business.costs");
			ContentCatalog<BusinessDefinition> catalog = CreateSingleBusinessCatalog(businessId, 1, 1, 2);
			BusinessSnapshot businesses = new BusinessSnapshot(new[] { Ownership(businessId.Value, 0) });
			Wallet wallet = new Wallet(Money.Zero);

			bool processed = BusinessMonthlyPeriodProcessor.TryProcess(
				Calendar,
				Calendar.MinutesPerMonth,
				businesses,
				catalog,
				wallet,
				out BusinessMonthlyReport report);

			Assert.IsFalse(processed);
			Assert.AreEqual(-1, report.NetIncomeMinor);
			Assert.AreEqual(0, wallet.Balance.Cents);
		}

		[Test]
		public void TryProcess_WalletOverflow_LeavesWalletUnchanged()
		{
			ContentId businessId = ContentId.Create("test.business.overflow");
			ContentCatalog<BusinessDefinition> catalog = CreateSingleBusinessCatalog(businessId, 1, 1, 0);
			BusinessSnapshot businesses = new BusinessSnapshot(new[] { Ownership(businessId.Value, 0) });
			Wallet wallet = new Wallet(Money.FromCents(long.MaxValue));

			bool processed = BusinessMonthlyPeriodProcessor.TryProcess(
				Calendar,
				Calendar.MinutesPerMonth,
				businesses,
				catalog,
				wallet,
				out BusinessMonthlyReport report);

			Assert.IsFalse(processed);
			Assert.AreEqual(1, report.NetIncomeMinor);
			Assert.AreEqual(long.MaxValue, wallet.Balance.Cents);
		}

		[Test]
		public void Calculate_NonPlayerOwnedBusiness_ReturnsNoPlayerIncome()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessSnapshot businesses = new BusinessSnapshot(new[]
			{
				Ownership("classic.business.01", 0, ContentId.Create("business.owner.other"))
			});

			BusinessMonthlyReport report = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				Calendar.MinutesPerMonth,
				businesses,
				catalog.Businesses);

			Assert.AreEqual(0, report.BusinessCount);
			Assert.AreEqual(0, report.NetIncomeMinor);
		}

		[Test]
		public void Calculate_AcquiredAtMonthClose_StartsEarningInNextMonth()
		{
			ClassicCatalog catalog = LoadCatalog();
			long firstMonthClose = Calendar.MinutesPerMonth;
			BusinessSnapshot businesses = new BusinessSnapshot(new[] { Ownership("classic.business.01", firstMonthClose) });

			BusinessMonthlyReport firstMonth = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				firstMonthClose,
				businesses,
				catalog.Businesses);
			BusinessMonthlyReport secondMonth = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				firstMonthClose + Calendar.MinutesPerMonth,
				businesses,
				catalog.Businesses);

			Assert.AreEqual(0, firstMonth.NetIncomeMinor);
			Assert.AreEqual(5000, secondMonth.NetIncomeMinor);
		}

		[Test]
		public void Calculate_MultiplePlayerOwnedBusinesses_SumsMonthlyReport()
		{
			ClassicCatalog catalog = LoadCatalog();
			BusinessSnapshot businesses = new BusinessSnapshot(new[]
			{
				Ownership("classic.business.01", 0),
				Ownership("classic.business.02", 0)
			});

			BusinessMonthlyReport report = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				Calendar.MinutesPerMonth,
				businesses,
				catalog.Businesses);

			Assert.AreEqual(2, report.BusinessCount);
			Assert.AreEqual(32000, report.GrossIncomeMinor);
			Assert.AreEqual(12000, report.OperatingExpensesMinor);
			Assert.AreEqual(20000, report.NetIncomeMinor);
		}

		[Test]
		public void Calculate_HalfCentProration_RoundsAwayFromZero()
		{
			ContentId businessId = ContentId.Create("test.business.rounding");
			ContentCatalog<BusinessDefinition> catalog = CreateSingleBusinessCatalog(businessId, 1, 1, 0);
			long monthCloseMinute = Calendar.MinutesPerMonth;
			long acquiredAtMinute = monthCloseMinute - Calendar.MinutesPerMonth / 2;
			BusinessSnapshot businesses = new BusinessSnapshot(new[] { Ownership(businessId.Value, acquiredAtMinute) });

			BusinessMonthlyReport report = BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				monthCloseMinute,
				businesses,
				catalog);

			Assert.AreEqual(1, report.GrossIncomeMinor);
			Assert.AreEqual(1, report.NetIncomeMinor);
		}

		[Test]
		public void Calculate_ClassicBusinesses_StayWithinConfiguredNetYield()
		{
			ClassicCatalog catalog = LoadCatalog();

			for (int index = 0; index < catalog.Businesses.Count; index++)
			{
				BusinessDefinition business = catalog.Businesses.All[index];
				long netIncomeMinor = business.GrossMonthlyMinor - business.UpkeepMonthlyMinor;
				long netYieldBasisPoints = netIncomeMinor * Money.BasisPointsPerUnit / business.SetupCostMinor;

				Assert.That(netYieldBasisPoints, Is.InRange(300, 700), business.Id.Value);
			}
		}

		[TestCase(-1)]
		[TestCase(0)]
		[TestCase(1)]
		[TestCase(43199)]
		public void Calculate_NonBoundaryCloseMinute_IsRejected(long monthCloseMinute)
		{
			ClassicCatalog catalog = LoadCatalog();

			Assert.Throws<ArgumentOutOfRangeException>(() => BusinessMonthlyReportCalculator.Calculate(
				Calendar,
				monthCloseMinute,
				BusinessSnapshot.Empty,
				catalog.Businesses));
		}

		[Test]
		public void ActionCommand_LongAndSplitMonthlyAdvances_ProduceEquivalentJournalAndState()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState longAdvance = RunScheduledActions(catalog, false);
			GameState splitAdvance = RunScheduledActions(catalog, true);
			FinancialJournalSnapshot longJournal = longAdvance.FinancialJournal.Capture();
			FinancialJournalSnapshot splitJournal = splitAdvance.FinancialJournal.Capture();

			Assert.AreEqual(112000, longAdvance.Character.MoneyMinor);
			Assert.AreEqual(longAdvance.Character.MoneyMinor, splitAdvance.Character.MoneyMinor);
			Assert.AreEqual(longAdvance.Clock.TotalMinutes, splitAdvance.Clock.TotalMinutes);
			Assert.AreEqual(3, longAdvance.Bank.LastInterestMonth);
			Assert.AreEqual(longAdvance.Bank.Capture().DepositBalance, splitAdvance.Bank.Capture().DepositBalance);
			Assert.IsTrue(longAdvance.Businesses.Owns(ContentId.Create("classic.business.01")));
			Assert.IsTrue(splitAdvance.Businesses.Owns(ContentId.Create("classic.business.01")));
			Assert.IsTrue(longAdvance.Housing.HasRental);
			Assert.IsTrue(splitAdvance.Housing.HasRental);
			Assert.AreEqual(Calendar.MinutesPerMonth * 4, longAdvance.Housing.NextRentPaymentMinute);
			Assert.AreEqual(longAdvance.Housing.NextRentPaymentMinute, splitAdvance.Housing.NextRentPaymentMinute);
			Assert.AreEqual(12, longJournal.Entries.Count);
			Assert.AreEqual(longJournal.Entries.Count, splitJournal.Entries.Count);

			for (int index = 0; index < longJournal.Entries.Count; index++)
			{
				FinancialTransactionSnapshot longEntry = longJournal.Entries[index];
				FinancialTransactionSnapshot splitEntry = splitJournal.Entries[index];

				Assert.AreEqual(longEntry.OperationId, splitEntry.OperationId);
				Assert.AreEqual(longEntry.Type, splitEntry.Type);
				Assert.AreEqual(longEntry.SourceKey, splitEntry.SourceKey);
				Assert.AreEqual(longEntry.Minute, splitEntry.Minute);
				Assert.AreEqual(longEntry.AmountCents, splitEntry.AmountCents);
				Assert.AreEqual(longEntry.WalletDeltaCents, splitEntry.WalletDeltaCents);
				Assert.AreEqual(longEntry.DepositDeltaCents, splitEntry.DepositDeltaCents);
			}

			Assert.AreEqual("bank.interest.1", longJournal.Entries[0].OperationId);
			Assert.AreEqual("housing.rent." + Calendar.MinutesPerMonth, longJournal.Entries[1].OperationId);
			Assert.AreEqual("business.income.1", longJournal.Entries[2].OperationId);
			Assert.AreEqual("business.expenses.1", longJournal.Entries[3].OperationId);
		}

		[Test]
		public void ActionCommand_UnaffordableBusinessCosts_LeavesEntireScheduledPeriodUnchanged()
		{
			ContentId businessId = ContentId.Create("test.business.costs");
			ContentCatalog<BusinessDefinition> businesses = CreateSingleBusinessCatalog(businessId, 1, 1, 2);
			ClassicCatalog classicCatalog = LoadCatalog();
			GameState state = CreateIntegratedGame(1, false);
			state.Housing.Restore(new HousingSnapshot(
				ContentId.Create("classic.housing.02"),
				1,
				Calendar.MinutesPerMonth));
			state.Businesses.TryPurchase(businessId, BusinessSnapshot.PlayerOwnerId, 0);
			ContentId actionId = ContentId.Create("test.action.monthly_failure");
			ActionDefinition action = CreateMonthlyAction(actionId, (int)Calendar.MinutesPerMonth);
			ActionCommandHandler handler = new ActionCommandHandler(
				state,
				new ContentCatalog<ActionDefinition>(new[] { action }),
				housing: classicCatalog.Housing,
				transports: classicCatalog.Transports,
				businesses: businesses);

			Assert.Throws<InvalidOperationException>(() => handler.Handle(new PerformActionCommand(
				actionId,
				action.DurationMinutes,
				Guid.NewGuid())));

			Assert.AreEqual(0, state.Clock.TotalMinutes);
			Assert.AreEqual(1, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Bank.LastInterestMonth);
			Assert.AreEqual(10000, state.Bank.Capture().DepositBalance.Cents);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
			Assert.IsTrue(state.Housing.HasRental);
			Assert.AreEqual(Calendar.MinutesPerMonth, state.Housing.NextRentPaymentMinute);
			Assert.IsTrue(state.Businesses.Owns(businessId));
		}
	}
}