using System;

namespace CareerXP
{
	public sealed class BusinessDefinition : IContentDefinition
	{
		public BusinessDefinition(
			ContentId id,
			string nameKey,
			long setupCostMinor,
			long grossPerMinuteMinor,
			long upkeepPerMinuteMinor,
			ContentId requiredRankId,
			int maxLevel,
			long upgradeBaseCostMinor,
			int incomeGrowthBpsPerLevel,
			int maxNetReturnBps)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			SetupCostMinor = DefinitionGuard.NotNegative(id, "setupCostMinor", setupCostMinor);

			if (SetupCostMinor == 0)
			{
				throw DefinitionGuard.Fail(id, "setupCostMinor", "must be positive");
			}

			GrossPerMinuteMinor = DefinitionGuard.NotNegative(id, "grossPerMinuteMinor", grossPerMinuteMinor);

			if (GrossPerMinuteMinor == 0)
			{
				throw DefinitionGuard.Fail(id, "grossPerMinuteMinor", "must be positive");
			}

			UpkeepPerMinuteMinor = DefinitionGuard.NotNegative(id, "upkeepPerMinuteMinor", upkeepPerMinuteMinor);

			if (UpkeepPerMinuteMinor >= GrossPerMinuteMinor)
			{
				throw DefinitionGuard.Fail(id, "upkeepPerMinuteMinor", "must be less than grossPerMinuteMinor");
			}

			if (!requiredRankId.IsValid)
			{
				throw DefinitionGuard.Fail(id, "requiredRankId", "is missing or invalid");
			}

			RequiredRankId = requiredRankId;
			MaxLevel = DefinitionGuard.Positive(id, "maxLevel", maxLevel);
			UpgradeBaseCostMinor = DefinitionGuard.NotNegative(id, "upgradeBaseCostMinor", upgradeBaseCostMinor);

			if (UpgradeBaseCostMinor == 0)
			{
				throw DefinitionGuard.Fail(id, "upgradeBaseCostMinor", "must be positive");
			}

			IncomeGrowthBpsPerLevel = DefinitionGuard.Positive(id, "incomeGrowthBpsPerLevel", incomeGrowthBpsPerLevel);

			if (IncomeGrowthBpsPerLevel > 10000)
			{
				throw DefinitionGuard.Fail(id, "incomeGrowthBpsPerLevel", "must not exceed 10000");
			}

			if (maxNetReturnBps < 300 || maxNetReturnBps > 700)
			{
				throw DefinitionGuard.Fail(id, "maxNetReturnBps", "must be between 300 and 700");
			}

			MaxNetReturnBps = maxNetReturnBps;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long SetupCostMinor { get; }

		public long GrossPerMinuteMinor { get; }

		public long UpkeepPerMinuteMinor { get; }

		public ContentId RequiredRankId { get; }

		public int MaxLevel { get; }

		public long UpgradeBaseCostMinor { get; }

		public int IncomeGrowthBpsPerLevel { get; }

		public int MaxNetReturnBps { get; }

		public long GetUpgradeCostMinor(int targetLevel)
		{
			if (targetLevel <= 1 || targetLevel > MaxLevel)
			{
				throw new ArgumentOutOfRangeException(nameof(targetLevel), targetLevel, "targetLevel must be between 2 and maxLevel");
			}

			return checked(UpgradeBaseCostMinor * targetLevel);
		}

		public void GetAmountsPerMinute(int level, out long grossPerMinuteMinor, out long upkeepPerMinuteMinor)
		{
			if (level < 1 || level > MaxLevel)
			{
				throw new ArgumentOutOfRangeException(nameof(level), level, "level must be between 1 and maxLevel");
			}

			grossPerMinuteMinor = GrossPerMinuteMinor;
			upkeepPerMinuteMinor = UpkeepPerMinuteMinor;

			for (int currentLevel = 1; currentLevel < level; currentLevel++)
			{
				grossPerMinuteMinor = ApplyLevelGrowth(grossPerMinuteMinor);
				upkeepPerMinuteMinor = ApplyLevelGrowth(upkeepPerMinuteMinor);
			}

			long maximumNetPerMinuteMinor = GetMaximumNetPerMinuteMinor();

			if (grossPerMinuteMinor - upkeepPerMinuteMinor > maximumNetPerMinuteMinor)
			{
				grossPerMinuteMinor = checked(upkeepPerMinuteMinor + maximumNetPerMinuteMinor);
			}
		}

		private long ApplyLevelGrowth(long amountMinor)
		{
			decimal growthMultiplier = (10000m + IncomeGrowthBpsPerLevel) / 10000m;
			decimal grownAmount = amountMinor * growthMultiplier;

			return checked((long)Math.Round(grownAmount, MidpointRounding.AwayFromZero));
		}

		private long GetMaximumNetPerMinuteMinor()
		{
			decimal cap = (decimal)SetupCostMinor * MaxNetReturnBps / 10000m;

			return checked((long)Math.Round(cap, MidpointRounding.AwayFromZero));
		}
	}
}