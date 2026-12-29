using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class BusinessProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<BusinessDefinition> _businesses;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly WorldMarket _market;

		public BusinessProjectionQueryService(
			GameState state,
			ContentCatalog<BusinessDefinition> businesses,
			ContentCatalog<CareerRankDefinition> ranks,
			WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_market = market;
		}

		public BusinessProjection GetProjection()
		{
			CareerRankDefinition currentRank = _ranks.Get(_state.Career.CurrentRankId);
			BusinessSnapshot ownershipSnapshot = _state.Businesses.Capture();
			long walletMinor = _state.Character.Wallet.Balance.Cents;
			long ownedGrossPerMinuteMinor = 0;
			long ownedUpkeepPerMinuteMinor = 0;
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
				definition.GetAmountsPerMinute(forecastLevel, out long grossPerMinuteMinor, out long upkeepPerMinuteMinor);
				long investmentMinor = definition.SetupCostMinor;
				long nextUpgradeCostMinor = 0;

				if (isOwnedByPlayer)
				{
					ownedGrossPerMinuteMinor = checked(ownedGrossPerMinuteMinor + grossPerMinuteMinor);
					ownedUpkeepPerMinuteMinor = checked(ownedUpkeepPerMinuteMinor + upkeepPerMinuteMinor);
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
				long paybackMinutes = CalculatePaybackMinutes(investmentMinor, grossPerMinuteMinor - upkeepPerMinuteMinor);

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
					grossPerMinuteMinor,
					upkeepPerMinuteMinor,
					investmentMinor,
					nextUpgradeCostMinor,
					paybackMinutes,
					ItemEraNameResolver.Resolve(_market, definition.Id, definition.NameKey, _state.Clock.TotalMinutes)));
			}

			return new BusinessProjection(
				currentRank.NameKey,
				currentRank.Rank,
				ownedCount,
				ownedGrossPerMinuteMinor,
				ownedUpkeepPerMinuteMinor,
				options);
		}

		private static long CalculatePaybackMinutes(long investmentMinor, long netPerMinuteMinor)
		{
			if (investmentMinor == 0 || netPerMinuteMinor <= 0)
			{
				return 0;
			}

			long wholeMinutes = investmentMinor / netPerMinuteMinor;
			long remainingMinor = investmentMinor % netPerMinuteMinor;

			return remainingMinor == 0 ? wholeMinutes : checked(wholeMinutes + 1);
		}
	}
}