using System.IO;
using System.Text;
using System.Text.Json;
using CareerXP;
using RD.Save;

namespace CareerXP.Infrastructure.Persistence
{
	internal static class SaveDataMigrator
	{
		public static string Migrate(string payload)
		{
			int version = ReadSchemaVersion(payload);

			if (version > SaveData.CurrentSchemaVersion)
			{
				throw new InvalidSaveDataException("The save schema version is newer than this game supports.");
			}

			while (version < SaveData.CurrentSchemaVersion)
			{
				if (version == 0)
				{
					payload = MigrateZeroToOne(payload);
				}
				else if (version == 1)
				{
					payload = MigrateOneToTwo(payload);
				}
				else
				{
					throw new InvalidSaveDataException("The save schema version has no migration path.");
				}

				int migratedVersion = ReadSchemaVersion(payload);

				if (migratedVersion != version + 1)
				{
					throw new InvalidSaveDataException("A save migration did not advance exactly one schema version.");
				}

				version = migratedVersion;
			}

			return payload;
		}

		private static string MigrateOneToTwo(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasPcRating = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 2);
							}
							else if (property.Name == "pcRating")
							{
								property.WriteTo(writer);
								hasPcRating = true;
							}
							else
							{
								property.WriteTo(writer);
							}
						}

						if (!hasPcRating)
						{
							writer.WriteNumber("pcRating", StartingConfig.DefaultPcRating);
						}

						writer.WriteEndObject();
						writer.Flush();
					}

					return Encoding.UTF8.GetString(stream.ToArray());
				}
			}
			catch (JsonException exception)
			{
				throw new InvalidSaveDataException("Save JSON is malformed.", exception);
			}
		}

		private static int ReadSchemaVersion(string payload)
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

					if (root.ValueKind != JsonValueKind.Object
						|| !root.TryGetProperty("schemaVersion", out JsonElement schemaVersion)
						|| !schemaVersion.TryGetInt32(out int version))
					{
						throw new InvalidSaveDataException("Save JSON schema version is missing or invalid.");
					}

					return version;
				}
			}
			catch (JsonException exception)
			{
				throw new InvalidSaveDataException("Save JSON is malformed.", exception);
			}
		}

		private static string MigrateZeroToOne(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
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
								writer.WriteNumber("schemaVersion", 1);
							}
							else if (property.Name == "character")
							{
								WriteCharacterWithSatietyRemainder(writer, property.Value);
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
			catch (JsonException exception)
			{
				throw new InvalidSaveDataException("Save JSON is malformed.", exception);
			}
		}

		private static void WriteCharacterWithSatietyRemainder(Utf8JsonWriter writer, JsonElement character)
		{
			if (character.ValueKind != JsonValueKind.Object)
			{
				throw new InvalidSaveDataException("Save JSON character section is missing or invalid.");
			}

			bool hasSatietyRemainder = character.TryGetProperty("satietyRemainder", out _);
			writer.WritePropertyName("character");
			writer.WriteStartObject();

			foreach (JsonProperty property in character.EnumerateObject())
			{
				property.WriteTo(writer);
			}

			if (!hasSatietyRemainder)
			{
				writer.WriteNumber("satietyRemainder", 0);
			}

			writer.WriteEndObject();
		}
	}
}