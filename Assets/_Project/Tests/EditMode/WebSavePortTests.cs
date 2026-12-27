using System;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;
using RD.Save;

namespace CareerXP.Tests
{
	public sealed class WebSavePortTests
	{
		private MemoryWebSaveStorage _storage;
		private WebSavePort _port;

		[SetUp]
		public void SetUp()
		{
			_storage = new MemoryWebSaveStorage();
			_port = new WebSavePort(_storage);
		}

		[Test]
		public void Constructor_WithValidDependencies_CreatesPort()
		{
			WebSavePort port = new WebSavePort(_storage, new UnityJsonSaveSerializer());

			Assert.IsNotNull(port);
		}

		[Test]
		public void Constructor_WhenStorageIsNull_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new WebSavePort(null, new UnityJsonSaveSerializer()));

			Assert.AreEqual("storage", exception.ParamName);
		}

		[Test]
		public void Constructor_WhenSerializerIsNull_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => new WebSavePort(_storage, null));

			Assert.AreEqual("serializer", exception.ParamName);
		}

		[Test]
		public async Task SaveAsync_ThenLoadAndLoadBackupAsync_RestoresBothSlots()
		{
			SaveResult<SaveData> firstSave = await _port.SaveAsync(CreateSaveData(1200));
			SaveResult<SaveData> secondSave = await _port.SaveAsync(CreateSaveData(3400));

			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Succeeded, firstSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, secondSave.Status);
			Assert.AreEqual(SaveStatus.Succeeded, primary.Status);
			Assert.AreEqual(3400, primary.Data.wallet.balanceCents);
			Assert.AreEqual(SaveStatus.Succeeded, backup.Status);
			Assert.AreEqual(1200, backup.Data.wallet.balanceCents);
		}

		[Test]
		public async Task SaveAsync_WhenStorageQuotaIsExceeded_PreservesPreviousEnvelope()
		{
			await _port.SaveAsync(CreateSaveData(1200));
			string previousEnvelope = _storage.Value;
			_storage.WriteStatus = SaveStatus.QuotaExceeded;

			SaveResult<SaveData> saved = await _port.SaveAsync(CreateSaveData(3400));
			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.QuotaExceeded, saved.Status);
			Assert.AreEqual(previousEnvelope, _storage.Value);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(1200, loaded.Data.wallet.balanceCents);
		}

		[Test]
		public async Task LoadAsync_WhenEnvelopeIsCorrupt_DoesNotOverwriteIt()
		{
			_storage.Value = "{invalid";

			SaveResult<SaveData> loaded = await _port.LoadAsync();
			SaveResult<SaveData> saved = await _port.SaveAsync(CreateSaveData(3400));

			Assert.AreEqual(SaveStatus.InvalidData, loaded.Status);
			Assert.AreEqual(SaveStatus.InvalidData, saved.Status);
			Assert.AreEqual("{invalid", _storage.Value);
		}

		[Test]
		public async Task LoadBackupAsync_WhenNoBackupExists_ReturnsNotFound()
		{
			await _port.SaveAsync(CreateSaveData(1200));

			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.NotFound, backup.Status);
		}

		[Test]
		public async Task DeleteAsync_RemovesEnvelopeAndBothSlots()
		{
			await _port.SaveAsync(CreateSaveData(1200));
			await _port.SaveAsync(CreateSaveData(3400));

			SaveResult<SaveData> deleted = await _port.DeleteAsync();
			SaveResult<SaveData> primary = await _port.LoadAsync();
			SaveResult<SaveData> backup = await _port.LoadBackupAsync();

			Assert.AreEqual(SaveStatus.Succeeded, deleted.Status);
			Assert.AreEqual(SaveStatus.NotFound, primary.Status);
			Assert.AreEqual(SaveStatus.NotFound, backup.Status);
		}

		[Test]
		public async Task SaveAsync_WhenDataIsInvalid_DoesNotWrite()
		{
			SaveData invalidData = CreateSaveData(1200);
			invalidData.character = null;

			SaveResult<SaveData> saved = await _port.SaveAsync(invalidData);

			Assert.AreEqual(SaveStatus.InvalidData, saved.Status);
			Assert.IsNull(_storage.Value);
		}

		[Test]
		public async Task SaveAsync_WithBoundaryValues_RoundTrips()
		{
			SaveData boundaryData = new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = int.MaxValue,
				gameSeed = long.MinValue,
				rngState = ulong.MaxValue,
				clock = new SaveClockData { totalMinutes = long.MaxValue },
				character = new SaveCharacterData
				{
					xp = long.MaxValue,
					karma = 100,
					satiety = 100,
					satietyRemainder = 59,
					energy = 0
				},
				wallet = new SaveWalletData { balanceCents = long.MaxValue }
			};
			await _port.SaveAsync(boundaryData);

			SaveResult<SaveData> loaded = await _port.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(ulong.MaxValue, loaded.Data.rngState);
			Assert.AreEqual(long.MaxValue, loaded.Data.wallet.balanceCents);
			Assert.AreEqual(59, loaded.Data.character.satietyRemainder);
		}

		private static SaveData CreateSaveData(long balanceCents)
		{
			return new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = 2,
				gameSeed = 123456,
				rngState = 987654,
				clock = new SaveClockData { totalMinutes = 1430 },
				character = new SaveCharacterData
				{
					xp = 22,
					karma = -3,
					satiety = 80,
					satietyRemainder = 17,
					energy = 65
				},
				wallet = new SaveWalletData { balanceCents = balanceCents }
			};
		}

		private sealed class MemoryWebSaveStorage : IWebSaveStorage
		{
			public string Value { get; set; }

			public SaveStatus ReadStatus { get; set; } = SaveStatus.Succeeded;

			public SaveStatus WriteStatus { get; set; } = SaveStatus.Succeeded;

			public SaveStatus DeleteStatus { get; set; } = SaveStatus.Succeeded;

			public SaveStatus Read(out string payload)
			{
				payload = Value;

				if (ReadStatus != SaveStatus.Succeeded)
				{
					return ReadStatus;
				}

				return Value == null ? SaveStatus.NotFound : SaveStatus.Succeeded;
			}

			public SaveStatus Write(string payload)
			{
				if (WriteStatus == SaveStatus.Succeeded)
				{
					Value = payload;
				}

				return WriteStatus;
			}

			public SaveStatus Delete()
			{
				if (DeleteStatus == SaveStatus.Succeeded)
				{
					Value = null;
				}

				return DeleteStatus;
			}
		}
	}
}