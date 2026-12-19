using System.Collections.Generic;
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
				else if (version == 2)
				{
					payload = MigrateTwoToThree(payload);
				}
				else if (version == 3)
				{
					payload = MigrateThreeToFour(payload);
				}
				else if (version == 4)
				{
					payload = MigrateFourToFive(payload);
				}
				else if (version == 5)
				{
					payload = MigrateFiveToSix(payload);
				}
				else if (version == 6)
				{
					payload = MigrateSixToSeven(payload);
				}
				else if (version == 7)
				{
					payload = MigrateSevenToEight(payload);
				}
				else if (version == 8)
				{
					payload = MigrateEightToNine(payload);
				}
				else if (version == 9)
				{
					payload = MigrateNineToTen(payload);
				}
				else if (version == 10)
				{
					payload = MigrateTenToEleven(payload);
				}
				else if (version == 11)
				{
					payload = MigrateElevenToTwelve(payload);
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

		private static string MigrateTwoToThree(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasCurrentRankId = false;
					bool hasCompletedCourseIds = false;
					bool hasTournamentWins = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 3);
							}
							else
							{
								property.WriteTo(writer);

								hasCurrentRankId |= property.Name == "currentRankId";
								hasCompletedCourseIds |= property.Name == "completedCourseIds";
								hasTournamentWins |= property.Name == "tournamentWins";
							}
						}

						if (!hasCurrentRankId)
						{
							writer.WriteString("currentRankId", "classic.rank.01");
						}

						if (!hasCompletedCourseIds)
						{
							writer.WriteStartArray("completedCourseIds");
							writer.WriteEndArray();
						}

						if (!hasTournamentWins)
						{
							writer.WriteNumber("tournamentWins", 0);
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

		private static string MigrateThreeToFour(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasEquipment = false;
					bool hasEquipmentState = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 4);
							}
							else
							{
								property.WriteTo(writer);
								hasEquipment |= property.Name == "equipment";
								hasEquipmentState |= property.Name == "hasEquipmentState";
							}
						}

						if (!hasEquipment)
						{
							writer.WriteNull("equipment");
						}

						if (!hasEquipmentState)
						{
							writer.WriteBoolean("hasEquipmentState", false);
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

		private static string MigrateFourToFive(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasOwnedSoftwareIds = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 5);
							}
							else
							{
								property.WriteTo(writer);
								hasOwnedSoftwareIds |= property.Name == "ownedSoftwareIds";
							}
						}

						if (!hasOwnedSoftwareIds)
						{
							writer.WriteStartArray("ownedSoftwareIds");
							writer.WriteEndArray();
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

		private static string MigrateFiveToSix(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasOwnedCourseIds = false;
					bool hasCompletedCourseIds = false;
					JsonElement completedCourseIds = default;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 6);
							}
							else
							{
								property.WriteTo(writer);
								hasOwnedCourseIds |= property.Name == "ownedCourseIds";

								if (property.Name == "completedCourseIds")
								{
									hasCompletedCourseIds = true;
									completedCourseIds = property.Value;
								}
							}
						}

						if (!hasOwnedCourseIds)
						{
							if (hasCompletedCourseIds)
							{
								writer.WritePropertyName("ownedCourseIds");
								completedCourseIds.WriteTo(writer);
							}
							else
							{
								writer.WriteStartArray("ownedCourseIds");
								writer.WriteEndArray();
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

		private static string MigrateSixToSeven(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasCourseProgress = false;
					bool hasCourseProgressFlag = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 7);
							}
							else
							{
								property.WriteTo(writer);
								hasCourseProgress |= property.Name == "courseProgress";
								hasCourseProgressFlag |= property.Name == "hasCourseProgress";
							}
						}

						if (!hasCourseProgress)
						{
							writer.WriteStartArray("courseProgress");
							writer.WriteEndArray();
						}

						if (!hasCourseProgressFlag)
						{
							writer.WriteBoolean("hasCourseProgress", false);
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

		private static string MigrateSevenToEight(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasBank = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 8);
							}
							else
							{
								property.WriteTo(writer);
								hasBank |= property.Name == "bank";
							}
						}

						if (!hasBank)
						{
							writer.WriteStartObject("bank");
							writer.WriteNumber("depositBalanceCents", 0);
							writer.WriteNumber("minimumBalanceThisMonthCents", 0);
							writer.WriteEndObject();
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

		private static string MigrateEightToNine(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasBank = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 9);
							}
							else if (property.Name == "bank")
							{
								hasBank = true;

								if (property.Value.ValueKind == JsonValueKind.Object)
								{
									bool hasLastInterestMonth = false;

									writer.WriteStartObject("bank");

									foreach (JsonProperty bankProperty in property.Value.EnumerateObject())
									{
										bankProperty.WriteTo(writer);
										hasLastInterestMonth |= bankProperty.Name == "lastInterestMonth";
									}

									if (!hasLastInterestMonth)
									{
										writer.WriteNumber("lastInterestMonth", 0);
									}

									writer.WriteEndObject();
								}
								else
								{
									property.WriteTo(writer);
								}
							}
							else
							{
								property.WriteTo(writer);
							}
						}

						if (!hasBank)
						{
							writer.WriteStartObject("bank");
							writer.WriteNumber("depositBalanceCents", 0);
							writer.WriteNumber("minimumBalanceThisMonthCents", 0);
							writer.WriteNumber("lastInterestMonth", 0);
							writer.WriteEndObject();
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

		private static string MigrateNineToTen(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasFinancialTransactions = false;

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 10);
							}
							else
							{
								property.WriteTo(writer);
								hasFinancialTransactions |= property.Name == "financialTransactions";
							}
						}

						if (!hasFinancialTransactions)
						{
							writer.WriteStartArray("financialTransactions");
							writer.WriteEndArray();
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

		private static string MigrateTenToEleven(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);
					bool hasTournamentCooldowns = false;

					using (writer)
					{
						writer.WriteStartObject();
						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 11);
							}
							else
							{
								property.WriteTo(writer);
								hasTournamentCooldowns |= property.Name == "tournamentCooldowns";
							}
						}

						if (!hasTournamentCooldowns)
						{
							writer.WriteStartArray("tournamentCooldowns");
							writer.WriteEndArray();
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

		private static string MigrateElevenToTwelve(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					List<string> operationIds = new List<string>();
					bool hasTournamentRewardOperationIds = false;
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 12);
							}
							else
							{
								property.WriteTo(writer);
								hasTournamentRewardOperationIds |= property.Name == "tournamentRewardOperationIds";

								if (property.Name == "financialTransactions" && property.Value.ValueKind == JsonValueKind.Array)
								{
									foreach (JsonElement transaction in property.Value.EnumerateArray())
									{
										if (transaction.ValueKind != JsonValueKind.Object
											|| !transaction.TryGetProperty("operationId", out JsonElement operationIdElement)
											|| operationIdElement.ValueKind != JsonValueKind.String
											|| string.IsNullOrWhiteSpace(operationIdElement.GetString()))
										{
											throw new InvalidSaveDataException("A legacy financial transaction has an invalid operation id.");
										}

										operationIds.Add(operationIdElement.GetString());
									}
								}
							}
						}

						if (!hasTournamentRewardOperationIds)
						{
							writer.WriteStartArray("tournamentRewardOperationIds");

							foreach (string operationId in operationIds)
							{
								writer.WriteStringValue(operationId);
							}

							writer.WriteEndArray();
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