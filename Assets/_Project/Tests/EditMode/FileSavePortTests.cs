using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;
using RD.Save;

namespace CareerXP.Tests
{
	public sealed class FileSavePortTests
	{
		private string _saveDirectory;
		private FileSavePort _port;

		[SetUp]
		public void SetUp()
		{
			_saveDirectory = Path.Combine(Path.GetTempPath(), "CareerXP.SavePortTests." + Guid.NewGuid().ToString("N"));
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

		private static SaveData CreateSaveData(long balanceCents)
		{
			return new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = 17,
				gameSeed = 123456789,
				rngState = 987654321,
				currentRankId = "classic.rank.03",
				completedCourseIds = new[] { "classic.course.basics", "classic.course.csharp" },
				tournamentWins = 2,
				clock = new SaveClockData { totalMinutes = 2305 },
				character = new SaveCharacterData
				{
					xp = 9876,
					karma = -27,
					satiety = 61,
					satietyRemainder = 37,
					energy = 84
				},
				wallet = new SaveWalletData { balanceCents = balanceCents },
				bank = new SaveBankData { depositBalanceCents = 5432, minimumBalanceThisMonthCents = 3210 }
			};
		}

		private static SaveData CreateBoundarySaveData()
		{
			return new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = 1,
				gameSeed = long.MinValue,
				rngState = 0,
				pcRating = 0,
				clock = new SaveClockData { totalMinutes = 0 },
				character = new SaveCharacterData
				{
					xp = 0,
					karma = -100,
					satiety = 0,
					satietyRemainder = 59,
					energy = 100
				},
				wallet = new SaveWalletData { balanceCents = 0 }
			};
		}

		private static SaveData CreateUpperBoundarySaveData()
		{
			return new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = int.MaxValue,
				gameSeed = long.MaxValue,
				rngState = ulong.MaxValue,
				pcRating = StartingConfig.MaximumPcRating,
				clock = new SaveClockData { totalMinutes = long.MaxValue },
				character = new SaveCharacterData
				{
					xp = long.MaxValue,
					karma = 100,
					satiety = 100,
					satietyRemainder = 0,
					energy = 0
				},
				wallet = new SaveWalletData { balanceCents = long.MaxValue },
				bank = new SaveBankData { depositBalanceCents = long.MaxValue, minimumBalanceThisMonthCents = long.MaxValue }
			};
		}

		private static FileSaveStorage GetStorage(FileSavePort port)
		{
			FieldInfo field = typeof(FileSavePort).GetField("_storage", BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.IsNotNull(field);

			return (FileSaveStorage)field.GetValue(port);
		}

		private static void SetAfterTempWritten(FileSavePort port, Action<string> callback)
		{
			FileSaveStorage storage = GetStorage(port);
			PropertyInfo property = typeof(FileSaveStorage).GetProperty(
				"AfterTempWritten",
				BindingFlags.Instance | BindingFlags.NonPublic
			);
			Assert.IsNotNull(property);
			property.SetValue(storage, callback);
		}

		[Test]
		public void Failure_NonSuccessStatus_ReturnsFailureWithoutData()
		{
			SaveResult<SaveData> result = SaveResult<SaveData>.Failure(SaveStatus.NotFound);

			Assert.AreEqual(SaveStatus.NotFound, result.Status);
			Assert.IsNull(result.Data);
			Assert.IsFalse(result.Succeeded);
		}

		[Test]
		public void Failure_SucceededStatus_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => SaveResult<SaveData>.Failure(SaveStatus.Succeeded));

			Assert.AreEqual("status", exception.ParamName);
		}

		[Test]
		public async Task SaveAsync_WhenSuccessful_RoundTripsDataAndRotatesBackup()
		{
			SaveResult<SaveData> firstSave = await _port.SaveAsync(CreateSaveData(1000));
			SaveResult<SaveData> backupBeforeSecondSave = await _port.LoadBackupAsync();
			SaveResult<SaveData> secondSave = await _port.SaveAsync(CreateSaveData(2000));
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Succeeded, firstSave.Status);
			Assert.AreEqual(SaveStatus.NotFound, backupBeforeSecondSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, secondSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, primary.Status);
			Assert.AreEqual(2000, primary.Data.wallet.balanceCents);
			Assert.AreEqual(2305, primary.Data.clock.totalMinutes);
			Assert.AreEqual(37, primary.Data.character.satietyRemainder);
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
		}

		[Test]
		public async Task SaveAsync_WhenInterruptedBeforeReplace_PreservesPrimaryAndBackup()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			SetAfterTempWritten(_port, _ => throw new IOException("Injected interruption."));

			SaveResult<SaveData> interruptedSave = await _port.SaveAsync(CreateSaveData(3000));

			SetAfterTempWritten(_port, null);
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Failed, interruptedSave.Status);
			Assert.AreEqual(2000, primary.Data.wallet.balanceCents);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
		}

		[Test]
		public async Task SaveAsync_WhenDataIsNull_ReturnsInvalidDataWithoutChangingPrimary()
		{
			await _port.SaveAsync(CreateSaveData(1000));

			SaveResult<SaveData> failed = await _port.SaveAsync(null);
			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.InvalidData, failed.Status);
			Assert.AreEqual(1000, primary.Data.wallet.balanceCents);
		}

		[Test]
		public async Task SaveAsync_WhenDataIsOutsideSupportedRanges_ReturnsInvalidDataWithoutChangingCopies()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			SaveData invalidData = CreateSaveData(3000);
			invalidData.character.energy = -1;

			SaveResult<SaveData> failed = await _port.SaveAsync(invalidData);
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.InvalidData, failed.Status);
			Assert.AreEqual(2000, primary.Data.wallet.balanceCents);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
		}

		[Test]
		public async Task LoadAsync_WhenNoSaveExists_ReturnsNotFound()
		{
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.NotFound, primary.Status);
			Assert.AreEqual(SaveStatus.NotFound, backup.Status);
		}

		[Test]
		public async Task LoadAsync_SchemaThreeMigratesWithNoInventedEquipment()
		{
			string legacyPayload = "{\"schemaVersion\":3,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.IsFalse(loaded.Data.hasEquipmentState);
			Assert.IsEmpty(loaded.Data.ownedSoftwareIds);

			if (loaded.Data.equipment != null)
			{
				Assert.IsEmpty(loaded.Data.equipment.ownedItemIds);
				Assert.IsEmpty(loaded.Data.equipment.equippedItemIds);
			}
		}

		[Test]
		public async Task LoadAsync_SchemaSeventeenMigratesFinancialOperationIds()
		{
			string operationId = Guid.NewGuid().ToString("N");
			SaveData legacyData = CreateSaveData(1234);
			legacyData.schemaVersion = 17;
			legacyData.financialTransactions = new[]
			{
				new SaveFinancialTransactionData
				{
					operationId = operationId,
					type = (int)FinancialTransactionType.Expense,
					sourceKey = "test.purchase",
					minute = 2305,
					amountCents = 50,
					walletDeltaCents = -50,
					depositDeltaCents = 0
				}
			};
			string serialized = new UnityJsonSaveSerializer().Serialize(legacyData);
			string legacyPayload;

			using (JsonDocument document = JsonDocument.Parse(serialized))
			using (MemoryStream stream = new MemoryStream())
			{
				Utf8JsonWriter writer = new Utf8JsonWriter(stream);

				using (writer)
				{
					writer.WriteStartObject();

					foreach (JsonProperty property in document.RootElement.EnumerateObject())
					{
						if (property.Name != "processedOperationIds")
						{
							property.WriteTo(writer);
						}
					}

					writer.WriteEndObject();
					writer.Flush();
				}

				legacyPayload = Encoding.UTF8.GetString(stream.ToArray());
			}

			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			CollectionAssert.AreEqual(new[] { operationId }, loaded.Data.processedOperationIds);
		}

		[Test]
		public async Task LoadAsync_SchemaNineteenStartsBusinessIncomeFromZero()
		{
			string payload = new UnityJsonSaveSerializer().Serialize(CreateSaveData(1234));
			int start = payload.IndexOf(",\"businessIncome\":", StringComparison.Ordinal);
			int end = payload.IndexOf('}', start) + 1;
			payload = payload.Remove(start, end - start)
				.Replace("\"schemaVersion\":" + SaveData.CurrentSchemaVersion, "\"schemaVersion\":19");
			StringAssert.Contains("\"schemaVersion\":19", payload);
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(1234, loaded.Data.wallet.balanceCents);
			Assert.AreEqual(0, loaded.Data.businessIncome.elapsedMilliseconds);
			Assert.AreEqual(0, loaded.Data.businessIncome.grossUnits);
		}

		[Test]
		public async Task LoadAsync_SchemaTwentyStartsWithoutGoods()
		{
			string payload = new UnityJsonSaveSerializer().Serialize(CreateSaveData(1234));
			payload = payload.Replace(",\"ownedGoodsIds\":[]", string.Empty)
				.Replace("\"schemaVersion\":" + SaveData.CurrentSchemaVersion, "\"schemaVersion\":20");
			StringAssert.DoesNotContain("ownedGoodsIds", payload);
			StringAssert.Contains("\"schemaVersion\":20", payload);
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(1234, loaded.Data.wallet.balanceCents);
			Assert.IsEmpty(loaded.Data.ownedGoodsIds);
		}

		[Test]
		public async Task LoadAsync_SchemaTwentyOneBoundsOperationsAndPreservesWorldChoices()
		{
			SaveData legacyData = CreateSaveData(1234);
			string[] operationIds = new string[GameState.MaximumProcessedOperationIds + 2];

			for (int index = 0; index < GameState.MaximumProcessedOperationIds + 1; index++)
			{
				operationIds[index] = new Guid(index + 1, 0x1234, 0x5678, 0xC4, 0x01, 0, 0, 0, 0, 0, 1).ToString("N");
			}

			Guid worldChoiceOperationId = new Guid(1, 0x4358, 0x4C57, 0xC4, 0x01, 0, 0, 0, 0, 0, 1);
			operationIds[operationIds.Length - 1] = worldChoiceOperationId.ToString("N");
			legacyData.processedOperationIds = operationIds;
			string payload = new UnityJsonSaveSerializer().Serialize(legacyData)
				.Replace(",\"worldChoiceOperationIds\":[]", string.Empty)
				.Replace("\"schemaVersion\":" + SaveData.CurrentSchemaVersion, "\"schemaVersion\":21");
			StringAssert.DoesNotContain("worldChoiceOperationIds", payload);
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();
			string[] expectedOperationIds = new string[GameState.MaximumProcessedOperationIds];
			Array.Copy(operationIds, 1, expectedOperationIds, 0, expectedOperationIds.Length);

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			CollectionAssert.AreEqual(expectedOperationIds, loaded.Data.processedOperationIds);
			CollectionAssert.AreEqual(new[] { worldChoiceOperationId.ToString("N") }, loaded.Data.worldChoiceOperationIds);
		}

		[Test]
		public async Task SaveAsync_Goods_RoundTripsAndRefusesDuplicates()
		{
			SaveData data = CreateSaveData(1234);
			data.ownedGoodsIds = new[] { "classic.goods.mug", "classic.goods.cactus" };

			SaveResult<SaveData> saved = await _port.SaveAsync(data);
			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			CollectionAssert.AreEqual(data.ownedGoodsIds, loaded.Data.ownedGoodsIds);

			data.ownedGoodsIds = new[] { "classic.goods.mug", "classic.goods.mug" };
			SaveResult<SaveData> refused = await _port.SaveAsync(data);

			Assert.AreEqual(SaveStatus.InvalidData, refused.Status);
		}

		[Test]
		public async Task SaveAsync_ProcessedOperationIdsAboveLimit_IsRefused()
		{
			SaveData data = CreateSaveData(1234);
			data.processedOperationIds = new string[GameState.MaximumProcessedOperationIds + 1];

			for (int index = 0; index < data.processedOperationIds.Length; index++)
			{
				data.processedOperationIds[index] = new Guid(index + 1, 0x1234, 0x5678, 0xC4, 0x01, 0, 0, 0, 0, 0, 1).ToString("N");
			}

			SaveResult<SaveData> saved = await _port.SaveAsync(data);

			Assert.AreEqual(SaveStatus.InvalidData, saved.Status);
		}

		[Test]
		public async Task SaveAsync_InvalidWorldChoiceOperationId_IsRefused()
		{
			SaveData data = CreateSaveData(1234);
			data.worldChoiceOperationIds = new[] { Guid.NewGuid().ToString("N") };

			SaveResult<SaveData> saved = await _port.SaveAsync(data);

			Assert.AreEqual(SaveStatus.InvalidData, saved.Status);
		}

		[Test]
		public async Task SaveAsync_InvalidBusinessIncome_IsRefused()
		{
			SaveData data = CreateSaveData(1234);
			data.businessIncome.upkeepUnits = 1;

			SaveResult<SaveData> saved = await _port.SaveAsync(data);

			Assert.AreEqual(SaveStatus.InvalidData, saved.Status);
		}

		[Test]
		public async Task LoadAsync_SchemaFourteenAddsEmptyActiveTransport()
		{
			string currentPayload = new UnityJsonSaveSerializer().Serialize(CreateSaveData(1234));
			string legacyPayload;

			using (JsonDocument document = JsonDocument.Parse(currentPayload))
			using (MemoryStream stream = new MemoryStream())
			{
				Utf8JsonWriter writer = new Utf8JsonWriter(stream);

				using (writer)
				{
					writer.WriteStartObject();

					foreach (JsonProperty property in document.RootElement.EnumerateObject())
					{
						if (property.Name == "transport")
						{
							continue;
						}

						if (property.Name == "schemaVersion")
						{
							writer.WriteNumber("schemaVersion", 14);
						}
						else
						{
							property.WriteTo(writer);
						}
					}

					writer.WriteEndObject();
					writer.Flush();
				}

				legacyPayload = Encoding.UTF8.GetString(stream.ToArray());
			}

			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(string.Empty, loaded.Data.transport.activeTransportId);
		}

		[Test]
		public async Task LoadAsync_SchemaFourAddsEmptySoftwareOwnership()
		{
			string legacyPayload = "{\"schemaVersion\":4,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"equipment\":null,\"hasEquipmentState\":false,\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.IsEmpty(loaded.Data.ownedSoftwareIds);
		}

		[Test]
		public async Task LoadAsync_SchemaFiveCopiesCompletedCourseIdsIntoOwnership()
		{
			string legacyPayload = "{\"schemaVersion\":5,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[\"classic.course.basics\"],\"tournamentWins\":0,\"equipment\":null,\"hasEquipmentState\":false,\"ownedSoftwareIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			CollectionAssert.AreEqual(new[] { "classic.course.basics" }, loaded.Data.completedCourseIds);
			CollectionAssert.AreEqual(new[] { "classic.course.basics" }, loaded.Data.ownedCourseIds);
		}

		[Test]
		public async Task LoadAsync_SchemaSixAddsUninitializedCourseProgress()
		{
			string legacyPayload = "{\"schemaVersion\":6,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"hasEquipmentState\":false,\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[\"classic.course.csharp\"],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.IsFalse(loaded.Data.hasCourseProgress);
			Assert.IsEmpty(loaded.Data.courseProgress);
			CollectionAssert.AreEqual(new[] { "classic.course.csharp" }, loaded.Data.ownedCourseIds);

			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(_port);
			SaveResult<GameSessionSaveData> restored = await adapter.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, restored.Status);
			Assert.IsFalse(restored.Data.Courses.HasStudyProgress);
			CollectionAssert.AreEqual(new[] { ContentId.Create("classic.course.csharp") }, restored.Data.Courses.OwnedCourseIds);
		}

		[Test]
		public async Task LoadAsync_SchemaSevenAddsEmptyBankStateWithoutChangingWallet()
		{
			string legacyPayload = "{\"schemaVersion\":7,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"hasEquipmentState\":false,\"hasCourseProgress\":false,\"courseProgress\":[],\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":1200}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(1200, loaded.Data.wallet.balanceCents);
			Assert.AreEqual(0, loaded.Data.bank.depositBalanceCents);
			Assert.AreEqual(0, loaded.Data.bank.minimumBalanceThisMonthCents);
		}

		[Test]
		public async Task LoadAsync_SchemaEightAddsUnpaidInterestMarker()
		{
			string legacyPayload = "{\"schemaVersion\":8,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"hasEquipmentState\":false,\"hasCourseProgress\":false,\"courseProgress\":[],\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":1200},\"bank\":{\"depositBalanceCents\":5000,\"minimumBalanceThisMonthCents\":3000}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(5000, loaded.Data.bank.depositBalanceCents);
			Assert.AreEqual(3000, loaded.Data.bank.minimumBalanceThisMonthCents);
			Assert.AreEqual(0, loaded.Data.bank.lastInterestMonth);
		}

		[Test]
		public async Task LoadAsync_SchemaNineAddsEmptyFinancialJournal()
		{
			SaveData legacyData = CreateSaveData(1500);
			string currentPayload = new UnityJsonSaveSerializer().Serialize(legacyData);
			string legacyPayload;

			using (JsonDocument document = JsonDocument.Parse(currentPayload))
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
							writer.WriteNumber("schemaVersion", 9);
						}
						else if (property.Name != "financialTransactions")
						{
							property.WriteTo(writer);
						}
					}

					writer.WriteEndObject();
					writer.Flush();
				}

				legacyPayload = System.Text.Encoding.UTF8.GetString(stream.ToArray());
			}

			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(1500, loaded.Data.wallet.balanceCents);
			Assert.IsEmpty(loaded.Data.financialTransactions);
		}

		[Test]
		public async Task LoadAsync_SchemaTenAddsEmptyTournamentCooldowns()
		{
			string legacyPayload = "{\"schemaVersion\":10,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"hasEquipmentState\":false,\"hasCourseProgress\":false,\"courseProgress\":[],\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0},\"bank\":{\"depositBalanceCents\":0,\"minimumBalanceThisMonthCents\":0,\"lastInterestMonth\":0},\"financialTransactions\":[]}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.IsEmpty(loaded.Data.tournamentCooldowns);
		}

		[Test]
		public async Task LoadAsync_SchemaElevenMigratesFinancialOperationIdsToTournamentLedger()
		{
			string legacyPayload = "{\"schemaVersion\":11,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":1,\"hasEquipmentState\":false,\"hasCourseProgress\":false,\"courseProgress\":[],\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":40,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":4000},\"bank\":{\"depositBalanceCents\":0,\"minimumBalanceThisMonthCents\":0,\"lastInterestMonth\":0},\"financialTransactions\":[{\"operationId\":\"legacy-tournament-id\",\"type\":0,\"sourceKey\":\"classic.tournament.1.name\",\"minute\":480,\"amountCents\":4000,\"walletDeltaCents\":4000,\"depositDeltaCents\":0}],\"tournamentCooldowns\":[{\"tournamentId\":\"classic.tournament.1\",\"lastWinMinute\":480}]}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			CollectionAssert.AreEqual(new[] { "legacy-tournament-id" }, loaded.Data.tournamentRewardOperationIds);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, loaded.Data.housing.activeHousingId);
			Assert.AreEqual(0, loaded.Data.housing.monthlyRentMinor);
			Assert.AreEqual(0, loaded.Data.housing.nextRentPaymentMinute);
		}

		[Test]
		public async Task LoadAsync_SchemaTwelveAddsBasicHousingState()
		{
			string legacyPayload = "{\"schemaVersion\":12,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"hasEquipmentState\":false,\"hasCourseProgress\":false,\"courseProgress\":[],\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0},\"bank\":{\"depositBalanceCents\":0,\"minimumBalanceThisMonthCents\":0,\"lastInterestMonth\":0},\"financialTransactions\":[],\"tournamentCooldowns\":[],\"tournamentRewardOperationIds\":[]}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, loaded.Data.housing.activeHousingId);
			Assert.AreEqual(0, loaded.Data.housing.monthlyRentMinor);
			Assert.AreEqual(0, loaded.Data.housing.nextRentPaymentMinute);
		}

		[Test]
		public async Task LoadAsync_SchemaThirteenAddsEmptyOwnedHousingList()
		{
			string legacyPayload = "{\"schemaVersion\":13,\"contentVersion\":1,\"gameSeed\":1,\"rngState\":1,\"pcRating\":10,\"currentRankId\":\"classic.rank.01\",\"completedCourseIds\":[],\"tournamentWins\":0,\"hasEquipmentState\":false,\"hasCourseProgress\":false,\"courseProgress\":[],\"equipment\":null,\"ownedSoftwareIds\":[],\"ownedCourseIds\":[],\"clock\":{\"totalMinutes\":480},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":80,\"satietyRemainder\":0,\"energy\":85},\"wallet\":{\"balanceCents\":0},\"bank\":{\"depositBalanceCents\":0,\"minimumBalanceThisMonthCents\":0,\"lastInterestMonth\":0},\"financialTransactions\":[],\"tournamentCooldowns\":[],\"tournamentRewardOperationIds\":[],\"housing\":{\"activeHousingId\":\"classic.housing.02\",\"monthlyRentMinor\":1000,\"nextRentPaymentMinute\":1500}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), legacyPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual("classic.housing.02", loaded.Data.housing.activeHousingId);
			Assert.AreEqual(1000, loaded.Data.housing.monthlyRentMinor);
			CollectionAssert.IsEmpty(loaded.Data.housing.ownedHousingIds);
		}

		[Test]
		public async Task LoadAsync_SchemaFifteenAddsEmptyBusinessOwnership()
		{
			string currentPayload = new UnityJsonSaveSerializer().Serialize(CreateSaveData(2300));
			string schemaFifteenPayload;

			using (JsonDocument document = JsonDocument.Parse(currentPayload))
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
							writer.WriteNumber("schemaVersion", 15);
						}
						else if (property.Name != "ownedBusinesses")
						{
							property.WriteTo(writer);
						}
					}

					writer.WriteEndObject();
					writer.Flush();
				}

				schemaFifteenPayload = Encoding.UTF8.GetString(stream.ToArray());
			}

			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), schemaFifteenPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.IsEmpty(loaded.Data.ownedBusinesses);
			Assert.AreEqual(2300, loaded.Data.wallet.balanceCents);
		}

		[Test]
		public async Task LoadAsync_SchemaSixteenAddsEmptyCorporationState()
		{
			string currentPayload = new UnityJsonSaveSerializer().Serialize(CreateSaveData(2300));
			string schemaSixteenPayload;

			using (JsonDocument document = JsonDocument.Parse(currentPayload))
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
							writer.WriteNumber("schemaVersion", 16);
						}
						else if (property.Name != "corporationCreated" && property.Name != "corporationCreatedAtMinute")
						{
							property.WriteTo(writer);
						}
					}

					writer.WriteEndObject();
					writer.Flush();
				}

				schemaSixteenPayload = Encoding.UTF8.GetString(stream.ToArray());
			}

			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(Path.Combine(_saveDirectory, "profile.json"), schemaSixteenPayload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.IsFalse(loaded.Data.corporationCreated);
			Assert.AreEqual(-1, loaded.Data.corporationCreatedAtMinute);
			Assert.AreEqual(2300, loaded.Data.wallet.balanceCents);
		}

		[Test]
		public async Task LoadAsync_WhenPrimaryIsCorrupt_ReturnsInvalidDataAndKeepsCopiesForExplicitRecovery()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string corruptPayload = "{";
			File.WriteAllText(primaryPath, corruptPayload);

			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.InvalidData, primary.Status);
			Assert.IsTrue(File.Exists(primaryPath));
			Assert.AreEqual(corruptPayload, File.ReadAllText(primaryPath));
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
			Assert.AreEqual(corruptPayload, File.ReadAllText(primaryPath));
		}

		[Test]
		public async Task SaveAsync_WhenPrimaryIsCorrupt_PreservesCorruptFileAndGoodBackup()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string backupPath = primaryPath + ".bak";
			string corruptPayload = "{";
			File.WriteAllText(primaryPath, corruptPayload);

			SaveResult<SaveData> primaryBeforeRecovery = await _port.LoadAsync();
			SaveResult<SaveData> backupBeforeRecovery = await _port.LoadBackupAsync();
			SaveResult<SaveData> restored = await _port.SaveAsync(backupBeforeRecovery.Data);
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();
			string[] files = Directory.GetFiles(_saveDirectory);
			string corruptFilePath = null;

			foreach (string filePath in files)
			{
				if (filePath != primaryPath && filePath != backupPath)
				{
					corruptFilePath = filePath;
				}
			}

			Assert.AreEqual(SaveStatus.InvalidData, primaryBeforeRecovery.Status);
			Assert.AreEqual(SaveStatus.Succeeded, backupBeforeRecovery.Status);
			Assert.AreEqual(SaveStatus.Succeeded, restored.Status);
			Assert.AreEqual(SaveStatus.Succeeded, primary.Status);
			Assert.AreEqual(1000, primary.Data.wallet.balanceCents);
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
			Assert.AreEqual(3, files.Length);
			Assert.IsNotNull(corruptFilePath);
			Assert.AreEqual(corruptPayload, File.ReadAllText(corruptFilePath));
		}

		[Test]
		public async Task SaveAsync_WhenCorruptPrimaryReplacementIsInvalid_KeepsOriginalFiles()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string corruptPayload = "{";
			File.WriteAllText(primaryPath, corruptPayload);
			await _port.LoadAsync();
			SaveData invalidData = CreateSaveData(3000);
			invalidData.character.energy = -1;

			SaveResult<SaveData> failed = await _port.SaveAsync(invalidData);
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();
			string[] files = Directory.GetFiles(_saveDirectory);

			Assert.AreEqual(SaveStatus.InvalidData, failed.Status);
			Assert.AreEqual(corruptPayload, File.ReadAllText(primaryPath));
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
			Assert.AreEqual(2, files.Length);
		}

		[Test]
		public async Task SaveAsync_WhenWriteFailsAfterDetectingCorruptPrimary_RestoresOriginalFiles()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string corruptPayload = "{";
			File.WriteAllText(primaryPath, corruptPayload);
			SaveResult<SaveData> primaryBeforeRecovery = await _port.LoadAsync();
			SaveResult<SaveData> backupBeforeRecovery = await _port.LoadBackupAsync();
			SetAfterTempWritten(_port, _ => throw new IOException("Injected interruption."));

			SaveResult<SaveData> failed = await _port.SaveAsync(backupBeforeRecovery.Data);

			SetAfterTempWritten(_port, null);
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();
			string[] files = Directory.GetFiles(_saveDirectory);

			Assert.AreEqual(SaveStatus.InvalidData, primaryBeforeRecovery.Status);
			Assert.AreEqual(SaveStatus.Succeeded, backupBeforeRecovery.Status);
			Assert.AreEqual(SaveStatus.Failed, failed.Status);
			Assert.AreEqual(SaveStatus.InvalidData, primary.Status);
			Assert.AreEqual(corruptPayload, File.ReadAllText(primaryPath));
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
			Assert.AreEqual(2, files.Length);
		}

		[Test]
		public async Task SaveAsync_WhenPrimaryIsMissing_DoesNotCreateCorruptArchive()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			File.Delete(primaryPath);

			SaveResult<SaveData> missingPrimary = await _port.LoadAsync();
			SaveResult<SaveData> backupBeforeSave = await _port.LoadBackupAsync();
			SaveResult<SaveData> saved = await _port.SaveAsync(backupBeforeSave.Data);
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();
			string[] files = Directory.GetFiles(_saveDirectory);

			Assert.AreEqual(SaveStatus.NotFound, missingPrimary.Status);
			Assert.AreEqual(SaveStatus.Succeeded, backupBeforeSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, primary.Status);
			Assert.AreEqual(1000, primary.Data.wallet.balanceCents);
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
			Assert.AreEqual(2, files.Length);
		}

		[Test]
		public async Task LoadAsync_WhenSchemaVersionIsUnsupported_ReturnsInvalidDataWithoutChangingPrimary()
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			SaveData unsupportedData = CreateSaveData(1000);
			unsupportedData.schemaVersion = SaveData.CurrentSchemaVersion + 1;
			string payload = new UnityJsonSaveSerializer().Serialize(unsupportedData);
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.InvalidData, primary.Status);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));
		}

		[Test]
		public async Task LoadAsync_WhenSchemaVersionIsMissing_ReturnsInvalidDataWithoutChangingPrimary()
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string payload = "{\"contentVersion\":1,\"clock\":{\"totalMinutes\":0},\"character\":{\"xp\":0,\"karma\":0,\"satiety\":0,\"satietyRemainder\":0,\"energy\":0},\"wallet\":{\"balanceCents\":0}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.InvalidData, primary.Status);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));
		}

		[Test]
		public async Task LoadAsync_WhenSchemaZero_MigratesMissingSatietyRemainderWithoutRewritingPrimary()
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string payload = "{\"schemaVersion\":0,\"contentVersion\":1,\"gameSeed\":42,\"rngState\":42,\"clock\":{\"totalMinutes\":120},\"character\":{\"xp\":5,\"karma\":0,\"satiety\":70,\"energy\":80},\"wallet\":{\"balanceCents\":1500}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> firstLoad = await _port.LoadAsync();
			SaveResult<SaveData> secondLoad = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, firstLoad.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, firstLoad.Data.schemaVersion);
			Assert.AreEqual(0, firstLoad.Data.character.satietyRemainder);
			Assert.AreEqual(StartingConfig.DefaultPcRating, firstLoad.Data.pcRating);
			Assert.AreEqual(70, firstLoad.Data.character.satiety);
			Assert.AreEqual(SaveStatus.Succeeded, secondLoad.Status);
			Assert.AreEqual(firstLoad.Data.schemaVersion, secondLoad.Data.schemaVersion);
			Assert.AreEqual(firstLoad.Data.character.satietyRemainder, secondLoad.Data.character.satietyRemainder);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));

			SaveResult<SaveData> saved = await _port.SaveAsync(firstLoad.Data);
			string currentPayload = File.ReadAllText(primaryPath);
			SaveResult<SaveData> currentLoad = await _port.LoadAsync();
			SaveResult<SaveData> backupLoad = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, currentLoad.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, currentLoad.Data.schemaVersion);
			Assert.AreEqual(currentPayload, File.ReadAllText(primaryPath));
			Assert.AreEqual(SaveStatus.Succeeded, backupLoad.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, backupLoad.Data.schemaVersion);
			Assert.AreEqual(0, backupLoad.Data.character.satietyRemainder);
		}

		[Test]
		public async Task LoadAsync_WhenSchemaOne_MigratesDefaultPcRatingWithoutRewritingPrimary()
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string payload = "{\"schemaVersion\":1,\"contentVersion\":1,\"gameSeed\":42,\"rngState\":42,\"clock\":{\"totalMinutes\":120},\"character\":{\"xp\":5,\"karma\":0,\"satiety\":70,\"satietyRemainder\":0,\"energy\":80},\"wallet\":{\"balanceCents\":1500}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual(StartingConfig.DefaultPcRating, loaded.Data.pcRating);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));
		}

		[Test]
		public async Task LoadAsync_WhenSchemaTwo_MigratesDefaultCareerProgressionWithoutRewritingPrimary()
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string payload = "{\"schemaVersion\":2,\"contentVersion\":1,\"gameSeed\":42,\"rngState\":42,\"pcRating\":25,\"clock\":{\"totalMinutes\":120},\"character\":{\"xp\":5,\"karma\":0,\"satiety\":70,\"satietyRemainder\":0,\"energy\":80},\"wallet\":{\"balanceCents\":1500}}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(SaveData.CurrentSchemaVersion, loaded.Data.schemaVersion);
			Assert.AreEqual("classic.rank.01", loaded.Data.currentRankId);
			CollectionAssert.IsEmpty(loaded.Data.completedCourseIds);
			Assert.AreEqual(0, loaded.Data.tournamentWins);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));
		}

		[Test]
		public async Task LoadAsync_WhenRequiredSectionsAreMissing_ReturnsInvalidDataWithoutChangingPrimary()
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			string payload = "{\"schemaVersion\":1,\"contentVersion\":1}";
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.InvalidData, primary.Status);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));
		}

		[TestCase("schemaVersion")]
		[TestCase("contentVersion")]
		[TestCase("totalMinutes")]
		[TestCase("xp")]
		[TestCase("karmaBelow")]
		[TestCase("karmaAbove")]
		[TestCase("satietyBelow")]
		[TestCase("satietyAbove")]
		[TestCase("satietyRemainderBelow")]
		[TestCase("satietyRemainderAbove")]
		[TestCase("energyBelow")]
		[TestCase("energyAbove")]
		[TestCase("balance")]
		[TestCase("bankDepositBelow")]
		[TestCase("bankMinimumBelow")]
		[TestCase("bankMinimumAboveDeposit")]
		[TestCase("bankLastInterestMonthBelow")]
		[TestCase("pcRatingBelow")]
		[TestCase("pcRatingAbove")]
		[TestCase("currentRankId")]
		[TestCase("duplicateCourseId")]
		[TestCase("tournamentWinsBelow")]
		[TestCase("tournamentCooldownInvalidId")]
		[TestCase("tournamentCooldownNegativeMinute")]
		[TestCase("tournamentCooldownAfterClock")]
		[TestCase("duplicateTournamentCooldown")]
		public async Task LoadAsync_WhenSaveFieldIsOutsideSupportedRange_ReturnsInvalidDataWithoutChangingPrimary(string fieldName)
		{
			string primaryPath = Path.Combine(_saveDirectory, "profile.json");
			SaveData invalidData = CreateSaveData(1000);

			switch (fieldName)
			{
				case "schemaVersion":
					invalidData.schemaVersion = -1;

					break;
				case "contentVersion":
					invalidData.contentVersion = 0;

					break;
				case "totalMinutes":
					invalidData.clock.totalMinutes = -1;

					break;
				case "xp":
					invalidData.character.xp = -1;

					break;
				case "karmaBelow":
					invalidData.character.karma = -101;

					break;
				case "karmaAbove":
					invalidData.character.karma = 101;

					break;
				case "satietyBelow":
					invalidData.character.satiety = -1;

					break;
				case "satietyAbove":
					invalidData.character.satiety = 101;

					break;
				case "satietyRemainderBelow":
					invalidData.character.satietyRemainder = -1;

					break;
				case "satietyRemainderAbove":
					invalidData.character.satietyRemainder = 60;

					break;
				case "energyBelow":
					invalidData.character.energy = -1;

					break;
				case "energyAbove":
					invalidData.character.energy = 101;

					break;
				case "balance":
					invalidData.wallet.balanceCents = -1;

					break;
				case "bankDepositBelow":
					invalidData.bank.depositBalanceCents = -1;

					break;
				case "bankMinimumBelow":
					invalidData.bank.minimumBalanceThisMonthCents = -1;

					break;
				case "bankMinimumAboveDeposit":
					invalidData.bank.depositBalanceCents = 100;
					invalidData.bank.minimumBalanceThisMonthCents = 101;

					break;
				case "bankLastInterestMonthBelow":
					invalidData.bank.lastInterestMonth = -1;

					break;
				case "pcRatingBelow":
					invalidData.pcRating = -1;

					break;
				case "pcRatingAbove":
					invalidData.pcRating = StartingConfig.MaximumPcRating + 1;

					break;
				case "currentRankId":
					invalidData.currentRankId = "Invalid.Rank";

					break;
				case "duplicateCourseId":
					invalidData.completedCourseIds = new[] { "classic.course.basics", "classic.course.basics" };

					break;
				case "tournamentWinsBelow":
					invalidData.tournamentWins = -1;

					break;
				case "tournamentCooldownInvalidId":
					invalidData.tournamentCooldowns = new[] { new SaveTournamentCooldownData { tournamentId = "Bad.ID", lastWinMinute = 10 } };

					break;
				case "tournamentCooldownNegativeMinute":
					invalidData.tournamentCooldowns = new[] { new SaveTournamentCooldownData { tournamentId = "classic.tournament.1", lastWinMinute = -1 } };

					break;
				case "tournamentCooldownAfterClock":
					invalidData.tournamentCooldowns = new[] { new SaveTournamentCooldownData { tournamentId = "classic.tournament.1", lastWinMinute = invalidData.clock.totalMinutes + 1 } };

					break;
				case "duplicateTournamentCooldown":
					invalidData.tournamentCooldowns = new[]
					{
						new SaveTournamentCooldownData { tournamentId = "classic.tournament.1", lastWinMinute = 10 },
						new SaveTournamentCooldownData { tournamentId = "classic.tournament.1", lastWinMinute = 20 }
					};

					break;
				default:
					Assert.Fail("Unexpected field name: " + fieldName);

					break;
			}

			string payload = new UnityJsonSaveSerializer().Serialize(invalidData);
			Directory.CreateDirectory(_saveDirectory);
			File.WriteAllText(primaryPath, payload);

			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.InvalidData, primary.Status);
			Assert.AreEqual(payload, File.ReadAllText(primaryPath));
		}

		[Test]
		public async Task LoadAsync_WhenDataIsAtSupportedBoundaries_ReturnsData()
		{
			SaveData expected = CreateBoundarySaveData();
			SaveResult<SaveData> saved = await _port.SaveAsync(expected);
			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, primary.Status);
			Assert.AreEqual(long.MinValue, primary.Data.gameSeed);
			Assert.AreEqual(0UL, primary.Data.rngState);
			Assert.AreEqual(0, primary.Data.clock.totalMinutes);
			Assert.AreEqual(0, primary.Data.character.xp);
			Assert.AreEqual(-100, primary.Data.character.karma);
			Assert.AreEqual(0, primary.Data.character.satiety);
			Assert.AreEqual(59, primary.Data.character.satietyRemainder);
			Assert.AreEqual(100, primary.Data.character.energy);
			Assert.AreEqual(0, primary.Data.pcRating);
			Assert.AreEqual(0, primary.Data.wallet.balanceCents);
		}

		[Test]
		public async Task LoadAsync_WhenDataIsAtUpperSupportedBoundaries_ReturnsData()
		{
			SaveData expected = CreateUpperBoundarySaveData();
			SaveResult<SaveData> saved = await _port.SaveAsync(expected);
			SaveResult<SaveData> primary = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, primary.Status);
			Assert.AreEqual(long.MaxValue, primary.Data.gameSeed);
			Assert.AreEqual(ulong.MaxValue, primary.Data.rngState);
			Assert.AreEqual(long.MaxValue, primary.Data.clock.totalMinutes);
			Assert.AreEqual(long.MaxValue, primary.Data.character.xp);
			Assert.AreEqual(100, primary.Data.character.karma);
			Assert.AreEqual(100, primary.Data.character.satiety);
			Assert.AreEqual(0, primary.Data.character.satietyRemainder);
			Assert.AreEqual(0, primary.Data.character.energy);
			Assert.AreEqual(StartingConfig.MaximumPcRating, primary.Data.pcRating);
			Assert.AreEqual(long.MaxValue, primary.Data.wallet.balanceCents);
		}

		[Test]
		public async Task LoadBackupAsync_WhenBackupHasUnsupportedSchema_ReturnsInvalidDataAndPreservesBackup()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));
			string backupPath = Path.Combine(_saveDirectory, "profile.json.bak");
			SaveData unsupportedData = CreateSaveData(3000);
			unsupportedData.schemaVersion = SaveData.CurrentSchemaVersion + 1;
			string payload = new UnityJsonSaveSerializer().Serialize(unsupportedData);
			File.WriteAllText(backupPath, payload);

			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.InvalidData, backup.Status);
			Assert.AreEqual(payload, File.ReadAllText(backupPath));
		}

		[Test]
		public async Task DeleteAsync_WhenPrimaryAndBackupExist_RemovesBothCopies()
		{
			await _port.SaveAsync(CreateSaveData(1000));
			await _port.SaveAsync(CreateSaveData(2000));

			SaveResult<SaveData> deleted = await _port.DeleteAsync();
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Succeeded, deleted.Status);
			Assert.AreEqual(SaveStatus.NotFound, primary.Status);
			Assert.AreEqual(SaveStatus.NotFound, backup.Status);
		}
	}
}