using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class BusinessProjection
	{
		private readonly IReadOnlyList<BusinessOptionProjection> _businesses;

		internal BusinessProjection(
			string currentRankNameKey,
			int currentRank,
			int ownedCount,
			long ownedGrossMonthlyMinor,
			long ownedUpkeepMonthlyMinor,
			IEnumerable<BusinessOptionProjection> businesses)
		{
			if (string.IsNullOrWhiteSpace(currentRankNameKey))
			{
				throw new ArgumentException("currentRankNameKey is required", nameof(currentRankNameKey));
			}

			if (currentRank <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentRank), currentRank, "currentRank must be positive");
			}

			if (ownedCount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ownedCount), ownedCount, "ownedCount must not be negative");
			}

			if (ownedGrossMonthlyMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ownedGrossMonthlyMinor), ownedGrossMonthlyMinor, "ownedGrossMonthlyMinor must not be negative");
			}

			if (ownedUpkeepMonthlyMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ownedUpkeepMonthlyMinor), ownedUpkeepMonthlyMinor, "ownedUpkeepMonthlyMinor must not be negative");
			}

			if (businesses == null)
			{
				throw new ArgumentNullException(nameof(businesses));
			}

			CurrentRankNameKey = currentRankNameKey;
			CurrentRank = currentRank;
			OwnedCount = ownedCount;
			OwnedGrossMonthlyMinor = ownedGrossMonthlyMinor;
			OwnedUpkeepMonthlyMinor = ownedUpkeepMonthlyMinor;
			List<BusinessOptionProjection> copy = new List<BusinessOptionProjection>(businesses);
			_businesses = copy.AsReadOnly();
		}

		public string CurrentRankNameKey { get; }

		public int CurrentRank { get; }

		public int OwnedCount { get; }

		public long OwnedGrossMonthlyMinor { get; }

		public long OwnedUpkeepMonthlyMinor { get; }

		public long OwnedNetMonthlyMinor
		{
			get { return checked(OwnedGrossMonthlyMinor - OwnedUpkeepMonthlyMinor); }
		}

		public IReadOnlyList<BusinessOptionProjection> Businesses
		{
			get { return _businesses; }
		}
	}

	public sealed class BusinessOptionProjection
	{
		internal BusinessOptionProjection(
			BusinessDefinition definition,
			bool isOwnedByPlayer,
			bool isUnavailable,
			int currentLevel,
			int forecastLevel,
			string requiredRankNameKey,
			int requiredRank,
			bool rankRequirementMet,
			bool canPurchase,
			bool canUpgrade,
			long grossMonthlyMinor,
			long upkeepMonthlyMinor,
			long investmentMinor,
			long nextUpgradeCostMinor,
			long paybackMonths)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			if (currentLevel < 0 || currentLevel > definition.MaxLevel)
			{
				throw new ArgumentOutOfRangeException(nameof(currentLevel), currentLevel, "currentLevel is outside the business level range");
			}

			if (forecastLevel < 1 || forecastLevel > definition.MaxLevel)
			{
				throw new ArgumentOutOfRangeException(nameof(forecastLevel), forecastLevel, "forecastLevel is outside the business level range");
			}

			if (string.IsNullOrWhiteSpace(requiredRankNameKey))
			{
				throw new ArgumentException("requiredRankNameKey is required", nameof(requiredRankNameKey));
			}

			if (requiredRank <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(requiredRank), requiredRank, "requiredRank must be positive");
			}

			if (grossMonthlyMinor < 0 || upkeepMonthlyMinor < 0 || investmentMinor < 0 || nextUpgradeCostMinor < 0 || paybackMonths < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(grossMonthlyMinor), "Business projection amounts must not be negative");
			}

			IsOwnedByPlayer = isOwnedByPlayer;
			IsUnavailable = isUnavailable;
			CurrentLevel = currentLevel;
			ForecastLevel = forecastLevel;
			RequiredRankNameKey = requiredRankNameKey;
			RequiredRank = requiredRank;
			RankRequirementMet = rankRequirementMet;
			CanPurchase = canPurchase;
			CanUpgrade = canUpgrade;
			GrossMonthlyMinor = grossMonthlyMinor;
			UpkeepMonthlyMinor = upkeepMonthlyMinor;
			InvestmentMinor = investmentMinor;
			NextUpgradeCostMinor = nextUpgradeCostMinor;
			PaybackMonths = paybackMonths;
		}

		public BusinessDefinition Definition { get; }

		public bool IsOwnedByPlayer { get; }

		public bool IsUnavailable { get; }

		public int CurrentLevel { get; }

		public int ForecastLevel { get; }

		public string RequiredRankNameKey { get; }

		public int RequiredRank { get; }

		public bool RankRequirementMet { get; }

		public bool CanPurchase { get; }

		public bool CanUpgrade { get; }

		public long GrossMonthlyMinor { get; }

		public long UpkeepMonthlyMinor { get; }

		public long NetMonthlyMinor
		{
			get { return checked(GrossMonthlyMinor - UpkeepMonthlyMinor); }
		}

		public long InvestmentMinor { get; }

		public long NextUpgradeCostMinor { get; }

		public long PaybackMonths { get; }
	}
}