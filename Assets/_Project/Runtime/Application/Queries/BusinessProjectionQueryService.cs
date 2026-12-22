using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class BusinessProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<BusinessDefinition> _businesses;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;

		public BusinessProjectionQueryService(
			GameState state,
			ContentCatalog<BusinessDefinition> businesses,
			ContentCatalog<CareerRankDefinition> ranks)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
		}

		public BusinessProjection GetProjection()
		{
			CareerRankDefinition currentRank = _ranks.Get(_state.Career.CurrentRankId);
			BusinessSnapshot ownershipSnapshot = _state.Businesses.Capture();
			long walletMinor = _state.Character.Wallet.Balance.Cents;
			long ownedGrossMonthlyMinor = 0;
			long ownedUpkeepMonthlyMinor = 0;
			int ownedCount = 0;
			List<BusinessOptionProjection> options = new List<BusinessOptionProjection>(_businesses.Count);

			foreach (BusinessDefinition definition in _businesses.All)
			{
				if (!_ranks.TryGet(definition.RequiredRankId, out CareerRankDefinition requiredRank))
				{
					throw new InvalidOperationException("Business " + definition.Id.Value + " references a missing career rank");
				}

				bool hasOwnership = ownershipSnapshot.TryGet(definition.Id, out BusinessOwnershipSnapshot ownership);
				bool isOwnedByPlayer = hasOwnership && ownership.OwnerId == BusinessSnapshot.PlayerOwnerId;
				bool isUnavailable = hasOwnership && !isOwnedByPlayer;
				int currentLevel = isOwnedByPlayer ? ownership.Level : 0;
				int forecastLevel = isOwnedByPlayer ? currentLevel : 1;
				definition.GetMonthlyAmounts(forecastLevel, out long grossMonthlyMinor, out long upkeepMonthlyMinor);
				long investmentMinor = definition.SetupCostMinor;
				long nextUpgradeCostMinor = 0;

				if (isOwnedByPlayer)
				{
					ownedGrossMonthlyMinor = checked(ownedGrossMonthlyMinor + grossMonthlyMinor);
					ownedUpkeepMonthlyMinor = checked(ownedUpkeepMonthlyMinor + upkeepMonthlyMinor);
					ownedCount = checked(ownedCount + 1);

					for (int targetLevel = 2; targetLevel <= currentLevel; targetLevel++)
					{
						investmentMinor = checked(investmentMinor + definition.GetUpgradeCostMinor(targetLevel));
					}

					if (currentLevel < definition.MaxLevel)
					{
						nextUpgradeCostMinor = definition.GetUpgradeCostMinor(currentLevel + 1);
					}
				}

				bool rankRequirementMet = currentRank.Rank >= requiredRank.Rank;
				bool canPurchase = !hasOwnership
					&& rankRequirementMet
					&& walletMinor >= definition.SetupCostMinor;
				bool canUpgrade = isOwnedByPlayer
					&& currentLevel < definition.MaxLevel
					&& walletMinor >= nextUpgradeCostMinor;
				long paybackMonths = CalculatePaybackMonths(investmentMinor, grossMonthlyMinor - upkeepMonthlyMinor);

				options.Add(new BusinessOptionProjection(
					definition,
					isOwnedByPlayer,
					isUnavailable,
					currentLevel,
					forecastLevel,
					requiredRank.NameKey,
					requiredRank.Rank,
					rankRequirementMet,
					canPurchase,
					canUpgrade,
					grossMonthlyMinor,
					upkeepMonthlyMinor,
					investmentMinor,
					nextUpgradeCostMinor,
					paybackMonths));
			}

			return new BusinessProjection(
				currentRank.NameKey,
				currentRank.Rank,
				ownedCount,
				ownedGrossMonthlyMinor,
				ownedUpkeepMonthlyMinor,
				options);
		}

		private static long CalculatePaybackMonths(long investmentMinor, long netMonthlyMinor)
		{
			if (investmentMinor == 0 || netMonthlyMinor <= 0)
			{
				return 0;
			}

			long wholeMonths = investmentMinor / netMonthlyMinor;
			long remainingMinor = investmentMinor % netMonthlyMinor;

			return remainingMinor == 0 ? wholeMonths : checked(wholeMonths + 1);
		}
	}
}