using System.Threading.Tasks;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameSessionSavePortAdapterTests
	{
		[Test]
		public async Task SaveAndLoadAsync_RoundTripsSessionState()
		{
			InMemorySavePort savePort = new InMemorySavePort();
			GameSessionSavePortAdapter adapter = new GameSessionSavePortAdapter(savePort);
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(9876), 234, -5, 65, 12, 72);
			GameSessionSaveData expected = new GameSessionSaveData(2, -123, character, 98765, 456789UL, 25);

			SaveResult<GameSessionSaveData> saved = await adapter.SaveAsync(expected);
			SaveResult<SaveData> stored = await savePort.LoadAsync();
			SaveResult<GameSessionSaveData> loaded = await adapter.LoadAsync();

			Assert.AreEqual(SaveStatus.Succeeded, saved.Status);
			Assert.AreEqual(SaveStatus.Succeeded, stored.Status);
			Assert.AreEqual(25, stored.Data.pcRating);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.AreEqual(expected.ContentVersion, loaded.Data.ContentVersion);
			Assert.AreEqual(expected.GameSeed, loaded.Data.GameSeed);
			Assert.AreEqual(expected.TotalMinutes, loaded.Data.TotalMinutes);
			Assert.AreEqual(expected.RandomState, loaded.Data.RandomState);
			Assert.AreEqual(expected.PcRating, loaded.Data.PcRating);
			Assert.AreEqual(expected.Character.Money, loaded.Data.Character.Money);
			Assert.AreEqual(expected.Character.Xp, loaded.Data.Character.Xp);
			Assert.AreEqual(expected.Character.SatietyRemainder, loaded.Data.Character.SatietyRemainder);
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