using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;
using RD.Save;

namespace CareerXP.Tests
{
	public sealed class SaveDataMigrationTests
	{
		private const string PurchaseOperationId = "0123456789abcdef0123456789abcdef";
		private static readonly string WorldChoiceOperationId = new Guid(1, 0x4358, 0x4C57, 0xC4, 0x01, 0, 0, 0, 0, 0, 1).ToString("N");

		private string _saveDirectory;
		private FileSavePort _port;

		[SetUp]
		public void SetUp()
		{
			_saveDirectory = Path.Combine(Path.GetTempPath(), "CareerXP.SaveDataMigrationTests." + Guid.NewGuid().ToString("N"));
			_port = new FileSavePort(_saveDirectory);
		}

		[TearDown]
		public void TearDown()
		{
			if (Directory.Exists(_saveDirectory))
			{
				Directory.Delete(_saveDirectory, true);
			}
		}

		[TestCase(0)]
		[TestCase(1)]
		[TestCase(2)]
		[TestCase(3)]
		[TestCase(4)]
		[TestCase(5)]
		[TestCase(6)]
		[TestCase(7)]
		[TestCase(8)]
		[TestCase(9)]
		[TestCase(10)]
		[TestCase(11)]
		[TestCase(12)]
		[TestCase(13)]
		[TestCase(14)]
		[TestCase(15)]
		[TestCase(16)]
		[TestCase(17)]
		[TestCase(18)]
		[TestCase(19)]
		[TestCase(20)]
		[TestCase(21)]
		[TestCase(22)]
		public async Task LoadAsync_SupportedSchema_PreservesProgressAndPurchases(int schemaVersion)
		{
			string payload = CreateSchemaPayload(schemaVersion);
			WritePrimarySave(payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status, "Schema version " + schemaVersion);
			Assert.IsNotNull(loaded.Data);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(15432, loaded.Data.wallet.balanceCents);
			Assert.AreEqual(2305, loaded.Data.clock.totalMinutes);
			Assert.AreEqual(9876, loaded.Data.character.xp);
			Assert.AreEqual(schemaVersion == 0 ? 0 : 37, loaded.Data.character.satietyRemainder);
			Assert.AreEqual(
				schemaVersion >= 3 ? "classic.rank.03" : "classic.rank.01",
				loaded.Data.currentRankId);
			Assert.AreEqual(
				schemaVersion >= 2 ? 25 : StartingConfig.DefaultPcRating,
				loaded.Data.pcRating);
			Assert.AreEqual(schemaVersion >= 3 ? 2 : 0, loaded.Data.tournamentWins);
			Assert.AreEqual(schemaVersion >= 7, loaded.Data.hasCourseProgress);
			Assert.AreEqual(schemaVersion >= 7 ? 1 : 0, loaded.Data.courseProgress.Length);

			if (schemaVersion >= 7)
			{
				Assert.AreEqual("classic.course.csharp", loaded.Data.courseProgress[0].courseId);
			}

			string[] expectedCompletedCourseIds = schemaVersion >= 3
				? new[] { "classic.course.basics", "classic.course.csharp" }
				: new string[0];
			string[] expectedOwnedCourseIds = schemaVersion >= 6
				? new[] { "classic.course.csharp" }
				: schemaVersion >= 3 ? expectedCompletedCourseIds : new string[0];
			CollectionAssert.AreEqual(expectedCompletedCourseIds, loaded.Data.completedCourseIds);
			CollectionAssert.AreEqual(expectedOwnedCourseIds, loaded.Data.ownedCourseIds);

			if (schemaVersion >= 4)
			{
				Assert.IsTrue(loaded.Data.hasEquipmentState);
				CollectionAssert.AreEqual(new[] { "classic.pc.cpu.1", "classic.pc.cpu.2" }, loaded.Data.equipment.ownedItemIds);
			}
			else
			{
				Assert.IsFalse(loaded.Data.hasEquipmentState);
			}

			CollectionAssert.AreEqual(
				schemaVersion >= 5 ? new[] { "classic.software.ide", "classic.software.editor" } : new string[0],
				loaded.Data.ownedSoftwareIds);
			CollectionAssert.AreEqual(
				schemaVersion >= 14 ? new[] { "classic.housing.06" } : new string[0],
				loaded.Data.housing.ownedHousingIds);
			CollectionAssert.AreEqual(
				schemaVersion >= 21 ? new[] { "classic.goods.mug" } : new string[0],
				loaded.Data.ownedGoodsIds);

			Assert.AreEqual(
				schemaVersion >= 13 ? "classic.housing.02" : HousingSnapshot.BasicHousingIdValue,
				loaded.Data.housing.activeHousingId);
			Assert.AreEqual(
				schemaVersion >= 15 ? "classic.transport.03" : string.Empty,
				loaded.Data.transport.activeTransportId ?? string.Empty);
			Assert.AreEqual(schemaVersion >= 16 ? 1 : 0, loaded.Data.ownedBusinesses.Length);
			Assert.AreEqual(schemaVersion >= 17, loaded.Data.corporationCreated);
			Assert.AreEqual(schemaVersion >= 17 ? 2200 : -1, loaded.Data.corporationCreatedAtMinute);
			Assert.AreEqual(schemaVersion >= 8 ? 4321 : 0, loaded.Data.bank.depositBalanceCents);
			Assert.AreEqual(schemaVersion >= 9 ? 4 : 0, loaded.Data.bank.lastInterestMonth);
			Assert.AreEqual(schemaVersion >= 10 ? 1 : 0, loaded.Data.financialTransactions.Length);
			Assert.AreEqual(schemaVersion >= 11 ? 1 : 0, loaded.Data.tournamentCooldowns.Length);
			string[] expectedTournamentRewardOperationIds = schemaVersion >= 12
				? new[] { "tournament-operation-1" }
				: schemaVersion >= 10 ? new[] { PurchaseOperationId } : new string[0];
			CollectionAssert.AreEqual(expectedTournamentRewardOperationIds, loaded.Data.tournamentRewardOperationIds);
			CollectionAssert.AreEqual(
				schemaVersion >= 10 ? new[] { PurchaseOperationId } : new string[0],
				loaded.Data.processedOperationIds);
			CollectionAssert.AreEqual(
				schemaVersion >= 21 ? new[] { WorldChoiceOperationId } : new string[0],
				loaded.Data.worldChoiceOperationIds);
			Assert.AreEqual(schemaVersion >= 20 ? 1000 : 0, loaded.Data.businessIncome.elapsedMilliseconds);
			Assert.AreEqual(schemaVersion >= 20 ? 120 : 0, loaded.Data.businessIncome.grossUnits);
		}

		[TestCase(-1)]
		[TestCase(SaveData.CurrentSchemaVersion + 1)]
		public async Task LoadAsync_UnsupportedSchema_IsRefusedWithoutChangingSource(int schemaVersion)
		{
			string payload = CreateSchemaPayload(schemaVersion);
			WritePrimarySave(payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();
			string persistedPayload = File.ReadAllText(Path.Combine(_saveDirectory, "profile.json"));

			Assert.AreEqual(SaveStatus.InvalidData, loaded.Status);
			Assert.AreEqual(payload, persistedPayload);
		}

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
				ownedGoodsIds = new[] { "classic.goods.mug" },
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
						operationId = PurchaseOperationId,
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
				processedOperationIds = new[] { PurchaseOperationId },
				worldChoiceOperationIds = new[] { WorldChoiceOperationId },
				businessIncome = new SaveBusinessIncomeData
				{
					closedPeriods = 2,
					elapsedMilliseconds = 1000,
					grossUnits = 120,
					upkeepUnits = 20
				}
			};
		}

		private static string CreateSchemaPayload(int schemaVersion)
		{
			SaveData data = CreateSaveData();

			if (schemaVersion == 21)
			{
				data.processedOperationIds = new[] { PurchaseOperationId, WorldChoiceOperationId };
				data.worldChoiceOperationIds = new string[0];
			}

			string serialized = new UnityJsonSaveSerializer().Serialize(data);

			using (JsonDocument document = JsonDocument.Parse(serialized))
			using (MemoryStream stream = new MemoryStream())
			{
				Utf8JsonWriter writer = new Utf8JsonWriter(stream);

				using (writer)
				{
					writer.WriteStartObject();

					foreach (JsonProperty property in document.RootElement.EnumerateObject())
					{
						if (property.Name == "schemaVersion")
						{
							writer.WriteNumber("schemaVersion", schemaVersion);
							continue;
						}

						if (schemaVersion < GetIntroductionVersion(property.Name))
						{
							continue;
						}

						if (property.Name == "character" && schemaVersion == 0)
						{
							WriteObjectWithoutProperty(writer, property.Name, property.Value, "satietyRemainder");
						}
						else if (property.Name == "bank" && schemaVersion == 8)
						{
							WriteObjectWithoutProperty(writer, property.Name, property.Value, "lastInterestMonth");
						}
						else if (property.Name == "housing" && schemaVersion == 13)
						{
							WriteObjectWithoutProperty(writer, property.Name, property.Value, "ownedHousingIds");
						}
						else
						{
							property.WriteTo(writer);
						}
					}

					writer.WriteEndObject();
					writer.Flush();
				}

				return Encoding.UTF8.GetString(stream.ToArray());
			}
		}

		private static int GetIntroductionVersion(string propertyName)
		{
			if (propertyName == "schemaVersion"
				|| propertyName == "contentVersion"
				|| propertyName == "gameSeed"
				|| propertyName == "rngState"
				|| propertyName == "clock"
				|| propertyName == "character"
				|| propertyName == "wallet")
			{
				return 0;
			}

			if (propertyName == "pcRating")
			{
				return 2;
			}

			if (propertyName == "currentRankId" || propertyName == "completedCourseIds" || propertyName == "tournamentWins")
			{
				return 3;
			}

			if (propertyName == "equipment" || propertyName == "hasEquipmentState")
			{
				return 4;
			}

			if (propertyName == "ownedSoftwareIds")
			{
				return 5;
			}

			if (propertyName == "ownedCourseIds")
			{
				return 6;
			}

			if (propertyName == "courseProgress" || propertyName == "hasCourseProgress")
			{
				return 7;
			}

			if (propertyName == "bank")
			{
				return 8;
			}

			if (propertyName == "financialTransactions")
			{
				return 10;
			}

			if (propertyName == "tournamentCooldowns")
			{
				return 11;
			}

			if (propertyName == "tournamentRewardOperationIds")
			{
				return 12;
			}

			if (propertyName == "housing")
			{
				return 13;
			}

			if (propertyName == "transport")
			{
				return 15;
			}

			if (propertyName == "ownedBusinesses")
			{
				return 16;
			}

			if (propertyName == "corporationCreated" || propertyName == "corporationCreatedAtMinute")
			{
				return 17;
			}

			if (propertyName == "processedOperationIds")
			{
				return 18;
			}

			if (propertyName == "adRewards")
			{
				return 19;
			}

			if (propertyName == "businessIncome")
			{
				return 20;
			}

			if (propertyName == "ownedGoodsIds")
			{
				return 21;
			}

			if (propertyName == "worldChoiceOperationIds")
			{
				return 22;
			}

			throw new ArgumentException("Unknown save field.", nameof(propertyName));
		}

		private static void WriteObjectWithoutProperty(Utf8JsonWriter writer, string propertyName, JsonElement value, string omittedName)
		{
			writer.WriteStartObject(propertyName);

			foreach (JsonProperty property in value.EnumerateObject())
			{
				if (property.Name != omittedName)
				{
					property.WriteTo(writer);
				}
			}

			writer.WriteEndObject();
		}

		private void WritePrimarySave(string payload)
		{
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), payload);
		}
	}
}