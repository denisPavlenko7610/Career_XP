using System.Threading;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SavePortTests
	{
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
				wallet = new SaveWalletData { balanceCents = balanceCents }
			};
		}

		private static SaveData CreateBoundarySaveData()
		{
			return new SaveData
			{
				schemaVersion = SaveData.CurrentSchemaVersion,
				contentVersion = int.MaxValue,
				gameSeed = long.MinValue,
				rngState = ulong.MaxValue,
				clock = new SaveClockData { totalMinutes = long.MaxValue },
				character = new SaveCharacterData
				{
					xp = long.MaxValue,
					karma = -100,
					satiety = 1,
					satietyRemainder = 59,
					energy = 100
				},
				wallet = new SaveWalletData { balanceCents = long.MaxValue }
			};
		}

		private static void AssertEquivalent(SaveData expected, SaveData actual)
		{
			Assert.IsNotNull(actual);
			Assert.AreEqual(expected.schemaVersion, actual.schemaVersion);
			Assert.AreEqual(expected.contentVersion, actual.contentVersion);
			Assert.AreEqual(expected.gameSeed, actual.gameSeed);
			Assert.AreEqual(expected.rngState, actual.rngState);
			Assert.AreEqual(expected.currentRankId, actual.currentRankId);
			CollectionAssert.AreEqual(expected.completedCourseIds, actual.completedCourseIds);
			Assert.AreEqual(expected.tournamentWins, actual.tournamentWins);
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
		}

		[Test]
		public void SaveAsync_WhenSaved_StoresDetachedCopies()
		{
			InMemorySavePort port = new InMemorySavePort();
			SaveData expected = CreateSaveData(15432);

			SaveResult<SaveData> save = port.SaveAsync(expected).GetAwaiter().GetResult();
			expected.wallet.balanceCents = 1;
			expected.completedCourseIds[0] = "classic.course.changed";
			SaveResult<SaveData> firstLoad = port.LoadAsync().GetAwaiter().GetResult();

			Assert.IsTrue(save.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, firstLoad.Status);
			Assert.AreEqual(15432, firstLoad.Data.wallet.balanceCents);
			Assert.AreEqual("classic.rank.03", firstLoad.Data.currentRankId);
			Assert.AreEqual("classic.course.basics", firstLoad.Data.completedCourseIds[0]);
			Assert.AreEqual(2, firstLoad.Data.tournamentWins);
			firstLoad.Data.character.satiety = 0;
			firstLoad.Data.completedCourseIds[0] = "classic.course.changed";
			SaveResult<SaveData> secondLoad = port.LoadAsync().GetAwaiter().GetResult();

			Assert.AreEqual(61, secondLoad.Data.character.satiety);
			Assert.AreEqual(37, secondLoad.Data.character.satietyRemainder);
			Assert.AreEqual("classic.course.basics", secondLoad.Data.completedCourseIds[0]);
		}

		[Test]
		public void SaveAsync_WhenPrimaryExists_RotatesPriorSnapshotIntoBackup()
		{
			InMemorySavePort port = new InMemorySavePort();
			SaveData first = CreateSaveData(1000);
			SaveData second = CreateSaveData(2000);

			port.SaveAsync(first).GetAwaiter().GetResult();
			SaveResult<SaveData> save = port.SaveAsync(second).GetAwaiter().GetResult();
			SaveResult<SaveData> primary = port.LoadAsync().GetAwaiter().GetResult();
			SaveResult<SaveData> backup = port.LoadBackupAsync().GetAwaiter().GetResult();

			Assert.IsTrue(save.Succeeded);
			Assert.AreEqual(2000, primary.Data.wallet.balanceCents);
			Assert.AreEqual(1000, backup.Data.wallet.balanceCents);
		}

		[Test]
		public void LoadAsync_WhenNoSaveExists_ReturnsNotFound()
		{
			InMemorySavePort port = new InMemorySavePort();

			SaveResult<SaveData> primary = port.LoadAsync().GetAwaiter().GetResult();
			SaveResult<SaveData> backup = port.LoadBackupAsync().GetAwaiter().GetResult();

			Assert.AreEqual(SaveStatus.NotFound, primary.Status);
			Assert.IsNull(primary.Data);
			Assert.AreEqual(SaveStatus.NotFound, backup.Status);
		}

		[Test]
		public void DeleteAsync_WhenDataExists_RemovesPrimaryAndBackup()
		{
			InMemorySavePort port = new InMemorySavePort();
			port.SaveAsync(CreateSaveData(1000)).GetAwaiter().GetResult();
			port.SaveAsync(CreateSaveData(2000)).GetAwaiter().GetResult();

			SaveResult<SaveData> deleted = port.DeleteAsync().GetAwaiter().GetResult();
			SaveResult<SaveData> primary = port.LoadAsync().GetAwaiter().GetResult();
			SaveResult<SaveData> backup = port.LoadBackupAsync().GetAwaiter().GetResult();
			SaveResult<SaveData> deletedAgain = port.DeleteAsync().GetAwaiter().GetResult();

			Assert.IsTrue(deleted.Succeeded);
			Assert.AreEqual(SaveStatus.NotFound, primary.Status);
			Assert.AreEqual(SaveStatus.NotFound, backup.Status);
			Assert.IsTrue(deletedAgain.Succeeded);
		}

		[Test]
		public void SaveAsync_WhenDataIsNull_ReturnsInvalidDataWithoutChangingStoredData()
		{
			InMemorySavePort port = new InMemorySavePort();
			port.SaveAsync(CreateSaveData(1000)).GetAwaiter().GetResult();

			SaveResult<SaveData> invalid = port.SaveAsync(null).GetAwaiter().GetResult();
			SaveResult<SaveData> current = port.LoadAsync().GetAwaiter().GetResult();

			Assert.AreEqual(SaveStatus.InvalidData, invalid.Status);
			Assert.AreEqual(1000, current.Data.wallet.balanceCents);
		}

		[Test]
		public void SaveAsync_WhenValuesAreAtNumericBoundaries_RoundTripsEveryField()
		{
			InMemorySavePort port = new InMemorySavePort();
			SaveData expected = CreateBoundarySaveData();

			SaveResult<SaveData> save = port.SaveAsync(expected).GetAwaiter().GetResult();
			SaveResult<SaveData> loaded = port.LoadAsync().GetAwaiter().GetResult();

			Assert.IsTrue(save.Succeeded);
			AssertEquivalent(expected, loaded.Data);
		}

		[Test]
		public void SaveAsync_WhenCancelled_LeavesStoredDataUnchanged()
		{
			InMemorySavePort port = new InMemorySavePort();
			port.SaveAsync(CreateSaveData(1000)).GetAwaiter().GetResult();
			CancellationTokenSource cancellation = new CancellationTokenSource();
			cancellation.Cancel();

			Task<SaveResult<SaveData>> cancelledSave = port.SaveAsync(CreateSaveData(2000), cancellation.Token);
			SaveResult<SaveData> current = port.LoadAsync().GetAwaiter().GetResult();

			Assert.IsTrue(cancelledSave.IsCanceled);
			Assert.AreEqual(1000, current.Data.wallet.balanceCents);
		}
	}
}