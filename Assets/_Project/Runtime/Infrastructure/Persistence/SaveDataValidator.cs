using System;
using System.Collections.Generic;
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
					ReadCurrentRankId(root);
					ReadCompletedCourseIds(root);
					ReadInt32(root, "tournamentWins");
					bool hasEquipmentState = ReadBoolean(root, "hasEquipmentState");
					ReadEquipment(root, hasEquipmentState);
					ReadSoftwareIds(root);
					HashSet<string> ownedCourseIds = ReadOwnedCourseIds(root);
					ReadCourseProgress(root, ReadBoolean(root, "hasCourseProgress"), ownedCourseIds);

					JsonElement clock = ReadObject(root, "clock");
					long totalMinutes = ReadInt64(clock, "totalMinutes");

					JsonElement character = ReadObject(root, "character");
					ReadInt64(character, "xp");
					ReadInt32(character, "karma");
					ReadInt32(character, "satiety");
					ReadInt32(character, "satietyRemainder");
					ReadInt32(character, "energy");

					JsonElement wallet = ReadObject(root, "wallet");
					ReadInt64(wallet, "balanceCents");
					JsonElement bank = ReadObject(root, "bank");
					ReadInt64(bank, "depositBalanceCents");
					ReadInt64(bank, "minimumBalanceThisMonthCents");
					ReadInt64(bank, "lastInterestMonth");
					JsonElement housingElement = ReadObject(root, "housing");
					ValidateHousing(new SaveHousingData
					{
						activeHousingId = ReadString(housingElement, "activeHousingId"),
						monthlyRentMinor = ReadInt64(housingElement, "monthlyRentMinor"),
						nextRentPaymentMinute = ReadInt64(housingElement, "nextRentPaymentMinute"),
						ownedHousingIds = ReadHousingIds(housingElement)
					}, totalMinutes);
					ValidateTransport(ReadOptionalString(ReadObject(root, "transport"), "activeTransportId"));
					ReadOwnedBusinesses(root, totalMinutes);
					ValidateCorporation(ReadBoolean(root, "corporationCreated"), ReadInt64(root, "corporationCreatedAtMinute"), totalMinutes);
					ReadFinancialTransactions(root, totalMinutes);
					ReadTournamentCooldowns(root, totalMinutes);
					ReadTournamentRewardOperationIds(root);
					HashSet<Guid> processedOperationIds = ReadProcessedOperationIds(root);
					ReadWorldChoiceOperationIds(root, processedOperationIds);
					ReadAdRewards(root);
					ReadBusinessIncome(root);
					ReadGoodsIds(root);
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

			if (!ContentId.IsValidValue(data.currentRankId))
			{
				throw new InvalidSaveDataException("The current career rank id is invalid.");
			}

			if (data.completedCourseIds == null)
			{
				throw new InvalidSaveDataException("Completed course ids are missing.");
			}

			HashSet<string> completedCourseIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string courseId in data.completedCourseIds)
			{
				if (!ContentId.IsValidValue(courseId) || !completedCourseIds.Add(courseId))
				{
					throw new InvalidSaveDataException("Completed course ids must be unique valid ids.");
				}
			}

			if (data.tournamentWins < 0)
			{
				throw new InvalidSaveDataException("Tournament wins cannot be negative.");
			}

			ValidateEquipment(data.equipment, data.hasEquipmentState);
			ValidateSoftwareIds(data.ownedSoftwareIds);
			ValidateGoodsIds(data.ownedGoodsIds);
			ValidateOwnedCourseIds(data.ownedCourseIds);
			ValidateCourseProgress(data.courseProgress, data.hasCourseProgress, data.ownedCourseIds);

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

			if (data.bank == null)
			{
				throw new InvalidSaveDataException("The bank data is missing.");
			}

			if (data.bank.depositBalanceCents < 0 || data.bank.minimumBalanceThisMonthCents < 0)
			{
				throw new InvalidSaveDataException("Bank balances cannot be negative.");
			}

			if (data.bank.lastInterestMonth < 0)
			{
				throw new InvalidSaveDataException("The last interest month cannot be negative.");
			}

			if (data.bank.minimumBalanceThisMonthCents > data.bank.depositBalanceCents)
			{
				throw new InvalidSaveDataException("The monthly minimum cannot exceed the deposit balance.");
			}

			ValidateFinancialTransactions(data.financialTransactions, data.clock.totalMinutes);
			ValidateTournamentCooldowns(data.tournamentCooldowns, data.clock.totalMinutes);
			ValidateTournamentRewardOperationIds(data.tournamentRewardOperationIds);
			ValidateProcessedOperationIds(data.processedOperationIds);
			if (data.processedOperationIds.Length > GameState.MaximumProcessedOperationIds)
			{
				throw new InvalidSaveDataException("Processed operation ids exceed the supported limit.");
			}

			ValidateWorldChoiceOperationIds(data.worldChoiceOperationIds, data.processedOperationIds);
			ValidateHousing(data.housing, data.clock.totalMinutes);
			if (data.transport == null)
			{
				throw new InvalidSaveDataException("The transport data is missing.");
			}

			ValidateTransport(data.transport.activeTransportId);
			ValidateOwnedBusinesses(data.ownedBusinesses, data.clock.totalMinutes);
			ValidateCorporation(data.corporationCreated, data.corporationCreatedAtMinute, data.clock.totalMinutes);
			ValidateAdRewards(data.adRewards);
			ValidateBusinessIncome(data.businessIncome);
		}

		private static void ReadBusinessIncome(JsonElement root)
		{
			JsonElement businessIncome = ReadObject(root, "businessIncome");
			ValidateBusinessIncome(new SaveBusinessIncomeData
			{
				closedPeriods = ReadInt64(businessIncome, "closedPeriods"),
				elapsedMilliseconds = ReadInt32(businessIncome, "elapsedMilliseconds"),
				grossUnits = ReadInt64(businessIncome, "grossUnits"),
				upkeepUnits = ReadInt64(businessIncome, "upkeepUnits")
			});
		}

		private static void ValidateBusinessIncome(SaveBusinessIncomeData businessIncome)
		{
			if (businessIncome == null
				|| businessIncome.closedPeriods < 0
				|| businessIncome.elapsedMilliseconds < 0
				|| businessIncome.elapsedMilliseconds >= BusinessIncomeState.JournalPeriodMilliseconds
				|| businessIncome.upkeepUnits < 0
				|| businessIncome.grossUnits < businessIncome.upkeepUnits)
			{
				throw new InvalidSaveDataException("Business income fields are outside the supported range.");
			}
		}

		private static void ReadAdRewards(JsonElement root)
		{
			JsonElement adRewards = ReadObject(root, "adRewards");

			if (!adRewards.TryGetProperty("claimIds", out JsonElement ids) || ids.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON ad claim ids are missing or invalid.");
			}

			string[] claimIds = new string[ids.GetArrayLength()];
			int index = 0;

			foreach (JsonElement id in ids.EnumerateArray())
			{
				claimIds[index] = id.ValueKind == JsonValueKind.String ? id.GetString() : null;
				index++;
			}

			ValidateAdRewards(new SaveAdRewardData
			{
				utcDay = ReadInt64(adRewards, "utcDay"),
				count = ReadInt32(adRewards, "count"),
				claimIds = claimIds
			});
		}

		private static void ValidateAdRewards(SaveAdRewardData adRewards)
		{
			if (adRewards == null || adRewards.utcDay < 0 || adRewards.count < 0 || adRewards.claimIds == null
				|| adRewards.claimIds.Length > AdRewardState.MaximumClaimIds)
			{
				throw new InvalidSaveDataException("Ad reward fields are outside the supported range.");
			}

			ValidateProcessedOperationIds(adRewards.claimIds);
		}

		private static void ValidateCorporation(bool isCreated, long createdAtMinute, long totalMinutes)
		{
			if (isCreated && (createdAtMinute < 0 || createdAtMinute > totalMinutes))
			{
				throw new InvalidSaveDataException("The corporation creation minute is outside game time.");
			}

			if (!isCreated && createdAtMinute != -1)
			{
				throw new InvalidSaveDataException("A corporation creation minute requires a created corporation.");
			}
		}

		private static void ValidateTransport(string activeTransportId)
		{
			if (!string.IsNullOrEmpty(activeTransportId) && !ContentId.IsValidValue(activeTransportId))
			{
				throw new InvalidSaveDataException("The active transport id is invalid.");
			}
		}

		private static void ReadOwnedBusinesses(JsonElement root, long totalMinutes)
		{
			if (!root.TryGetProperty("ownedBusinesses", out JsonElement businessesElement)
				|| businessesElement.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON owned businesses are missing or invalid.");
			}

			SaveBusinessData[] businesses = new SaveBusinessData[businessesElement.GetArrayLength()];
			int index = 0;

			foreach (JsonElement entry in businessesElement.EnumerateArray())
			{
				if (entry.ValueKind != JsonValueKind.Object)
				{
					throw new InvalidSaveDataException("Save JSON owned business entry is invalid.");
				}

				businesses[index] = new SaveBusinessData
				{
					businessId = ReadString(entry, "businessId"),
					level = ReadInt32(entry, "level"),
					ownerId = ReadString(entry, "ownerId"),
					acquiredAtMinute = ReadInt64(entry, "acquiredAtMinute")
				};
				index++;
			}

			ValidateOwnedBusinesses(businesses, totalMinutes);
		}

		private static void ValidateOwnedBusinesses(SaveBusinessData[] businesses, long totalMinutes)
		{
			if (businesses == null)
			{
				throw new InvalidSaveDataException("Owned businesses are missing.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (SaveBusinessData business in businesses)
			{
				if (business == null
					|| !ContentId.IsValidValue(business.businessId)
					|| !ContentId.IsValidValue(business.ownerId)
					|| business.level < 1
					|| business.acquiredAtMinute < 0
					|| business.acquiredAtMinute > totalMinutes
					|| !uniqueIds.Add(business.businessId))
				{
					throw new InvalidSaveDataException("Owned businesses must have unique valid ids, positive levels, valid owners and acquisition minutes within game time.");
				}
			}
		}

		private static void ValidateHousing(SaveHousingData housing, long totalMinutes)
		{
			if (housing == null)
			{
				throw new InvalidSaveDataException("The housing data is missing.");
			}

			if (!ContentId.IsValidValue(housing.activeHousingId)
				|| housing.monthlyRentMinor < 0
				|| housing.nextRentPaymentMinute < 0)
			{
				throw new InvalidSaveDataException("Housing fields are outside the supported range.");
			}

			if (housing.monthlyRentMinor == 0 && housing.nextRentPaymentMinute != 0)
			{
				throw new InvalidSaveDataException("Housing without rent cannot have a next payment date.");
			}

			if (housing.monthlyRentMinor > 0
				&& (housing.nextRentPaymentMinute <= totalMinutes
					|| housing.activeHousingId == HousingSnapshot.BasicHousingIdValue))
			{
				throw new InvalidSaveDataException("The active rent payment is overdue or belongs to basic housing.");
			}

			ValidateHousingIds(housing.ownedHousingIds);
		}

		private static string[] ReadHousingIds(JsonElement housing)
		{
			if (!housing.TryGetProperty("ownedHousingIds", out JsonElement ids) || ids.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON owned housing ids are missing or invalid.");
			}

			string[] values = new string[ids.GetArrayLength()];
			int index = 0;

			foreach (JsonElement idElement in ids.EnumerateArray())
			{
				if (idElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON owned housing id is invalid.");
				}

				values[index] = idElement.GetString();
				index++;
			}

			ValidateHousingIds(values);

			return values;
		}

		private static void ValidateHousingIds(string[] housingIds)
		{
			if (housingIds == null)
			{
				throw new InvalidSaveDataException("Owned housing ids are missing.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string housingId in housingIds)
			{
				if (!ContentId.IsValidValue(housingId) || !uniqueIds.Add(housingId))
				{
					throw new InvalidSaveDataException("Owned housing ids must be unique valid ids.");
				}
			}
		}

		private static void ReadTournamentCooldowns(JsonElement root, long totalMinutes)
		{
			if (!root.TryGetProperty("tournamentCooldowns", out JsonElement cooldowns)
				|| cooldowns.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON tournament cooldowns are missing or invalid.");
			}

			HashSet<string> tournamentIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement entry in cooldowns.EnumerateArray())
			{
				if (entry.ValueKind != JsonValueKind.Object)
				{
					throw new InvalidSaveDataException("Save JSON tournament cooldown entry is invalid.");
				}

				string tournamentId = ReadString(entry, "tournamentId");
				long lastWinMinute = ReadInt64(entry, "lastWinMinute");

				if (!ContentId.IsValidValue(tournamentId)
					|| !tournamentIds.Add(tournamentId)
					|| lastWinMinute < 0
					|| lastWinMinute > totalMinutes)
				{
					throw new InvalidSaveDataException("Tournament cooldown fields are invalid or duplicated.");
				}
			}
		}

		private static void ReadFinancialTransactions(JsonElement root, long totalMinutes)
		{
			if (!root.TryGetProperty("financialTransactions", out JsonElement transactions)
				|| transactions.ValueKind != JsonValueKind.Array
				|| transactions.GetArrayLength() > FinancialJournal.MaximumEntries)
			{
				throw new InvalidSaveDataException("Save JSON financial transactions are missing or exceed the journal capacity.");
			}

			HashSet<string> operationIds = new HashSet<string>(StringComparer.Ordinal);
			long previousMinute = 0;
			bool hasPreviousMinute = false;

			foreach (JsonElement entry in transactions.EnumerateArray())
			{
				if (entry.ValueKind != JsonValueKind.Object)
				{
					throw new InvalidSaveDataException("Save JSON financial transaction entry is invalid.");
				}

				SaveFinancialTransactionData transaction = new SaveFinancialTransactionData
				{
					operationId = ReadString(entry, "operationId"),
					type = ReadInt32(entry, "type"),
					sourceKey = ReadString(entry, "sourceKey"),
					minute = ReadInt64(entry, "minute"),
					amountCents = ReadInt64(entry, "amountCents"),
					walletDeltaCents = ReadInt64(entry, "walletDeltaCents"),
					depositDeltaCents = ReadInt64(entry, "depositDeltaCents")
				};
				ValidateFinancialTransaction(transaction, totalMinutes, operationIds, ref previousMinute, ref hasPreviousMinute);
			}
		}

		private static string ReadString(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
			{
				throw new InvalidSaveDataException("Save JSON string '" + name + "' is missing or invalid.");
			}

			return value.GetString();
		}

		private static string ReadOptionalString(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value))
			{
				throw new InvalidSaveDataException("Save JSON string '" + name + "' is missing.");
			}

			if (value.ValueKind == JsonValueKind.Null)
			{
				return null;
			}

			if (value.ValueKind != JsonValueKind.String)
			{
				throw new InvalidSaveDataException("Save JSON string '" + name + "' is invalid.");
			}

			return value.GetString();
		}

		private static void ValidateFinancialTransactions(SaveFinancialTransactionData[] transactions, long totalMinutes)
		{
			if (transactions == null || transactions.Length > FinancialJournal.MaximumEntries)
			{
				throw new InvalidSaveDataException("Financial transactions are missing or exceed the journal capacity.");
			}

			HashSet<string> operationIds = new HashSet<string>(StringComparer.Ordinal);
			long previousMinute = 0;
			bool hasPreviousMinute = false;

			foreach (SaveFinancialTransactionData entry in transactions)
			{
				ValidateFinancialTransaction(entry, totalMinutes, operationIds, ref previousMinute, ref hasPreviousMinute);
			}
		}

		private static void ValidateTournamentCooldowns(SaveTournamentCooldownData[] cooldowns, long totalMinutes)
		{
			if (cooldowns == null)
			{
				throw new InvalidSaveDataException("Tournament cooldowns are missing.");
			}

			HashSet<string> tournamentIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (SaveTournamentCooldownData cooldown in cooldowns)
			{
				if (cooldown == null
					|| !ContentId.IsValidValue(cooldown.tournamentId)
					|| !tournamentIds.Add(cooldown.tournamentId)
					|| cooldown.lastWinMinute < 0
					|| cooldown.lastWinMinute > totalMinutes)
				{
					throw new InvalidSaveDataException("Tournament cooldown fields are invalid or duplicated.");
				}
			}
		}

		private static void ReadTournamentRewardOperationIds(JsonElement root)
		{
			if (!root.TryGetProperty("tournamentRewardOperationIds", out JsonElement operationIds)
				|| operationIds.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON tournament reward operation ids are missing or invalid.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement operationIdElement in operationIds.EnumerateArray())
			{
				if (operationIdElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON tournament reward operation id is invalid.");
				}

				string operationId = operationIdElement.GetString();

				if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 128 || !uniqueIds.Add(operationId))
				{
					throw new InvalidSaveDataException("Tournament reward operation ids must be unique non-empty ids no longer than 128 characters.");
				}
			}
		}

		private static HashSet<Guid> ReadProcessedOperationIds(JsonElement root)
		{
			if (!root.TryGetProperty("processedOperationIds", out JsonElement operationIds)
				|| operationIds.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON processed operation ids are missing or invalid.");
			}

			if (operationIds.GetArrayLength() > GameState.MaximumProcessedOperationIds)
			{
				throw new InvalidSaveDataException("Save JSON processed operation ids exceed the supported limit.");
			}

			HashSet<Guid> uniqueIds = new HashSet<Guid>();

			foreach (JsonElement operationIdElement in operationIds.EnumerateArray())
			{
				Guid operationId;

				if (operationIdElement.ValueKind != JsonValueKind.String
					|| !Guid.TryParseExact(operationIdElement.GetString(), "N", out operationId)
					|| operationId == Guid.Empty
					|| !uniqueIds.Add(operationId))
				{
					throw new InvalidSaveDataException("Save JSON processed operation ids must be unique non-empty GUIDs in N format.");
				}
			}

			return uniqueIds;
		}

		private static void ReadWorldChoiceOperationIds(JsonElement root, HashSet<Guid> processedOperationIds)
		{
			if (!root.TryGetProperty("worldChoiceOperationIds", out JsonElement operationIds)
				|| operationIds.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON world choice operation ids are missing or invalid.");
			}

			HashSet<Guid> uniqueIds = new HashSet<Guid>();

			foreach (JsonElement operationIdElement in operationIds.EnumerateArray())
			{
				if (operationIdElement.ValueKind != JsonValueKind.String
					|| !Guid.TryParseExact(operationIdElement.GetString(), "N", out Guid operationId)
					|| operationId == Guid.Empty
					|| !WorldTimeline.IsChoiceOperationId(operationId)
					|| processedOperationIds.Contains(operationId)
					|| !uniqueIds.Add(operationId))
				{
					throw new InvalidSaveDataException("Save JSON world choice operation ids must be unique valid choice GUIDs in N format.");
				}
			}
		}

		private static void ValidateTournamentRewardOperationIds(string[] operationIds)
		{
			if (operationIds == null)
			{
				throw new InvalidSaveDataException("Tournament reward operation ids are missing.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string operationId in operationIds)
			{
				if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 128 || !uniqueIds.Add(operationId))
				{
					throw new InvalidSaveDataException("Tournament reward operation ids must be unique non-empty ids no longer than 128 characters.");
				}
			}
		}

		private static void ValidateProcessedOperationIds(string[] operationIds)
		{
			if (operationIds == null)
			{
				throw new InvalidSaveDataException("Processed operation ids are missing.");
			}

			HashSet<Guid> uniqueIds = new HashSet<Guid>();

			foreach (string value in operationIds)
			{
				Guid operationId;

				if (!Guid.TryParseExact(value, "N", out operationId)
					|| operationId == Guid.Empty
					|| !uniqueIds.Add(operationId))
				{
					throw new InvalidSaveDataException("Processed operation ids must be unique non-empty GUIDs in N format.");
				}
			}
		}

		private static void ValidateWorldChoiceOperationIds(string[] operationIds, string[] processedOperationIds)
		{
			if (operationIds == null)
			{
				throw new InvalidSaveDataException("World choice operation ids are missing.");
			}

			HashSet<Guid> uniqueIds = new HashSet<Guid>();

			foreach (string value in processedOperationIds)
			{
				uniqueIds.Add(Guid.ParseExact(value, "N"));
			}

			foreach (string value in operationIds)
			{
				if (!Guid.TryParseExact(value, "N", out Guid operationId)
					|| operationId == Guid.Empty
					|| !WorldTimeline.IsChoiceOperationId(operationId)
					|| !uniqueIds.Add(operationId))
				{
					throw new InvalidSaveDataException("World choice operation ids must be unique valid choice GUIDs in N format.");
				}
			}
		}

		private static void ValidateFinancialTransaction(
			SaveFinancialTransactionData entry,
			long totalMinutes,
			HashSet<string> operationIds,
			ref long previousMinute,
			ref bool hasPreviousMinute)
		{
			bool isUnpaidRent = entry != null && (FinancialTransactionType)entry.type == FinancialTransactionType.UnpaidRent;

			if (entry == null
				|| string.IsNullOrWhiteSpace(entry.operationId)
				|| entry.operationId.Length > 128
				|| !operationIds.Add(entry.operationId)
				|| string.IsNullOrWhiteSpace(entry.sourceKey)
				|| entry.sourceKey.Length > 256
				|| !Enum.IsDefined(typeof(FinancialTransactionType), entry.type)
				|| entry.minute < 0
				|| entry.minute > totalMinutes
				|| entry.amountCents <= 0
				|| !isUnpaidRent && entry.walletDeltaCents == 0 && entry.depositDeltaCents == 0
				|| isUnpaidRent && (entry.walletDeltaCents != 0 || entry.depositDeltaCents != 0)
				|| entry.walletDeltaCents == long.MinValue
				|| entry.depositDeltaCents == long.MinValue
				|| hasPreviousMinute && entry.minute < previousMinute)
			{
				throw new InvalidSaveDataException("Financial transaction fields are invalid or out of order.");
			}

			long walletMagnitude = entry.walletDeltaCents < 0 ? -entry.walletDeltaCents : entry.walletDeltaCents;
			long depositMagnitude = entry.depositDeltaCents < 0 ? -entry.depositDeltaCents : entry.depositDeltaCents;

			if (!isUnpaidRent && entry.amountCents != Math.Max(walletMagnitude, depositMagnitude))
			{
				throw new InvalidSaveDataException("Financial transaction amount does not match its account changes.");
			}

			ValidateFinancialTransactionType(entry);
			previousMinute = entry.minute;
			hasPreviousMinute = true;
		}

		private static void ValidateFinancialTransactionType(SaveFinancialTransactionData entry)
		{
			bool valid;

			switch ((FinancialTransactionType)entry.type)
			{
				case FinancialTransactionType.Income:
					valid = entry.walletDeltaCents > 0 && entry.depositDeltaCents == 0;
					break;
				case FinancialTransactionType.Expense:
					valid = entry.walletDeltaCents < 0 && entry.depositDeltaCents == 0;
					break;
				case FinancialTransactionType.BankDeposit:
					valid = entry.walletDeltaCents < 0
						&& entry.depositDeltaCents > 0
						&& entry.walletDeltaCents == -entry.depositDeltaCents;
					break;
				case FinancialTransactionType.BankWithdrawal:
					valid = entry.walletDeltaCents > 0
						&& entry.depositDeltaCents < 0
						&& entry.walletDeltaCents == -entry.depositDeltaCents;
					break;
				case FinancialTransactionType.Interest:
					valid = entry.walletDeltaCents == 0 && entry.depositDeltaCents > 0;
					break;
				case FinancialTransactionType.UnpaidRent:
					valid = entry.walletDeltaCents == 0 && entry.depositDeltaCents == 0;
					break;
				default:
					valid = false;
					break;
			}

			if (!valid)
			{
				throw new InvalidSaveDataException("Financial transaction type does not match its account changes.");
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

		private static void ReadCurrentRankId(JsonElement root)
		{
			if (!root.TryGetProperty("currentRankId", out JsonElement value)
				|| value.ValueKind != JsonValueKind.String
				|| !ContentId.IsValidValue(value.GetString()))
			{
				throw new InvalidSaveDataException("Save JSON career rank id is missing or invalid.");
			}
		}

		private static void ReadCompletedCourseIds(JsonElement root)
		{
			if (!root.TryGetProperty("completedCourseIds", out JsonElement value) || value.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON completed course ids are missing or invalid.");
			}

			HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement courseId in value.EnumerateArray())
			{
				if (courseId.ValueKind != JsonValueKind.String
					|| !ContentId.IsValidValue(courseId.GetString())
					|| !ids.Add(courseId.GetString()))
				{
					throw new InvalidSaveDataException("Save JSON completed course ids must be unique valid ids.");
				}
			}
		}

		private static void ReadEquipment(JsonElement root, bool hasEquipmentState)
		{
			if (!root.TryGetProperty("equipment", out JsonElement equipment) || equipment.ValueKind == JsonValueKind.Null)
			{
				if (hasEquipmentState)
				{
					throw new InvalidSaveDataException("The equipment state is missing.");
				}

				return;
			}

			if (equipment.ValueKind != JsonValueKind.Object)
			{
				throw new InvalidSaveDataException("Save JSON equipment section is invalid.");
			}

			HashSet<string> owned = ReadEquipmentIds(equipment, "ownedItemIds");
			HashSet<string> equipped = ReadEquipmentIds(equipment, "equippedItemIds");

			if (!hasEquipmentState && (owned.Count != 0 || equipped.Count != 0))
			{
				throw new InvalidSaveDataException("Equipment ids cannot be present without an equipment state.");
			}

			foreach (string itemId in equipped)
			{
				if (!owned.Contains(itemId))
				{
					throw new InvalidSaveDataException("Equipped equipment ids must be owned.");
				}
			}
		}

		private static HashSet<string> ReadEquipmentIds(JsonElement equipment, string name)
		{
			if (!equipment.TryGetProperty(name, out JsonElement ids) || ids.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON equipment ids are missing or invalid.");
			}

			HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement idElement in ids.EnumerateArray())
			{
				if (idElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON equipment id is invalid.");
				}

				string id = idElement.GetString();

				if (!ContentId.IsValidValue(id) || !result.Add(id))
				{
					throw new InvalidSaveDataException("Save JSON equipment ids must be unique valid ids.");
				}
			}

			return result;
		}

		private static void ValidateEquipment(SaveEquipmentData equipment, bool hasEquipmentState)
		{
			if (equipment == null)
			{
				if (hasEquipmentState)
				{
					throw new InvalidSaveDataException("The equipment state is missing.");
				}

				return;
			}

			if (equipment.ownedItemIds == null || equipment.equippedItemIds == null)
			{
				throw new InvalidSaveDataException("Equipment ids are missing.");
			}

			HashSet<string> owned = ValidateEquipmentIds(equipment.ownedItemIds);
			HashSet<string> equipped = ValidateEquipmentIds(equipment.equippedItemIds);

			if (!hasEquipmentState && (owned.Count != 0 || equipped.Count != 0))
			{
				throw new InvalidSaveDataException("Equipment ids cannot be present without an equipment state.");
			}

			foreach (string itemId in equipped)
			{
				if (!owned.Contains(itemId))
				{
					throw new InvalidSaveDataException("Equipped equipment ids must be owned.");
				}
			}
		}

		private static HashSet<string> ValidateEquipmentIds(string[] ids)
		{
			HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);

			foreach (string id in ids)
			{
				if (!ContentId.IsValidValue(id) || !result.Add(id))
				{
					throw new InvalidSaveDataException("Equipment ids must be unique valid ids.");
				}
			}

			return result;
		}

		private static void ReadSoftwareIds(JsonElement root)
		{
			if (!root.TryGetProperty("ownedSoftwareIds", out JsonElement ids) || ids.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON owned software ids are missing or invalid.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement idElement in ids.EnumerateArray())
			{
				if (idElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON software id is invalid.");
				}

				string id = idElement.GetString();

				if (!ContentId.IsValidValue(id) || !uniqueIds.Add(id))
				{
					throw new InvalidSaveDataException("Save JSON software ids must be unique valid ids.");
				}
			}
		}

		private static void ValidateSoftwareIds(string[] ids)
		{
			if (ids == null)
			{
				throw new InvalidSaveDataException("Owned software ids are missing.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string id in ids)
			{
				if (!ContentId.IsValidValue(id) || !uniqueIds.Add(id))
				{
					throw new InvalidSaveDataException("Software ids must be unique valid ids.");
				}
			}
		}

		private static void ReadGoodsIds(JsonElement root)
		{
			if (!root.TryGetProperty("ownedGoodsIds", out JsonElement ids) || ids.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON owned goods ids are missing or invalid.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement idElement in ids.EnumerateArray())
			{
				if (idElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON goods id is invalid.");
				}

				string id = idElement.GetString();

				if (!ContentId.IsValidValue(id) || !uniqueIds.Add(id))
				{
					throw new InvalidSaveDataException("Save JSON goods ids must be unique valid ids.");
				}
			}
		}

		private static void ValidateGoodsIds(string[] ids)
		{
			if (ids == null)
			{
				throw new InvalidSaveDataException("Owned goods ids are missing.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string id in ids)
			{
				if (!ContentId.IsValidValue(id) || !uniqueIds.Add(id))
				{
					throw new InvalidSaveDataException("Goods ids must be unique valid ids.");
				}
			}
		}

		private static HashSet<string> ReadOwnedCourseIds(JsonElement root)
		{
			if (!root.TryGetProperty("ownedCourseIds", out JsonElement ids) || ids.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON owned course ids are missing or invalid.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement idElement in ids.EnumerateArray())
			{
				if (idElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON course id is invalid.");
				}

				string id = idElement.GetString();

				if (!ContentId.IsValidValue(id) || !uniqueIds.Add(id))
				{
					throw new InvalidSaveDataException("Save JSON owned course ids must be unique valid ids.");
				}
			}

			return uniqueIds;
		}

		private static void ValidateOwnedCourseIds(string[] ids)
		{
			if (ids == null)
			{
				throw new InvalidSaveDataException("Owned course ids are missing.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (string id in ids)
			{
				if (!ContentId.IsValidValue(id) || !uniqueIds.Add(id))
				{
					throw new InvalidSaveDataException("Owned course ids must be unique valid ids.");
				}
			}
		}

		private static void ReadCourseProgress(JsonElement root, bool hasCourseProgress, HashSet<string> ownedCourseIds)
		{
			if (!root.TryGetProperty("courseProgress", out JsonElement progress) || progress.ValueKind != JsonValueKind.Array)
			{
				throw new InvalidSaveDataException("Save JSON course progress is missing or invalid.");
			}

			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (JsonElement entry in progress.EnumerateArray())
			{
				if (entry.ValueKind != JsonValueKind.Object)
				{
					throw new InvalidSaveDataException("Save JSON course progress entry is invalid.");
				}

				JsonElement idElement = entry.TryGetProperty("courseId", out JsonElement idValue) ? idValue : default;

				if (idElement.ValueKind != JsonValueKind.String)
				{
					throw new InvalidSaveDataException("Save JSON course progress id is missing or invalid.");
				}

				string courseId = idElement.GetString();
				int remainingMinutes = ReadInt32(entry, "remainingMinutes");

				if (remainingMinutes < 0
					|| !ContentId.IsValidValue(courseId)
					|| !ownedCourseIds.Contains(courseId)
					|| !uniqueIds.Add(courseId))
				{
					throw new InvalidSaveDataException("Save JSON course progress must refer to unique owned courses and nonnegative time.");
				}
			}

			if (hasCourseProgress && uniqueIds.Count != ownedCourseIds.Count)
			{
				throw new InvalidSaveDataException("Save JSON course progress must include every owned course.");
			}

			if (!hasCourseProgress && uniqueIds.Count != 0)
			{
				throw new InvalidSaveDataException("Uninitialized course progress cannot contain entries.");
			}
		}

		private static void ValidateCourseProgress(
			SaveCourseProgressData[] progress,
			bool hasCourseProgress,
			string[] ownedCourseIds)
		{
			if (progress == null)
			{
				throw new InvalidSaveDataException("Course progress is missing.");
			}

			HashSet<string> ownedIds = new HashSet<string>(ownedCourseIds, StringComparer.Ordinal);
			HashSet<string> uniqueIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (SaveCourseProgressData entry in progress)
			{
				if (entry == null
					|| !ContentId.IsValidValue(entry.courseId)
					|| entry.remainingMinutes < 0
					|| !ownedIds.Contains(entry.courseId)
					|| !uniqueIds.Add(entry.courseId))
				{
					throw new InvalidSaveDataException("Course progress must refer to unique owned courses and nonnegative time.");
				}
			}

			if (hasCourseProgress && uniqueIds.Count != ownedIds.Count)
			{
				throw new InvalidSaveDataException("Course progress must include every owned course.");
			}

			if (!hasCourseProgress && uniqueIds.Count != 0)
			{
				throw new InvalidSaveDataException("Uninitialized course progress cannot contain entries.");
			}
		}

		private static int ReadInt32(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value) || !value.TryGetInt32(out int parsedValue))
			{
				throw new InvalidSaveDataException("Save JSON integer '" + name + "' is missing or invalid.");
			}

			return parsedValue;
		}

		private static bool ReadBoolean(JsonElement parent, string name)
		{
			if (!parent.TryGetProperty(name, out JsonElement value))
			{
				return false;
			}

			if (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False)
			{
				throw new InvalidSaveDataException("Save JSON boolean '" + name + "' is missing or invalid.");
			}

			return value.GetBoolean();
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