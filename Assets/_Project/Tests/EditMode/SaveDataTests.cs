using System;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;
using RD.Save;
using UnityEngine;

namespace CareerXP.Tests
{
	public sealed class SaveDataTests
	{
		private readonly UnityJsonSaveSerializer _serializer = new UnityJsonSaveSerializer();

		private static SaveData CreateSaveData()
		{
			return new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = 17,
				gameSeed = 123456789,
				rngState = 987654321,
				pcRating = 25,
				currentRankId = "classic.rank.03",
				completedCourseIds = new[] { "classic.course.basics", "classic.course.csharp" },
				ownedCourseIds = new[] { "classic.course.csharp" },
				hasCourseProgress = true,
				courseProgress = new[]
				{
					new SaveCourseProgressData { courseId = "classic.course.csharp", remainingMinutes = 120 }
				},
				tournamentWins = 2,
				hasEquipmentState = true,
				equipment = new SaveEquipmentData
				{
					ownedItemIds = new[] { "classic.pc.cpu.1", "classic.pc.cpu.2" },
					equippedItemIds = new[] { "classic.pc.cpu.2" }
				},
				ownedSoftwareIds = new[] { "classic.software.ide", "classic.software.editor" },
				clock = new SaveClockData { totalMinutes = 2305 },
				character = new SaveCharacterData
				{
					xp = 9876,
					karma = -27,
					satiety = 61,
					satietyRemainder = 37,
					energy = 84
				},
				wallet = new SaveWalletData { balanceCents = 15432 },
				bank = new SaveBankData { depositBalanceCents = 4321, minimumBalanceThisMonthCents = 1234, lastInterestMonth = 4 },
				housing = new SaveHousingData
				{
					activeHousingId = "classic.housing.02",
					monthlyRentMinor = 10000,
					nextRentPaymentMinute = 50000,
					ownedHousingIds = new[] { "classic.housing.06" }
				},
				transport = new SaveTransportData { activeTransportId = "classic.transport.03" },
				ownedBusinesses = new[]
				{
					new SaveBusinessData
					{
						businessId = "classic.business.01",
						level = 2,
						ownerId = BusinessSnapshot.PlayerOwnerIdValue,
						acquiredAtMinute = 2000
					}
				},
				corporationCreated = true,
				corporationCreatedAtMinute = 2200,
				financialTransactions = new[]
				{
					new SaveFinancialTransactionData
					{
						operationId = "purchase-1",
						type = (int)FinancialTransactionType.Expense,
						sourceKey = "classic.course.csharp.name",
						minute = 2305,
						amountCents = 200,
						walletDeltaCents = -200,
						depositDeltaCents = 0
					}
				},
				tournamentCooldowns = new[]
				{
					new SaveTournamentCooldownData { tournamentId = "classic.tournament.1", lastWinMinute = 2200 }
				},
				tournamentRewardOperationIds = new[] { "tournament-operation-1" },
				processedOperationIds = new[] { "0123456789abcdef0123456789abcdef" }
			};
		}

		private static void AssertEquivalent(SaveData expected, SaveData actual)
		{
			Assert.IsNotNull(actual);
			Assert.AreEqual(expected.schemaVersion, actual.schemaVersion);
			Assert.AreEqual(expected.contentVersion, actual.contentVersion);
			Assert.AreEqual(expected.gameSeed, actual.gameSeed);
			Assert.AreEqual(expected.rngState, actual.rngState);
			Assert.AreEqual(expected.pcRating, actual.pcRating);
			Assert.AreEqual(expected.currentRankId, actual.currentRankId);
			CollectionAssert.AreEqual(expected.completedCourseIds, actual.completedCourseIds);
			CollectionAssert.AreEqual(expected.ownedCourseIds, actual.ownedCourseIds);
			Assert.AreEqual(expected.hasCourseProgress, actual.hasCourseProgress);
			Assert.AreEqual(expected.courseProgress.Length, actual.courseProgress.Length);

			for (int index = 0; index < expected.courseProgress.Length; index++)
			{
				Assert.AreEqual(expected.courseProgress[index].courseId, actual.courseProgress[index].courseId);
				Assert.AreEqual(expected.courseProgress[index].remainingMinutes, actual.courseProgress[index].remainingMinutes);
			}

			Assert.AreEqual(expected.tournamentWins, actual.tournamentWins);
			Assert.AreEqual(expected.hasEquipmentState, actual.hasEquipmentState);
			if (expected.equipment == null)
			{
				if (actual.equipment != null)
				{
					Assert.IsEmpty(actual.equipment.ownedItemIds);
					Assert.IsEmpty(actual.equipment.equippedItemIds);
				}
			}
			else
			{
				CollectionAssert.AreEqual(expected.equipment.ownedItemIds, actual.equipment.ownedItemIds);
				CollectionAssert.AreEqual(expected.equipment.equippedItemIds, actual.equipment.equippedItemIds);
			}
			CollectionAssert.AreEqual(expected.ownedSoftwareIds, actual.ownedSoftwareIds);
			Assert.IsNotNull(actual.clock);
			Assert.AreEqual(expected.clock.totalMinutes, actual.clock.totalMinutes);
			Assert.IsNotNull(actual.character);
			Assert.AreEqual(expected.character.xp, actual.character.xp);
			Assert.AreEqual(expected.character.karma, actual.character.karma);
			Assert.AreEqual(expected.character.satiety, actual.character.satiety);
			Assert.AreEqual(expected.character.satietyRemainder, actual.character.satietyRemainder);
			Assert.AreEqual(expected.character.energy, actual.character.energy);
			Assert.IsNotNull(actual.wallet);
			Assert.AreEqual(expected.wallet.balanceCents, actual.wallet.balanceCents);
			Assert.IsNotNull(actual.bank);
			Assert.AreEqual(expected.bank.depositBalanceCents, actual.bank.depositBalanceCents);
			Assert.AreEqual(expected.bank.minimumBalanceThisMonthCents, actual.bank.minimumBalanceThisMonthCents);
			Assert.AreEqual(expected.bank.lastInterestMonth, actual.bank.lastInterestMonth);
			Assert.AreEqual(expected.housing.activeHousingId, actual.housing.activeHousingId);
			Assert.AreEqual(expected.housing.monthlyRentMinor, actual.housing.monthlyRentMinor);
			Assert.AreEqual(expected.housing.nextRentPaymentMinute, actual.housing.nextRentPaymentMinute);
			CollectionAssert.AreEqual(expected.housing.ownedHousingIds, actual.housing.ownedHousingIds);
			Assert.AreEqual(expected.transport.activeTransportId, actual.transport.activeTransportId);
			Assert.AreEqual(expected.ownedBusinesses.Length, actual.ownedBusinesses.Length);
			Assert.AreEqual(expected.corporationCreated, actual.corporationCreated);
			Assert.AreEqual(expected.corporationCreatedAtMinute, actual.corporationCreatedAtMinute);

			for (int index = 0; index < expected.ownedBusinesses.Length; index++)
			{
				Assert.AreEqual(expected.ownedBusinesses[index].businessId, actual.ownedBusinesses[index].businessId);
				Assert.AreEqual(expected.ownedBusinesses[index].level, actual.ownedBusinesses[index].level);
				Assert.AreEqual(expected.ownedBusinesses[index].ownerId, actual.ownedBusinesses[index].ownerId);
				Assert.AreEqual(expected.ownedBusinesses[index].acquiredAtMinute, actual.ownedBusinesses[index].acquiredAtMinute);
			}

			Assert.AreEqual(expected.financialTransactions.Length, actual.financialTransactions.Length);

			for (int index = 0; index < expected.financialTransactions.Length; index++)
			{
				Assert.AreEqual(expected.financialTransactions[index].operationId, actual.financialTransactions[index].operationId);
				Assert.AreEqual(expected.financialTransactions[index].type, actual.financialTransactions[index].type);
				Assert.AreEqual(expected.financialTransactions[index].sourceKey, actual.financialTransactions[index].sourceKey);
				Assert.AreEqual(expected.financialTransactions[index].minute, actual.financialTransactions[index].minute);
				Assert.AreEqual(expected.financialTransactions[index].amountCents, actual.financialTransactions[index].amountCents);
				Assert.AreEqual(expected.financialTransactions[index].walletDeltaCents, actual.financialTransactions[index].walletDeltaCents);
				Assert.AreEqual(expected.financialTransactions[index].depositDeltaCents, actual.financialTransactions[index].depositDeltaCents);
			}

			Assert.AreEqual(expected.tournamentCooldowns.Length, actual.tournamentCooldowns.Length);

			for (int index = 0; index < expected.tournamentCooldowns.Length; index++)
			{
				Assert.AreEqual(expected.tournamentCooldowns[index].tournamentId, actual.tournamentCooldowns[index].tournamentId);
				Assert.AreEqual(expected.tournamentCooldowns[index].lastWinMinute, actual.tournamentCooldowns[index].lastWinMinute);
			}

			CollectionAssert.AreEqual(expected.tournamentRewardOperationIds, actual.tournamentRewardOperationIds);
			CollectionAssert.AreEqual(expected.processedOperationIds, actual.processedOperationIds);
		}

		[Test]
		public void SaveData_RoundTripsEveryFieldIncludingSatietyRemainder()
		{
			SaveData expected = CreateSaveData();

			string payload = _serializer.Serialize(expected);
			SaveData actual = _serializer.Deserialize<SaveData>(payload);

			AssertEquivalent(expected, actual);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, actual.schemaVersion);
		}

		[Test]
		public void SaveData_RoundTripsNumericBoundaries()
		{
			SaveData expected = new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = int.MaxValue,
				gameSeed = long.MinValue,
				rngState = ulong.MaxValue,
				pcRating = StartingConfig.MaximumPcRating,
				tournamentRewardOperationIds = new[] { new string('x', 128) },
				clock = new SaveClockData { totalMinutes = long.MaxValue },
				character = new SaveCharacterData
				{
					xp = long.MaxValue,
					karma = -100,
					satiety = 1,
					satietyRemainder = 59,
					energy = 100
				},
				wallet = new SaveWalletData { balanceCents = long.MaxValue },
				bank = new SaveBankData { depositBalanceCents = long.MaxValue, minimumBalanceThisMonthCents = long.MaxValue, lastInterestMonth = long.MaxValue }
			};

			string payload = _serializer.Serialize(expected);
			SaveData actual = _serializer.Deserialize<SaveData>(payload);

			AssertEquivalent(expected, actual);
		}

		[Test]
		public async Task SaveData_NegativeCourseRemainingMinutes_AreRejected()
		{
			SaveData invalid = CreateSaveData();
			invalid.courseProgress[0].remainingMinutes = -1;
			InMemorySavePort savePort = new InMemorySavePort();

			SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[TestCase("duplicate")]
		[TestCase("futureMinute")]
		[TestCase("zeroLevel")]
		public async Task SaveData_InvalidOwnedBusiness_IsRejected(string invalidCase)
		{
			SaveData invalid = CreateSaveData();

			if (invalidCase == "duplicate")
			{
				invalid.ownedBusinesses = new[] { invalid.ownedBusinesses[0], invalid.ownedBusinesses[0] };
			}
			else if (invalidCase == "futureMinute")
			{
				invalid.ownedBusinesses[0].acquiredAtMinute = invalid.clock.totalMinutes + 1;
			}
			else
			{
				invalid.ownedBusinesses[0].level = 0;
			}

			InMemorySavePort savePort = new InMemorySavePort();
			SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[TestCase(true, -1)]
		[TestCase(false, 0)]
		[TestCase(true, 2306)]
		[TestCase(false, -2)]
		public async Task SaveData_InvalidCorporationState_IsRejected(bool corporationCreated, long createdAtMinute)
		{
			SaveData invalid = CreateSaveData();
			invalid.corporationCreated = corporationCreated;
			invalid.corporationCreatedAtMinute = createdAtMinute;
			InMemorySavePort savePort = new InMemorySavePort();

			SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[Test]
		public async Task SaveData_FinancialTransactionAmountMismatch_IsRejected()
		{
			SaveData invalid = CreateSaveData();
			invalid.financialTransactions[0].amountCents = 199;
			InMemorySavePort savePort = new InMemorySavePort();

			SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[Test]
		public async Task SaveData_UnpaidRentTransactionWithZeroBalanceChanges_IsAccepted()
		{
			SaveData saveData = CreateSaveData();
			SaveFinancialTransactionData unpaidRent = saveData.financialTransactions[0];
			unpaidRent.type = (int)FinancialTransactionType.UnpaidRent;
			unpaidRent.sourceKey = "finance.journal.source.housing_rent_unpaid";
			unpaidRent.amountCents = 25;
			unpaidRent.walletDeltaCents = 0;
			unpaidRent.depositDeltaCents = 0;
			InMemorySavePort savePort = new InMemorySavePort();

			SaveResult<SaveData> saved = await savePort.SaveAsync(saveData);
			SaveResult<SaveData> loaded = await savePort.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual((int)FinancialTransactionType.UnpaidRent, loaded.Data.financialTransactions[0].type);
			Assert.AreEqual(25, loaded.Data.financialTransactions[0].amountCents);
			Assert.AreEqual(0, loaded.Data.financialTransactions[0].walletDeltaCents);
			Assert.AreEqual(0, loaded.Data.financialTransactions[0].depositDeltaCents);
		}

		[Test]
		public async Task SaveData_UnpaidRentTransactionWithBalanceChange_IsRejected()
		{
			SaveData saveData = CreateSaveData();
			saveData.financialTransactions[0].type = (int)FinancialTransactionType.UnpaidRent;
			saveData.financialTransactions[0].amountCents = 100;
			saveData.financialTransactions[0].walletDeltaCents = -100;
			InMemorySavePort savePort = new InMemorySavePort();

			SaveResult<SaveData> result = await savePort.SaveAsync(saveData);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[Test]
		public async Task SaveData_InvalidActiveTransportId_IsRejected()
		{
			InMemorySavePort savePort = new InMemorySavePort();
			SaveData invalid = CreateSaveData();
			invalid.transport.activeTransportId = "Bad.ID";

			SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[Test]
		public async Task SaveData_InvalidTournamentRewardOperationIds_AreRejected()
		{
			string[][] invalidOperationIds =
			{
				null,
				new[] { string.Empty },
				new[] { new string('x', 129) },
				new[] { "duplicate", "duplicate" }
			};
			InMemorySavePort savePort = new InMemorySavePort();

			foreach (string[] operationIds in invalidOperationIds)
			{
				SaveData invalid = CreateSaveData();
				invalid.tournamentRewardOperationIds = operationIds;
				SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

				Assert.AreEqual(SaveStatus.InvalidData, result.Status);
			}
		}

		[Test]
		public async Task SaveData_InvalidProcessedOperationIds_AreRejected()
		{
			string validId = "0123456789abcdef0123456789abcdef";
			string[][] invalidOperationIds =
			{
				null,
				new[] { string.Empty },
				new[] { "not-a-guid" },
				new[] { Guid.Empty.ToString("N") },
				new[] { validId, validId },
				new[] { validId, validId.ToUpperInvariant() }
			};
			InMemorySavePort savePort = new InMemorySavePort();

			foreach (string[] operationIds in invalidOperationIds)
			{
				SaveData invalid = CreateSaveData();
				invalid.processedOperationIds = operationIds;
				SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

				Assert.AreEqual(SaveStatus.InvalidData, result.Status);
			}
		}

		[Test]
		public void SaveData_EmptyPayload_IsRejected()
		{
			Assert.Throws<InvalidSaveDataException>(() => _serializer.Deserialize<SaveData>(string.Empty));
		}

		[Test]
		public void SaveData_IsSerializableWithoutMonoBehaviourDependency()
		{
			Assert.IsTrue(Attribute.IsDefined(typeof(SaveData), typeof(SerializableAttribute)));
			Assert.IsFalse(typeof(MonoBehaviour).IsAssignableFrom(typeof(SaveData)));
		}

		[Test]
		public async Task SaveData_OverdueRentPayment_IsRejected()
		{
			SaveData invalid = CreateSaveData();
			invalid.housing.nextRentPaymentMinute = invalid.clock.totalMinutes;
			InMemorySavePort savePort = new InMemorySavePort();

			SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

			Assert.AreEqual(SaveStatus.InvalidData, result.Status);
		}

		[Test]
		public async Task SaveData_InvalidOwnedHousingIds_AreRejected()
		{
			string[][] invalidHousingIds =
			{
				null,
				new[] { string.Empty },
				new[] { "duplicate", "duplicate" }
			};
			InMemorySavePort savePort = new InMemorySavePort();

			foreach (string[] housingIds in invalidHousingIds)
			{
				SaveData invalid = CreateSaveData();
				invalid.housing.ownedHousingIds = housingIds;
				SaveResult<SaveData> result = await savePort.SaveAsync(invalid);

				Assert.AreEqual(SaveStatus.InvalidData, result.Status);
			}
		}
	}
}