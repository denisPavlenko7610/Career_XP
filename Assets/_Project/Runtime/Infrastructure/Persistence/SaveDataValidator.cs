using System;
using System.Text.Json;
using CareerXP;
using RD.Save;

namespace CareerXP.Infrastructure.Persistence
{
	internal static class SaveDataValidator
	{
		public static void ValidatePayload(string payload)
		{
			if (string.IsNullOrWhiteSpace(payload))
			{
				throw new InvalidSaveDataException("Save JSON is empty.");
			}

			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				{
					JsonElement root = document.RootElement;

					if (root.ValueKind != JsonValueKind.Object)
					{
						throw new InvalidSaveDataException("Save JSON root must be an object.");
					}

					ReadInt32(root, "schemaVersion");
					ReadInt32(root, "contentVersion");
					ReadInt64(root, "gameSeed");
					ReadUInt64(root, "rngState");
					ReadInt32(root, "pcRating");

					JsonElement clock = ReadObject(root, "clock");
					ReadInt64(clock, "totalMinutes");

					JsonElement character = ReadObject(root, "character");
					ReadInt64(character, "xp");
					ReadInt32(character, "karma");
					ReadInt32(character, "satiety");
					ReadInt32(character, "satietyRemainder");
					ReadInt32(character, "energy");

					JsonElement wallet = ReadObject(root, "wallet");
					ReadInt64(wallet, "balanceCents");
				}
			}
			catch (JsonException exception)
			{
				throw new InvalidSaveDataException("Save JSON is malformed.", exception);
			}
		}

		public static void Validate(SaveData data)
		{
			if (data == null)
			{
				throw new InvalidSaveDataException("Save data is missing.");
			}

			if (data.schemaVersion != SaveData.CurrentSchemaVersion)
			{
				throw new InvalidSaveDataException("The save schema version is unsupported.");
			}

			if (data.contentVersion <= 0)
			{
				throw new InvalidSaveDataException("The content version must be positive.");
			}

			if (data.pcRating < 0 || data.pcRating > StartingConfig.MaximumPcRating)
			{
				throw new InvalidSaveDataException("PC rating is outside the supported range.");
			}

			if (data.clock == null)
			{
				throw new InvalidSaveDataException("The save clock is missing.");
			}

			if (data.clock.totalMinutes < 0)
			{
				throw new InvalidSaveDataException("The total game time cannot be negative.");
			}

			if (data.character == null)
			{
				throw new InvalidSaveDataException("The character data is missing.");
			}

			if (data.character.xp < 0)
			{
				throw new InvalidSaveDataException("Character experience cannot be negative.");
			}

			if (data.character.karma < StartingConfig.MinimumKarma
				|| data.character.karma > StartingConfig.MaximumKarma)
			{
				throw new InvalidSaveDataException("Character karma is outside the supported range.");
			}

			if (data.character.satiety < 0 || data.character.satiety > StartingConfig.MaximumNeed)
			{
				throw new InvalidSaveDataException("Character satiety is outside the supported range.");
			}

			if (data.character.satietyRemainder < 0
				|| data.character.satietyRemainder >= CharacterState.RemainderUnitsPerPoint)
			{
				throw new InvalidSaveDataException("Character satiety remainder is outside the supported range.");
			}

			if (data.character.energy < 0 || data.character.energy > StartingConfig.MaximumNeed)
			{
				throw new InvalidSaveDataException("Character energy is outside the supported range.");
			}

			if (data.wallet == null)
			{
				throw new InvalidSaveDataException("The wallet data is missing.");
			}

			if (data.wallet.balanceCents < 0)
			{
				throw new InvalidSaveDataException("The wallet balance cannot be negative.");
			}
		}

		private static JsonElement ReadObject(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
			{
				throw new InvalidSaveDataException("Save JSON section '" + name + "' is missing or invalid.");
			}

			return value;
		}

		private static int ReadInt32(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value) || !value.TryGetInt32(out int parsedValue))
			{
				throw new InvalidSaveDataException("Save JSON integer '" + name + "' is missing or invalid.");
			}

			return parsedValue;
		}

		private static long ReadInt64(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value) || !value.TryGetInt64(out long parsedValue))
			{
				throw new InvalidSaveDataException("Save JSON integer '" + name + "' is missing or invalid.");
			}

			return parsedValue;
		}

		private static ulong ReadUInt64(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value) || !value.TryGetUInt64(out ulong parsedValue))
			{
				throw new InvalidSaveDataException("Save JSON integer '" + name + "' is missing or invalid.");
			}

			return parsedValue;
		}
	}
}