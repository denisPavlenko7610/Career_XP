using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessIncomeCommandHandlerTests
	{
		private static readonly ContentId FirstBusiness = ContentId.Create("classic.business.01");
		private static readonly ClassicCatalog Catalog = new ClassicCatalogLoader(Read).Load();

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8);
		}

		private static GameState NewGame(long moneyMinor, int level = 1, ContentId ownerId = default)
		{
			GameState state = GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 100, 100, 480),
				new NeedsConfig(0),
				new GameCalendar(30),
				7);

			if (level > 0)
			{
				state.Businesses.Restore(new BusinessSnapshot(new[]
				{
					new BusinessOwnershipSnapshot(FirstBusiness, level, ownerId.IsValid ? ownerId : BusinessSnapshot.PlayerOwnerId, 0)
				}));
			}

			return state;
		}

		[Test]
		public void Constructor_NullArguments_Throw()
		{
			Assert.Throws<ArgumentNullException>(() => new BusinessIncomeCommandHandler(null, Catalog.Businesses));
			Assert.Throws<ArgumentNullException>(() => new BusinessIncomeCommandHandler(NewGame(0), null));
		}

		[Test]
		public void Advance_OneMinute_PaysNetWithoutMovingTheGameClock()
		{
			GameState state = NewGame(1000);

			long paid = new BusinessIncomeCommandHandler(state, Catalog.Businesses).Advance(60000);

			Assert.AreEqual(5000, paid);
			Assert.AreEqual(6000, state.Character.MoneyMinor);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
		}

		[TestCase(1)]
		[TestCase(17)]
		[TestCase(1000)]
		[TestCase(60000)]
		public void Advance_AnyStep_PaysTheSameTotal(int step)
		{
			GameState state = NewGame(0);
			BusinessIncomeCommandHandler handler = new BusinessIncomeCommandHandler(state, Catalog.Businesses);
			int remaining = 660001;

			while (remaining > 0)
			{
				int milliseconds = Math.Min(step, remaining);
				handler.Advance(milliseconds);
				remaining -= milliseconds;
			}

			Assert.AreEqual(55000, state.Character.MoneyMinor);
			Assert.AreEqual(2, state.BusinessIncome.Capture().ClosedPeriods);
			Assert.AreEqual(60001, state.BusinessIncome.Capture().ElapsedMilliseconds);
		}

		[Test]
		public void Advance_JournalPeriod_RecordsGrossAndExpensesOnce()
		{
			GameState state = NewGame(0);
			BusinessIncomeCommandHandler handler = new BusinessIncomeCommandHandler(state, Catalog.Businesses);

			handler.Advance(BusinessIncomeState.JournalPeriodMilliseconds - 1);
			Assert.AreEqual(0, state.FinancialJournal.Capture().Entries.Count);
			handler.Advance(1);

			FinancialJournalSnapshot journal = state.FinancialJournal.Capture();
			Assert.AreEqual(2, journal.Entries.Count);
			Assert.AreEqual(FinancialTransactionType.Income, journal.Entries[0].Type);
			Assert.AreEqual(40000, journal.Entries[0].WalletDeltaCents);
			Assert.AreEqual(FinancialTransactionType.Expense, journal.Entries[1].Type);
			Assert.AreEqual(-15000, journal.Entries[1].WalletDeltaCents);
			Assert.AreEqual(25000, state.Character.MoneyMinor);
		}

		[Test]
		public void Advance_UpgradeInsideThePeriod_ChangesTheRateFromThatMoment()
		{
			GameState state = NewGame(0);
			BusinessIncomeCommandHandler handler = new BusinessIncomeCommandHandler(state, Catalog.Businesses);
			handler.Advance(30000);

			Assert.IsTrue(state.Businesses.TryUpgrade(FirstBusiness, 5));
			handler.Advance(30000);

			Assert.AreEqual(2500 + 2750, state.Character.MoneyMinor);
		}

		[Test]
		public void Advance_NoIncomeSource_ChangesNothing()
		{
			foreach (GameState state in new[] { NewGame(100, 0), NewGame(100, 1, ContentId.Create("player.other")) })
			{
				Assert.AreEqual(0, new BusinessIncomeCommandHandler(state, Catalog.Businesses).Advance(600000));
				Assert.AreEqual(100, state.Character.MoneyMinor);
				Assert.AreEqual(0, state.BusinessIncome.Capture().ElapsedMilliseconds);
			}
		}

		[Test]
		public void Advance_ZeroOrNegative_PaysNothingOrThrows()
		{
			GameState state = NewGame(100);
			BusinessIncomeCommandHandler handler = new BusinessIncomeCommandHandler(state, Catalog.Businesses);

			Assert.AreEqual(0, handler.Advance(0));
			Assert.Throws<ArgumentOutOfRangeException>(() => handler.Advance(-1));
			Assert.AreEqual(100, state.Character.MoneyMinor);
		}

		[Test]
		public void Advance_FullWallet_LeavesStateUnchanged()
		{
			GameState state = NewGame(long.MaxValue);

			Assert.AreEqual(0, new BusinessIncomeCommandHandler(state, Catalog.Businesses).Advance(60000));
			Assert.AreEqual(long.MaxValue, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.BusinessIncome.Capture().ElapsedMilliseconds);
		}

		[Test]
		public void Advance_RestoredMidPeriod_ContinuesWithoutLosingTheRemainder()
		{
			GameState state = NewGame(0);
			new BusinessIncomeCommandHandler(state, Catalog.Businesses).Advance(7);
			GameState restored = NewGame(state.Character.MoneyMinor);
			restored.BusinessIncome.Restore(state.BusinessIncome.Capture());

			new BusinessIncomeCommandHandler(restored, Catalog.Businesses).Advance(5);

			Assert.AreEqual(1, restored.Character.MoneyMinor);
		}

		[Test]
		public void AmountsPerMinute_AllBusinesses_StayInsideTheReturnTarget()
		{
			foreach (BusinessDefinition business in Catalog.Businesses.All)
			{
				business.GetAmountsPerMinute(1, out long grossMinor, out long upkeepMinor);
				Assert.AreEqual(business.SetupCostMinor * 5 / 100, grossMinor - upkeepMinor, business.Id.Value);

				business.GetAmountsPerMinute(business.MaxLevel, out grossMinor, out upkeepMinor);
				Assert.AreEqual(business.SetupCostMinor * business.MaxNetReturnBps / 10000, grossMinor - upkeepMinor, business.Id.Value);
			}
		}

		[Test]
		public void BusinessDefinition_UpkeepNotBelowGross_IsRefused()
		{
			Assert.Catch<Exception>(() => new BusinessDefinition(
				FirstBusiness, "business.test.name", 1000, 50, 50, ContentId.Create("classic.rank.01"), 1, 100, 1000, 700));
		}

		[Test]
		public void Snapshot_InvalidValues_Throw()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new BusinessIncomeSnapshot(-1, 0, 0, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new BusinessIncomeSnapshot(0, BusinessIncomeState.JournalPeriodMilliseconds, 0, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new BusinessIncomeSnapshot(0, 0, 1, 2));
			Assert.Throws<ArgumentOutOfRangeException>(() => new BusinessIncomeSnapshot(0, 0, 1, -1));
		}
	}
}