using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ClassicGameSessionFactoryTests
	{
		private sealed class FakeTextSource : ICatalogTextSource
		{
			private readonly Dictionary<string, string> _texts = new Dictionary<string, string>
			{
				{ StartingConfigLoader.BalancePath, "id,value\nstartMoneyMinor,15000\nstartXp,0\nstartKarma,0\nstartSatiety,80\nstartEnergy,85\nstartMinute,480\nstartPcRating,10\nsatietyLossPerHour,3\ncorporationMinBusinesses,3\ncorporationMinCapitalMinor,100000000\nmonthDays,30\n" },
				{ ContentVersionLoader.Path, "contentVersion\n3\n" }
			};

			public Task<string> ReadTextAsync(string path)
			{
				if (_texts.TryGetValue(path, out string text))
				{
					return Task.FromResult(text);
				}

				string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
				string relativePath = path.Replace('/', Path.DirectorySeparatorChar);

				return Task.FromResult(File.ReadAllText(Path.Combine(gameDataRoot, relativePath)));
			}
		}

		[Test]
		public void Constructor_NullSource_ThrowsArgumentNullException()
		{
			FakeTextSource source = new FakeTextSource();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new ClassicGameSessionFactory(null, new ClassicCatalogProvider(source)));

			Assert.AreEqual("source", exception.ParamName);
		}

		[Test]
		public void Constructor_NullCatalogProvider_ThrowsArgumentNullException()
		{
			FakeTextSource source = new FakeTextSource();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new ClassicGameSessionFactory(source, null));

			Assert.AreEqual("catalogProvider", exception.ParamName);
		}

		[Test]
		public void RestoreAsync_NullData_ThrowsArgumentNullException()
		{
			FakeTextSource source = new FakeTextSource();
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, new ClassicCatalogProvider(source));

			ArgumentNullException exception = Assert.ThrowsAsync<ArgumentNullException>(() => factory.RestoreAsync(null));

			Assert.AreEqual("data", exception.ParamName);
		}

		[Test]
		public async Task RestoreAsync_MismatchedSavedPcRating_ThrowsInvalidOperationException()
		{
			FakeTextSource source = new FakeTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			await catalogProvider.LoadAsync();
			PcEquipmentDefinition cpu = catalogProvider.Catalog.Equipment.Get(ContentId.Create("classic.pc.cpu.2"));
			PcEquipmentState equipmentState = new PcEquipmentState(catalogProvider.Catalog.Equipment.All);
			equipmentState.TryAddOwnedItem(cpu);
			equipmentState.Equip(cpu.Slot, cpu.Id);
			PcEquipmentSnapshot equipment = equipmentState.Capture();
			GameSessionSaveData data = new GameSessionSaveData(
				3,
				42,
				new CharacterSnapshot(Money.FromCents(15000), 0, 0, 80, 0, 85),
				480,
				19,
				10,
				equipment: equipment);
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, catalogProvider);

			InvalidOperationException exception = Assert.ThrowsAsync<InvalidOperationException>(() => factory.RestoreAsync(data));

			StringAssert.Contains("The saved PC rating does not match the saved equipment loadout", exception.Message);
		}

		[Test]
		public async Task CreateNewAsync_UsesConfiguredBalanceAndContentVersion()
		{
			FakeTextSource source = new FakeTextSource();
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, new ClassicCatalogProvider(source));

			GameSessionState session = await factory.CreateNewAsync(1234);

			Assert.AreEqual(1234, session.GameSeed);
			Assert.AreEqual(3, session.ContentVersion);
			Assert.AreEqual(15000, session.State.Character.MoneyMinor);
			Assert.AreEqual(0, session.State.Character.Xp);
			Assert.AreEqual(0, session.State.Character.Karma);
			Assert.AreEqual(80, session.State.Character.Satiety);
			Assert.AreEqual(85, session.State.Character.Energy);
			Assert.AreEqual(480, session.State.Clock.TotalMinutes);
			Assert.AreEqual(6, session.State.Equipment.EquippedItemCount);
			Assert.AreEqual(10, session.State.PcRating);
		}

		[Test]
		public async Task RestoreAsync_RestoresSnapshotWithoutAdvancingClock()
		{
			long minutesBeforeMonthBoundary = new GameCalendar(30).MinutesPerMonth - 1;
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(34567), 123, 8, 63, 41, 52);
			CareerProgressionSnapshot career = new CareerProgressionSnapshot(
				ContentId.Create("classic.rank.03"),
				new[] { ContentId.Create("classic.course.basics") },
				2);
			BankAccountSnapshot bank = new BankAccountSnapshot(Money.FromCents(5678), Money.FromCents(3456));
			BusinessSnapshot businesses = new BusinessSnapshot(new[]
			{
				new BusinessOwnershipSnapshot(
					ContentId.Create("classic.business.01"),
					1,
					BusinessSnapshot.PlayerOwnerId,
					123)
			});
			GameSessionSaveData data = new GameSessionSaveData(
				2,
				71,
				character,
				minutesBeforeMonthBoundary,
				8080UL,
				career: career,
				bank: bank,
				businesses: businesses,
				corporation: new CorporationSnapshot(true, 4000),
				adRewards: new AdRewardSnapshot(20, 2, new[] { Guid.NewGuid() }),
				businessIncome: new BusinessIncomeSnapshot(4, 1500, 900, 300));
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(new InMemorySavePort());
			Assert.AreEqual(SaveStatus.Succeeded, (await adapter.SaveAsync(data)).Status);
			data = (await adapter.LoadAsync()).Data;
			FakeTextSource source = new FakeTextSource();
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, new ClassicCatalogProvider(source));

			GameSessionState restored = await factory.RestoreAsync(data);

			Assert.AreEqual(minutesBeforeMonthBoundary, restored.State.Clock.TotalMinutes);
			Assert.AreEqual(34567, restored.State.Character.MoneyMinor);
			Assert.AreEqual(123, restored.State.Character.Xp);
			Assert.AreEqual(8080UL, restored.State.Random.State);
			Assert.AreEqual(career.CurrentRankId, restored.State.Career.CurrentRankId);
			CollectionAssert.AreEqual(career.CompletedCourseIds, restored.State.Career.CompletedCourseIds);
			Assert.AreEqual(career.TournamentWins, restored.State.Career.TournamentWins);
			Assert.AreEqual(bank.DepositBalance, restored.State.Bank.DepositBalance);
			Assert.AreEqual(bank.MinimumBalanceThisMonth, restored.State.Bank.MinimumBalanceThisMonth);
			Assert.IsTrue(restored.State.Businesses.TryGet(ContentId.Create("classic.business.01"), out BusinessOwnershipSnapshot ownership));
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerId, ownership.OwnerId);
			Assert.AreEqual(123, ownership.AcquiredAtMinute);
			Assert.AreEqual(4, restored.State.BusinessIncome.Capture().ClosedPeriods);
			Assert.AreEqual(1500, restored.State.BusinessIncome.Capture().ElapsedMilliseconds);
			Assert.AreEqual(900, restored.State.BusinessIncome.Capture().GrossUnits);
			Assert.AreEqual(300, restored.State.BusinessIncome.Capture().UpkeepUnits);
			Assert.AreEqual(2, restored.State.AdRewards.Capture().Count);
			Assert.IsTrue(restored.State.Corporation.IsCreated);
			Assert.AreEqual(4000, restored.State.Corporation.CreatedAtMinute);
			Assert.AreEqual(71, restored.GameSeed);
			Assert.AreEqual(6, restored.State.Equipment.EquippedItemCount);
			Assert.AreEqual(10, restored.State.PcRating);
		}

		[Test]
		public async Task RestoreAsync_RestoresSavedEquipmentLoadout()
		{
			FakeTextSource source = new FakeTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			await catalogProvider.LoadAsync();
			PcEquipmentDefinition cpu = catalogProvider.Catalog.Equipment.Get(ContentId.Create("classic.pc.cpu.2"));
			PcEquipmentState equipmentState = new PcEquipmentState(catalogProvider.Catalog.Equipment.All);
			equipmentState.TryAddOwnedItem(cpu);
			equipmentState.Equip(cpu.Slot, cpu.Id);
			PcEquipmentSnapshot equipment = equipmentState.Capture();
			GameSessionSaveData data = new GameSessionSaveData(
				3,
				42,
				new CharacterSnapshot(Money.FromCents(15000), 0, 0, 80, 0, 85),
				480,
				19,
				6,
				equipment: equipment);
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, catalogProvider);

			GameSessionState restored = await factory.RestoreAsync(data);

			CollectionAssert.AreEqual(equipment.OwnedItemIds, restored.State.Equipment.Capture().OwnedItemIds);
			CollectionAssert.AreEqual(equipment.EquippedItemIds, restored.State.Equipment.Capture().EquippedItemIds);
			Assert.AreEqual(6, restored.State.PcRating);
		}

		[Test]
		public async Task RestoreAsync_LegacyPcRatingMapsToPresetWithoutChargingAgain()
		{
			FakeTextSource source = new FakeTextSource();
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(source, new ClassicCatalogProvider(source));
			GameSessionSaveData data = new GameSessionSaveData(
				3,
				71,
				new CharacterSnapshot(Money.Zero, 0, 0, 80, 0, 85),
				480,
				19,
				25);

			GameSessionState restored = await factory.RestoreAsync(data);

			Assert.AreEqual(0, restored.State.Character.MoneyMinor);
			Assert.AreEqual(25, restored.State.PcRating);
			Assert.AreEqual(6, restored.State.Equipment.OwnedItemCount);
			Assert.AreEqual(6, restored.State.Equipment.EquippedItemCount);
		}

		[TestCase("contentVersion\n0\n")]
		[TestCase("contentVersion\n1\n2\n")]
		public void ContentVersionLoader_InvalidVersion_ThrowsCatalogImportException(string text)
		{
			Assert.Throws<CatalogImportException>(() => ContentVersionLoader.Load(text));
		}
	}
}