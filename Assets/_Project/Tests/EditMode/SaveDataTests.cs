using System;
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
				clock = new SaveClockData { totalMinutes = 2305 },
				character = new SaveCharacterData
				{
					xp = 9876,
					karma = -27,
					satiety = 61,
					satietyRemainder = 37,
					energy = 84
				},
				wallet = new SaveWalletData { balanceCents = 15432 }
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

			string payload = _serializer.Serialize(expected);
			SaveData actual = _serializer.Deserialize<SaveData>(payload);

			AssertEquivalent(expected, actual);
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
	}
}