using System;
using CareerXP;

namespace CareerXP.Infrastructure.Persistence
{
	[Serializable]
	public sealed class SaveData
	{
		public const int CurrentSchemaVersion = 22;

		public int schemaVersion = CurrentSchemaVersion;
		public int contentVersion;
		public long gameSeed;
		public ulong rngState;
		public int pcRating = StartingConfig.DefaultPcRating;
		public string currentRankId = "classic.rank.01";
		public string[] completedCourseIds = new string[0];
		public int tournamentWins;
		public bool hasEquipmentState;
		public bool hasCourseProgress;
		public string[] ownedSoftwareIds = new string[0];
		public string[] ownedGoodsIds = new string[0];
		public string[] ownedCourseIds = new string[0];
		public SaveCourseProgressData[] courseProgress = new SaveCourseProgressData[0];
		public SaveClockData clock;
		public SaveCharacterData character;
		public SaveWalletData wallet;
		public SaveBankData bank = new SaveBankData();
		public SaveFinancialTransactionData[] financialTransactions = new SaveFinancialTransactionData[0];
		public SaveTournamentCooldownData[] tournamentCooldowns = new SaveTournamentCooldownData[0];
		public string[] tournamentRewardOperationIds = new string[0];
		public string[] processedOperationIds = new string[0];
		public string[] worldChoiceOperationIds = new string[0];
		public SaveEquipmentData equipment;
		public SaveHousingData housing = new SaveHousingData();
		public SaveTransportData transport = new SaveTransportData();
		public SaveBusinessData[] ownedBusinesses = new SaveBusinessData[0];
		public bool corporationCreated;
		public long corporationCreatedAtMinute = -1;
		public SaveAdRewardData adRewards = new SaveAdRewardData();
		public SaveBusinessIncomeData businessIncome = new SaveBusinessIncomeData();
	}

	[Serializable]
	public sealed class SaveBusinessIncomeData
	{
		public long closedPeriods;
		public int elapsedMilliseconds;
		public long grossUnits;
		public long upkeepUnits;
	}

	[Serializable]
	public sealed class SaveAdRewardData
	{
		public long utcDay;
		public int count;
		public string[] claimIds = new string[0];
	}

	[Serializable]
	public sealed class SaveClockData
	{
		public long totalMinutes;
	}

	[Serializable]
	public sealed class SaveCharacterData
	{
		public long xp;
		public int karma;
		public int satiety;
		public int satietyRemainder;
		public int energy;
	}

	[Serializable]
	public sealed class SaveWalletData
	{
		public long balanceCents;
	}

	[Serializable]
	public sealed class SaveBankData
	{
		public long depositBalanceCents;
		public long minimumBalanceThisMonthCents;
		public long lastInterestMonth;
	}

	[Serializable]
	public sealed class SaveFinancialTransactionData
	{
		public string operationId;
		public int type;
		public string sourceKey;
		public long minute;
		public long amountCents;
		public long walletDeltaCents;
		public long depositDeltaCents;
	}

	[Serializable]
	public sealed class SaveTournamentCooldownData
	{
		public string tournamentId;
		public long lastWinMinute;
	}

	[Serializable]
	public sealed class SaveEquipmentData
	{
		public string[] ownedItemIds = new string[0];
		public string[] equippedItemIds = new string[0];
	}

	[Serializable]
	public sealed class SaveCourseProgressData
	{
		public string courseId;
		public int remainingMinutes;
	}

	[Serializable]
	public sealed class SaveHousingData
	{
		public string activeHousingId = HousingSnapshot.BasicHousingIdValue;
		public long monthlyRentMinor;
		public long nextRentPaymentMinute;
		public string[] ownedHousingIds = new string[0];
	}

	[Serializable]
	public sealed class SaveTransportData
	{
		public string activeTransportId = string.Empty;
	}

	[Serializable]
	public sealed class SaveBusinessData
	{
		public string businessId;
		public int level;
		public string ownerId;
		public long acquiredAtMinute;
	}
}