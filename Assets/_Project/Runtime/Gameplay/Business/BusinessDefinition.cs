using System;

namespace CareerXP
{
	public sealed class BusinessDefinition : IContentDefinition
	{
		public BusinessDefinition(
			ContentId id,
			string nameKey,
			long setupCostMinor,
			long grossMonthlyMinor,
			long upkeepMonthlyMinor,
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

			GrossMonthlyMinor = DefinitionGuard.NotNegative(id, "grossMonthlyMinor", grossMonthlyMinor);

			if (GrossMonthlyMinor == 0)
			{
				throw DefinitionGuard.Fail(id, "grossMonthlyMinor", "must be positive");
			}

			UpkeepMonthlyMinor = DefinitionGuard.NotNegative(id, "upkeepMonthlyMinor", upkeepMonthlyMinor);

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

		public long GrossMonthlyMinor { get; }

		public long UpkeepMonthlyMinor { get; }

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

		public void GetMonthlyAmounts(int level, out long grossMonthlyMinor, out long upkeepMonthlyMinor)
		{
			if (level < 1 || level > MaxLevel)
			{
				throw new ArgumentOutOfRangeException(nameof(level), level, "level must be between 1 and maxLevel");
			}

			grossMonthlyMinor = GrossMonthlyMinor;
			upkeepMonthlyMinor = UpkeepMonthlyMinor;

			for (int currentLevel = 1; currentLevel < level; currentLevel++)
			{
				grossMonthlyMinor = ApplyLevelGrowth(grossMonthlyMinor);
				upkeepMonthlyMinor = ApplyLevelGrowth(upkeepMonthlyMinor);
			}

			long maximumNetMonthlyMinor = GetMaximumNetMonthlyMinor();

			if (grossMonthlyMinor - upkeepMonthlyMinor > maximumNetMonthlyMinor)
			{
				grossMonthlyMinor = checked(upkeepMonthlyMinor + maximumNetMonthlyMinor);
			}
		}

		private long ApplyLevelGrowth(long monthlyAmountMinor)
		{
			decimal growthMultiplier = (10000m + IncomeGrowthBpsPerLevel) / 10000m;
			decimal grownAmount = monthlyAmountMinor * growthMultiplier;

			return checked((long)Math.Round(grownAmount, MidpointRounding.AwayFromZero));
		}

		private long GetMaximumNetMonthlyMinor()
		{
			decimal cap = (decimal)SetupCostMinor * MaxNetReturnBps / 10000m;

			return checked((long)Math.Round(cap, MidpointRounding.AwayFromZero));
		}
	}
}