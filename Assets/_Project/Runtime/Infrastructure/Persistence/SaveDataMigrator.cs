using System;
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
				else if (version == 12)
				{
					payload = MigrateTwelveToThirteen(payload);
				}
				else if (version == 13)
				{
					payload = MigrateThirteenToFourteen(payload);
				}
				else if (version == 14)
				{
					payload = MigrateFourteenToFifteen(payload);
				}
				else if (version == 15)
				{
					payload = MigrateFifteenToSixteen(payload);
				}
				else if (version == 16)
				{
					payload = MigrateSixteenToSeventeen(payload);
				}
				else if (version == 17)
				{
					payload = MigrateSeventeenToEighteen(payload);
				}
				else if (version == 18)
				{
					payload = MigrateEighteenToNineteen(payload);
				}
				else if (version == 19)
				{
					payload = MigrateNineteenToTwenty(payload);
				}
				else if (version == 20)
				{
					payload = MigrateTwentyToTwentyOne(payload);
				}
				else if (version == 21)
				{
					payload = MigrateTwentyOneToTwentyTwo(payload);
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

		private static string MigrateTwelveToThirteen(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					bool hasHousing = false;
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 13);
							}
							else
							{
								property.WriteTo(writer);
								hasHousing |= property.Name == "housing";
							}
						}

						if (!hasHousing)
						{
							writer.WriteStartObject("housing");
							writer.WriteString("activeHousingId", HousingSnapshot.BasicHousingIdValue);
							writer.WriteNumber("monthlyRentMinor", 0);
							writer.WriteNumber("nextRentPaymentMinute", 0);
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

		private static string MigrateThirteenToFourteen(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					bool hasHousing = false;
					Utf8JsonWriter writer = new Utf8JsonWriter(stream);

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 14);
							}
							else if (property.Name == "housing")
							{
								WriteHousingWithOwnership(writer, property.Value);
								hasHousing = true;
							}
							else
							{
								property.WriteTo(writer);
							}
						}

						if (!hasHousing)
						{
							writer.WriteStartObject("housing");
							writer.WriteString("activeHousingId", HousingSnapshot.BasicHousingIdValue);
							writer.WriteNumber("monthlyRentMinor", 0);
							writer.WriteNumber("nextRentPaymentMinute", 0);
							writer.WriteStartArray("ownedHousingIds");
							writer.WriteEndArray();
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

		private static string MigrateFourteenToFifteen(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					bool hasTransport = false;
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
							else
							{
								property.WriteTo(writer);
								hasTransport |= property.Name == "transport";
							}
						}

						if (!hasTransport)
						{
							writer.WriteStartObject("transport");
							writer.WriteNull("activeTransportId");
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

		private static string MigrateFifteenToSixteen(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					bool hasOwnedBusinesses = false;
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
							else
							{
								property.WriteTo(writer);
								hasOwnedBusinesses |= property.Name == "ownedBusinesses";
							}
						}

						if (!hasOwnedBusinesses)
						{
							writer.WriteStartArray("ownedBusinesses");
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

		private static string MigrateSixteenToSeventeen(string payload)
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
								writer.WriteNumber("schemaVersion", 17);
							}
							else if (property.Name != "corporationCreated" && property.Name != "corporationCreatedAtMinute")
							{
								property.WriteTo(writer);
							}
						}

						writer.WriteBoolean("corporationCreated", false);
						writer.WriteNumber("corporationCreatedAtMinute", -1);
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

		private static string MigrateSeventeenToEighteen(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					List<string> processedOperationIds = new List<string>();
					HashSet<Guid> uniqueOperationIds = new HashSet<Guid>();

					if (document.RootElement.TryGetProperty("financialTransactions", out JsonElement transactions)
						&& transactions.ValueKind == JsonValueKind.Array)
					{
						foreach (JsonElement transaction in transactions.EnumerateArray())
						{
							if (transaction.ValueKind == JsonValueKind.Object
								&& transaction.TryGetProperty("operationId", out JsonElement operationIdElement)
								&& operationIdElement.ValueKind == JsonValueKind.String
								&& Guid.TryParseExact(operationIdElement.GetString(), "N", out Guid operationId)
								&& operationId != Guid.Empty
								&& uniqueOperationIds.Add(operationId))
							{
								processedOperationIds.Add(operationId.ToString("N"));
							}
						}
					}

					Utf8JsonWriter writer = new Utf8JsonWriter(stream);

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 18);
							}
							else if (property.Name != "processedOperationIds")
							{
								property.WriteTo(writer);
							}
						}

						writer.WriteStartArray("processedOperationIds");

						for (int index = 0; index < processedOperationIds.Count; index++)
						{
							writer.WriteStringValue(processedOperationIds[index]);
						}

						writer.WriteEndArray();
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

		private static string MigrateEighteenToNineteen(string payload)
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
								writer.WriteNumber("schemaVersion", 19);
							}
							else if (property.Name != "adRewards")
							{
								property.WriteTo(writer);
							}
						}

						writer.WriteStartObject("adRewards");
						writer.WriteNumber("utcDay", 0);
						writer.WriteNumber("count", 0);
						writer.WriteStartArray("claimIds");
						writer.WriteEndArray();
						writer.WriteEndObject();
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

		private static string MigrateNineteenToTwenty(string payload)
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
								writer.WriteNumber("schemaVersion", 20);
							}
							else if (property.Name != "businessIncome")
							{
								property.WriteTo(writer);
							}
						}

						writer.WriteStartObject("businessIncome");
						writer.WriteNumber("closedPeriods", 0);
						writer.WriteNumber("elapsedMilliseconds", 0);
						writer.WriteNumber("grossUnits", 0);
						writer.WriteNumber("upkeepUnits", 0);
						writer.WriteEndObject();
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

		private static string MigrateTwentyToTwentyOne(string payload)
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
								writer.WriteNumber("schemaVersion", 21);
							}
							else if (property.Name != "ownedGoodsIds")
							{
								property.WriteTo(writer);
							}
						}

						writer.WriteStartArray("ownedGoodsIds");
						writer.WriteEndArray();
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

		private static string MigrateTwentyOneToTwentyTwo(string payload)
		{
			try
			{
				using (JsonDocument document = JsonDocument.Parse(payload))
				using (MemoryStream stream = new MemoryStream())
				{
					if (!document.RootElement.TryGetProperty("processedOperationIds", out JsonElement operationIds)
						|| operationIds.ValueKind != JsonValueKind.Array)
					{
						throw new InvalidSaveDataException("Save JSON processed operation ids are missing or invalid.");
					}

					List<string> processedOperationIds = new List<string>();
					List<string> worldChoiceOperationIds = new List<string>();
					HashSet<Guid> uniqueOperationIds = new HashSet<Guid>();

					foreach (JsonElement operationIdElement in operationIds.EnumerateArray())
					{
						if (operationIdElement.ValueKind != JsonValueKind.String
							|| !Guid.TryParseExact(operationIdElement.GetString(), "N", out Guid operationId)
							|| operationId == Guid.Empty
							|| !uniqueOperationIds.Add(operationId))
						{
							throw new InvalidSaveDataException("Save JSON processed operation ids must be unique non-empty GUIDs in N format.");
						}

						if (WorldTimeline.IsChoiceOperationId(operationId))
						{
							worldChoiceOperationIds.Add(operationId.ToString("N"));
						}
						else
						{
							processedOperationIds.Add(operationId.ToString("N"));
						}
					}

					int excessOperationCount = processedOperationIds.Count - GameState.MaximumProcessedOperationIds;

					if (excessOperationCount > 0)
					{
						processedOperationIds.RemoveRange(0, excessOperationCount);
					}

					Utf8JsonWriter writer = new Utf8JsonWriter(stream);

					using (writer)
					{
						writer.WriteStartObject();

						foreach (JsonProperty property in document.RootElement.EnumerateObject())
						{
							if (property.Name == "schemaVersion")
							{
								writer.WriteNumber("schemaVersion", 22);
							}
							else if (property.Name != "processedOperationIds" && property.Name != "worldChoiceOperationIds")
							{
								property.WriteTo(writer);
							}
						}

						writer.WriteStartArray("processedOperationIds");

						for (int index = 0; index < processedOperationIds.Count; index++)
						{
							writer.WriteStringValue(processedOperationIds[index]);
						}

						writer.WriteEndArray();
						writer.WriteStartArray("worldChoiceOperationIds");

						for (int index = 0; index < worldChoiceOperationIds.Count; index++)
						{
							writer.WriteStringValue(worldChoiceOperationIds[index]);
						}

						writer.WriteEndArray();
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

		private static void WriteHousingWithOwnership(Utf8JsonWriter writer, JsonElement housing)
		{
			if (housing.ValueKind != JsonValueKind.Object)
			{
				throw new InvalidSaveDataException("Save JSON housing is invalid.");
			}

			bool hasOwnedHousingIds = false;
			writer.WriteStartObject("housing");

			foreach (JsonProperty property in housing.EnumerateObject())
			{
				property.WriteTo(writer);
				hasOwnedHousingIds |= property.Name == "ownedHousingIds";
			}

			if (!hasOwnedHousingIds)
			{
				writer.WriteStartArray("ownedHousingIds");
				writer.WriteEndArray();
			}

			writer.WriteEndObject();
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