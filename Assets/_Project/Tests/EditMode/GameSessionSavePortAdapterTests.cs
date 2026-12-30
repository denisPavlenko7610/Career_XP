using System;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameSessionSavePortAdapterTests
	{
		[Test]
		public void Constructor_NullSavePort_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionSavePortAdapter(null));

			Assert.AreEqual("savePort", exception.ParamName);
		}

		[Test]
		public async Task SaveAndLoadAsync_RoundTripsSessionState()
		{
			InMemorySavePort savePort = new InMemorySavePort();
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(savePort);
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(9876), 234, -5, 65, 12, 72);
			CareerProgressionSnapshot career = new CareerProgressionSnapshot(
				ContentId.Create("classic.rank.03"),
				new[] { ContentId.Create("classic.course.basics") },
				2,
				new[] { new TournamentCooldownSnapshot(ContentId.Create("classic.tournament.1"), 2345) },
				new[] { "tournament-operation-1" });
			PcEquipmentSnapshot equipment = new PcEquipmentSnapshot(
				new[] { ContentId.Create("classic.pc.cpu.1"), ContentId.Create("classic.pc.cpu.2") },
				new[] { ContentId.Create("classic.pc.cpu.2") });
			SoftwareSnapshot software = new SoftwareSnapshot(
				new[] { ContentId.Create("classic.software.ide"), ContentId.Create("classic.software.editor") });
			CourseSnapshot courses = new CourseSnapshot(new[] { ContentId.Create("classic.course.csharp") });
			BankAccountSnapshot bank = new BankAccountSnapshot(Money.FromCents(6543), Money.FromCents(1234), 6);
			FinancialJournalSnapshot financialJournal = new FinancialJournalSnapshot(new[]
			{
				new FinancialTransactionSnapshot(
					"purchase-1",
					FinancialTransactionType.Expense,
					"classic.course.csharp.name",
					480,
					250,
					-250,
					0),
				new FinancialTransactionSnapshot(
					"rent-shortfall-1",
					FinancialTransactionType.UnpaidRent,
					"finance.journal.source.housing_rent_unpaid",
					481,
					25,
					0,
					0)
			});
			HousingSnapshot housing = new HousingSnapshot(
				ContentId.Create("classic.housing.03"),
				25000,
				150000,
				new[] { ContentId.Create("classic.housing.06") });
			TransportSnapshot transport = new TransportSnapshot(ContentId.Create("classic.transport.03"));
			BusinessSnapshot businesses = new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(
					ContentId.Create("classic.business.01"),
					2,
					BusinessSnapshot.PlayerOwnerId,
					2345)
			});
			CorporationSnapshot corporation = new CorporationSnapshot(true, 98000);
			Guid worldChoiceOperationId = new Guid(1, 0x4358, 0x4C57, 0xC4, 0x01, 0, 0, 0, 0, 0, 1);
			GameSessionSaveData expected = new GameSessionSaveData(
				2,
				-123,
				character,
				98765,
				456789UL,
				25,
				career,
				equipment,
				software,
				courses,
				bank,
				financialJournal,
				housing,
				transport,
				businesses,
				corporation,
				processedOperationIds: new[] { Guid.ParseExact("0123456789abcdef0123456789abcdef", "N") },
				worldChoiceOperationIds: new[] { worldChoiceOperationId });

			SaveResult<GameSessionSaveData> saved = await adapter.SaveAsync(expected);
			SaveResult<SaveData> stored = await savePort.LoadAsync();
			SaveResult<GameSessionSaveData> loaded = await adapter.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, stored.Status);
			Assert.AreEqual(25, stored.Data.pcRating);
			Assert.AreEqual("classic.rank.03", stored.Data.currentRankId);
			CollectionAssert.AreEqual(new[] { "classic.course.basics" }, stored.Data.completedCourseIds);
			CollectionAssert.AreEqual(new[] { "classic.course.csharp" }, stored.Data.ownedCourseIds);
			Assert.AreEqual(2, stored.Data.tournamentWins);
			Assert.IsTrue(stored.Data.hasEquipmentState);
			CollectionAssert.AreEqual(new[] { "classic.pc.cpu.1", "classic.pc.cpu.2" }, stored.Data.equipment.ownedItemIds);
			CollectionAssert.AreEqual(new[] { "classic.pc.cpu.2" }, stored.Data.equipment.equippedItemIds);
			CollectionAssert.AreEqual(new[] { "classic.software.ide", "classic.software.editor" }, stored.Data.ownedSoftwareIds);
			Assert.AreEqual(6543, stored.Data.bank.depositBalanceCents);
			Assert.AreEqual(1234, stored.Data.bank.minimumBalanceThisMonthCents);
			Assert.AreEqual(6, stored.Data.bank.lastInterestMonth);
			Assert.AreEqual("classic.housing.03", stored.Data.housing.activeHousingId);
			Assert.AreEqual(25000, stored.Data.housing.monthlyRentMinor);
			Assert.AreEqual(150000, stored.Data.housing.nextRentPaymentMinute);
			CollectionAssert.AreEqual(new[] { "classic.housing.06" }, stored.Data.housing.ownedHousingIds);
			Assert.AreEqual("classic.transport.03", stored.Data.transport.activeTransportId);
			Assert.AreEqual(1, stored.Data.ownedBusinesses.Length);
			Assert.AreEqual("classic.business.01", stored.Data.ownedBusinesses[0].businessId);
			Assert.AreEqual(2, stored.Data.ownedBusinesses[0].level);
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerIdValue, stored.Data.ownedBusinesses[0].ownerId);
			Assert.AreEqual(2345, stored.Data.ownedBusinesses[0].acquiredAtMinute);
			Assert.IsTrue(stored.Data.corporationCreated);
			Assert.AreEqual(98000, stored.Data.corporationCreatedAtMinute);
			Assert.AreEqual(2, stored.Data.financialTransactions.Length);
			Assert.AreEqual("purchase-1", stored.Data.financialTransactions[0].operationId);
			Assert.AreEqual((int)FinancialTransactionType.UnpaidRent, stored.Data.financialTransactions[1].type);
			Assert.AreEqual(25, stored.Data.financialTransactions[1].amountCents);
			Assert.AreEqual(1, stored.Data.tournamentCooldowns.Length);
			Assert.AreEqual("classic.tournament.1", stored.Data.tournamentCooldowns[0].tournamentId);
			Assert.AreEqual(2345, stored.Data.tournamentCooldowns[0].lastWinMinute);
			CollectionAssert.AreEqual(new[] { "tournament-operation-1" }, stored.Data.tournamentRewardOperationIds);
			CollectionAssert.AreEqual(new[] { "0123456789abcdef0123456789abcdef" }, stored.Data.processedOperationIds);
			CollectionAssert.AreEqual(new[] { worldChoiceOperationId.ToString("N") }, stored.Data.worldChoiceOperationIds);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(expected.ContentVersion, loaded.Data.ContentVersion);
			Assert.AreEqual(expected.GameSeed, loaded.Data.GameSeed);
			Assert.AreEqual(expected.TotalMinutes, loaded.Data.TotalMinutes);
			Assert.AreEqual(expected.RandomState, loaded.Data.RandomState);
			Assert.AreEqual(expected.PcRating, loaded.Data.PcRating);
			Assert.AreEqual(career.CurrentRankId, loaded.Data.Career.CurrentRankId);
			CollectionAssert.AreEqual(career.CompletedCourseIds, loaded.Data.Career.CompletedCourseIds);
			CollectionAssert.AreEqual(courses.OwnedCourseIds, loaded.Data.Courses.OwnedCourseIds);
			Assert.AreEqual(career.TournamentWins, loaded.Data.Career.TournamentWins);
			Assert.AreEqual(1, loaded.Data.Career.TournamentCooldowns.Count);
			Assert.AreEqual(ContentId.Create("classic.tournament.1"), loaded.Data.Career.TournamentCooldowns[0].TournamentId);
			Assert.AreEqual(2345, loaded.Data.Career.TournamentCooldowns[0].LastWinMinute);
			CollectionAssert.AreEqual(new[] { "tournament-operation-1" }, loaded.Data.Career.TournamentRewardOperationIds);
			CollectionAssert.AreEqual(
				new[] { Guid.ParseExact("0123456789abcdef0123456789abcdef", "N") },
				loaded.Data.ProcessedOperationIds);
			CollectionAssert.AreEqual(new[] { worldChoiceOperationId }, loaded.Data.WorldChoiceOperationIds);
			CollectionAssert.AreEqual(equipment.OwnedItemIds, loaded.Data.Equipment.OwnedItemIds);
			CollectionAssert.AreEqual(equipment.EquippedItemIds, loaded.Data.Equipment.EquippedItemIds);
			CollectionAssert.AreEqual(software.OwnedSoftwareIds, loaded.Data.Software.OwnedSoftwareIds);
			Assert.AreEqual(expected.Character.Money, loaded.Data.Character.Money);
			Assert.AreEqual(bank.DepositBalance, loaded.Data.Bank.DepositBalance);
			Assert.AreEqual(bank.MinimumBalanceThisMonth, loaded.Data.Bank.MinimumBalanceThisMonth);
			Assert.AreEqual(bank.LastInterestMonth, loaded.Data.Bank.LastInterestMonth);
			Assert.AreEqual(housing.ActiveHousingId, loaded.Data.Housing.ActiveHousingId);
			Assert.AreEqual(housing.MonthlyRentMinor, loaded.Data.Housing.MonthlyRentMinor);
			Assert.AreEqual(housing.NextRentPaymentMinute, loaded.Data.Housing.NextRentPaymentMinute);
			CollectionAssert.AreEqual(housing.OwnedHousingIds, loaded.Data.Housing.OwnedHousingIds);
			Assert.AreEqual(transport.ActiveTransportId, loaded.Data.Transport.ActiveTransportId);
			Assert.AreEqual(1, loaded.Data.Businesses.OwnedBusinesses.Count);
			Assert.AreEqual(ContentId.Create("classic.business.01"), loaded.Data.Businesses.OwnedBusinesses[0].BusinessId);
			Assert.AreEqual(2, loaded.Data.Businesses.OwnedBusinesses[0].Level);
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerId, loaded.Data.Businesses.OwnedBusinesses[0].OwnerId);
			Assert.AreEqual(2345, loaded.Data.Businesses.OwnedBusinesses[0].AcquiredAtMinute);
			Assert.IsTrue(loaded.Data.Corporation.IsCreated);
			Assert.AreEqual(98000, loaded.Data.Corporation.CreatedAtMinute);
			Assert.AreEqual(2, loaded.Data.FinancialJournal.Entries.Count);
			Assert.AreEqual("purchase-1", loaded.Data.FinancialJournal.Entries[0].OperationId);
			Assert.AreEqual(-250, loaded.Data.FinancialJournal.Entries[0].WalletDeltaCents);
			Assert.AreEqual(FinancialTransactionType.UnpaidRent, loaded.Data.FinancialJournal.Entries[1].Type);
			Assert.AreEqual(25, loaded.Data.FinancialJournal.Entries[1].AmountCents);
			Assert.AreEqual(0, loaded.Data.FinancialJournal.Entries[1].WalletDeltaCents);
			BankAccount loadedBank = new BankAccount(new Wallet(Money.Zero));
			loadedBank.Restore(loaded.Data.Bank);
			bool repeatedAccrual = loadedBank.TryAccrueMonthlyInterest(6, out Money repeatedInterest);

			Assert.IsFalse(repeatedAccrual);
			Assert.AreEqual(0, repeatedInterest.Cents);
			Assert.AreEqual(bank.DepositBalance, loadedBank.DepositBalance);
			Assert.AreEqual(expected.Character.Xp, loaded.Data.Character.Xp);
			Assert.AreEqual(expected.Character.SatietyRemainder, loaded.Data.Character.SatietyRemainder);
		}

		[Test]
		public async Task LoadBackupAsync_ReturnsTypedSaveDataFromBackupSlot()
		{
			InMemorySavePort savePort = new InMemorySavePort();
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(savePort);
			GameSessionSaveData backup = new GameSessionSaveData(
				2,
				101,
				new CharacterSnapshot(Money.FromCents(12000), 50, 0, 80, 0, 85),
				480,
				71);
			GameSessionSaveData primary = new GameSessionSaveData(
				2,
				202,
				new CharacterSnapshot(Money.FromCents(24000), 100, 1, 90, 0, 75),
				960,
				82);

			SaveResult<GameSessionSaveData> firstSave = await adapter.SaveAsync(backup);
			SaveResult<GameSessionSaveData> secondSave = await adapter.SaveAsync(primary);
			SaveResult<GameSessionSaveData> loadedBackup = await adapter.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Succeeded, firstSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, secondSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, loadedBackup.Status);
			Assert.AreEqual(backup.GameSeed, loadedBackup.Data.GameSeed);
			Assert.AreEqual(backup.Character.Money.Cents, loadedBackup.Data.Character.Money.Cents);
			Assert.AreEqual(backup.TotalMinutes, loadedBackup.Data.TotalMinutes);
		}

		[Test]
		public async Task SaveAndLoadAsync_AtMonthBoundaryDoesNotAccrueClosedMonthTwice()
		{
			GameCalendar calendar = new GameCalendar(30);
			long boundaryMinute = calendar.MinutesPerMonth;
			BankAccountSnapshot beforeBoundary = new BankAccountSnapshot(Money.FromCents(10000), Money.FromCents(10000));
			int accrualCount = 0;
			long accruedInterestCents = 0;
			BankAccountSnapshot boundaryBank = PeriodScheduler.Process(
				calendar,
				boundaryMinute - 1,
				boundaryMinute,
				beforeBoundary,
				(long month, long minute, Money interest) =>
				{
					accrualCount++;
					accruedInterestCents += interest.Cents;
				});
			InMemorySavePort savePort = new InMemorySavePort();
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(savePort);
			GameSessionSaveData boundaryData = new GameSessionSaveData(
				17,
				123,
				new CharacterSnapshot(Money.Zero, 0, 0, 80, 0, 85),
				boundaryMinute,
				456,
				bank: boundaryBank);

			SaveResult<GameSessionSaveData> saved = await adapter.SaveAsync(boundaryData);
			SaveResult<GameSessionSaveData> loaded = await adapter.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(1, accrualCount);
			Assert.AreEqual(50, accruedInterestCents);
			Assert.AreEqual(10050, loaded.Data.Bank.DepositBalance.Cents);
			Assert.AreEqual(10050, loaded.Data.Bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(1, loaded.Data.Bank.LastInterestMonth);

			BankAccountSnapshot repeatedBoundary = PeriodScheduler.Process(
				calendar,
				boundaryMinute - 1,
				boundaryMinute,
				loaded.Data.Bank,
				(long month, long minute, Money interest) =>
				{
					accrualCount++;
					accruedInterestCents += interest.Cents;
				});

			Assert.AreEqual(1, accrualCount);
			Assert.AreEqual(50, accruedInterestCents);
			Assert.AreEqual(loaded.Data.Bank.DepositBalance.Cents, repeatedBoundary.DepositBalance.Cents);
			Assert.AreEqual(loaded.Data.Bank.LastInterestMonth, repeatedBoundary.LastInterestMonth);

			BankAccountSnapshot nextBoundary = PeriodScheduler.Process(
				calendar,
				boundaryMinute,
				2 * boundaryMinute,
				repeatedBoundary,
				(long month, long minute, Money interest) =>
				{
					accrualCount++;
					accruedInterestCents += interest.Cents;
				});

			Assert.AreEqual(2, accrualCount);
			Assert.AreEqual(100, accruedInterestCents);
			Assert.AreEqual(10100, nextBoundary.DepositBalance.Cents);
			Assert.AreEqual(2, nextBoundary.LastInterestMonth);
		}

		[Test]
		public async Task DeleteAsync_RemovesSavedSession()
		{
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(new InMemorySavePort());
			GameSessionSaveData data = new GameSessionSaveData(
				1,
				1,
				new CharacterSnapshot(Money.FromCents(15000), 0, 0, 80, 0, 85),
				480,
				1);
			await adapter.SaveAsync(data);

			SaveResult<GameSessionSaveData> deleted = await adapter.DeleteAsync();
			SaveResult<GameSessionSaveData> loaded = await adapter.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, deleted.Status);
			Assert.AreEqual(SaveStatus.NotFound, loaded.Status);
		}
	}
}