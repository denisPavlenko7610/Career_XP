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
			long ownedGrossPerMinuteMinor,
			long ownedUpkeepPerMinuteMinor,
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

			if (ownedGrossPerMinuteMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ownedGrossPerMinuteMinor), ownedGrossPerMinuteMinor, "ownedGrossPerMinuteMinor must not be negative");
			}

			if (ownedUpkeepPerMinuteMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ownedUpkeepPerMinuteMinor), ownedUpkeepPerMinuteMinor, "ownedUpkeepPerMinuteMinor must not be negative");
			}

			if (businesses == null)
			{
				throw new ArgumentNullException(nameof(businesses));
			}

			CurrentRankNameKey = currentRankNameKey;
			CurrentRank = currentRank;
			OwnedCount = ownedCount;
			OwnedGrossPerMinuteMinor = ownedGrossPerMinuteMinor;
			OwnedUpkeepPerMinuteMinor = ownedUpkeepPerMinuteMinor;
			List<BusinessOptionProjection> copy = new List<BusinessOptionProjection>(businesses);
			_businesses = copy.AsReadOnly();
		}

		public string CurrentRankNameKey { get; }

		public int CurrentRank { get; }

		public int OwnedCount { get; }

		public long OwnedGrossPerMinuteMinor { get; }

		public long OwnedUpkeepPerMinuteMinor { get; }

		public long OwnedNetPerMinuteMinor
		{
			get { return checked(OwnedGrossPerMinuteMinor - OwnedUpkeepPerMinuteMinor); }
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
			long grossPerMinuteMinor,
			long upkeepPerMinuteMinor,
			long investmentMinor,
			long nextUpgradeCostMinor,
			long paybackMinutes,
			string nameKey = null)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			NameKey = nameKey ?? definition.NameKey;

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

			if (grossPerMinuteMinor < 0 || upkeepPerMinuteMinor < 0 || investmentMinor < 0 || nextUpgradeCostMinor < 0 || paybackMinutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(grossPerMinuteMinor), "Business projection amounts must not be negative");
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
			GrossPerMinuteMinor = grossPerMinuteMinor;
			UpkeepPerMinuteMinor = upkeepPerMinuteMinor;
			InvestmentMinor = investmentMinor;
			NextUpgradeCostMinor = nextUpgradeCostMinor;
			PaybackMinutes = paybackMinutes;
		}

		public BusinessDefinition Definition { get; }

		public string NameKey { get; }

		public bool IsOwnedByPlayer { get; }

		public bool IsUnavailable { get; }

		public int CurrentLevel { get; }

		public int ForecastLevel { get; }

		public string RequiredRankNameKey { get; }

		public int RequiredRank { get; }

		public bool RankRequirementMet { get; }

		public bool CanPurchase { get; }

		public bool CanUpgrade { get; }

		public long GrossPerMinuteMinor { get; }

		public long UpkeepPerMinuteMinor { get; }

		public long NetPerMinuteMinor
		{
			get { return checked(GrossPerMinuteMinor - UpkeepPerMinuteMinor); }
		}

		public long InvestmentMinor { get; }

		public long NextUpgradeCostMinor { get; }

		public long PaybackMinutes { get; }
	}
}