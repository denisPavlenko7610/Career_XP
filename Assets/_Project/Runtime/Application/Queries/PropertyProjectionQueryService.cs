using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class PropertyProjectionQueryService
	{
		private readonly GameState _state;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly ContentCatalog<TransportDefinition> _transport;
		private readonly WorldMarket _market;

		public PropertyProjectionQueryService(
			GameState state,
			ContentCatalog<HousingDefinition> housing,
			ContentCatalog<TransportDefinition> transport,
			WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_housing = housing ?? throw new ArgumentNullException(nameof(housing));
			_transport = transport ?? throw new ArgumentNullException(nameof(transport));
			_market = market;
		}

		public PropertyProjection GetProjection()
		{
			HousingSnapshot housingState = _state.Housing.Capture();
			TransportSnapshot transportState = _state.Transport.Capture();
			long walletMinor = _state.Character.Wallet.Balance.Cents;
			long ownedHousingMaintenanceMinor = GetOwnedHousingMaintenance(housingState);
			long activeTransportMaintenanceMinor = GetActiveTransportMaintenance(transportState);
			long currentMonthlyExpensesMinor = checked(
				housingState.MonthlyRentMinor
				+ ownedHousingMaintenanceMinor
				+ activeTransportMaintenanceMinor);
			int currentHousingEffectBps = GetActiveHousingEffect(housingState);
			int currentTransportEffectBps = GetActiveTransportEffect(transportState);
			List<HousingOptionProjection> housingOptions = new List<HousingOptionProjection>(_housing.Count);
			List<TransportOptionProjection> transportOptions = new List<TransportOptionProjection>(_transport.Count);

			foreach (HousingDefinition definition in _housing.All)
			{
				bool isOwned = housingState.Owns(definition.Id);
				bool isActive = housingState.ActiveHousingId == definition.Id;
				bool canActivate = CanActivateHousing(definition, isOwned, isActive, walletMinor);
				bool canPurchase = definition.OwnershipType == HousingOwnershipType.Purchase
					&& !isOwned
					&& walletMinor >= definition.PurchaseMinor;
				long monthlyCostMinor = GetHousingMonthlyCost(definition);
				long projectedMonthlyExpensesMinor = GetMonthlyExpensesAfterHousingChange(
					definition,
					isOwned,
					ownedHousingMaintenanceMinor,
					activeTransportMaintenanceMinor);
				long projectedMonthlyExpensesAfterSaleMinor = GetMonthlyExpensesAfterHousingSale(
					definition,
					isOwned,
					housingState,
					ownedHousingMaintenanceMinor,
					activeTransportMaintenanceMinor);

				housingOptions.Add(new HousingOptionProjection(
					definition,
					isOwned,
					isActive,
					canActivate,
					canPurchase,
					isOwned,
					GetHousingEffect(definition),
					monthlyCostMinor,
					projectedMonthlyExpensesMinor,
					projectedMonthlyExpensesAfterSaleMinor,
					ItemEraNameResolver.Resolve(_market, definition.Id, definition.NameKey, _state.Clock.TotalMinutes)));
			}

			foreach (TransportDefinition definition in _transport.All)
			{
				bool isActive = transportState.ActiveTransportId.HasValue
					&& transportState.ActiveTransportId.Value == definition.Id;
				bool canPurchase = !transportState.ActiveTransportId.HasValue && walletMinor >= definition.PriceMinor;
				long projectedMonthlyExpensesMinor = checked(
					currentMonthlyExpensesMinor
					- activeTransportMaintenanceMinor
					+ definition.MaintenanceMinorMonthly);
				long projectedMonthlyExpensesAfterSaleMinor = isActive
					? currentMonthlyExpensesMinor - definition.MaintenanceMinorMonthly
					: currentMonthlyExpensesMinor;

				transportOptions.Add(new TransportOptionProjection(
					definition,
					isActive,
					canPurchase,
					isActive,
					projectedMonthlyExpensesMinor,
					projectedMonthlyExpensesAfterSaleMinor,
					ItemEraNameResolver.Resolve(_market, definition.Id, definition.NameKey, _state.Clock.TotalMinutes)));
			}

			return new PropertyProjection(
				currentMonthlyExpensesMinor,
				currentHousingEffectBps,
				currentTransportEffectBps,
				housingOptions,
				transportOptions);
		}

		private long GetOwnedHousingMaintenance(HousingSnapshot housingState)
		{
			long totalMinor = 0;

			foreach (ContentId housingId in housingState.OwnedHousingIds)
			{
				if (_housing.TryGet(housingId, out HousingDefinition definition))
				{
					totalMinor = checked(totalMinor + definition.MaintenanceMinorMonthly);
				}
			}

			return totalMinor;
		}

		private long GetActiveTransportMaintenance(TransportSnapshot transportState)
		{
			if (!transportState.ActiveTransportId.HasValue
				|| !_transport.TryGet(transportState.ActiveTransportId.Value, out TransportDefinition definition))
			{
				return 0;
			}

			return definition.MaintenanceMinorMonthly;
		}

		private int GetActiveHousingEffect(HousingSnapshot housingState)
		{
			return _housing.TryGet(housingState.ActiveHousingId, out HousingDefinition definition)
				? GetHousingEffect(definition)
				: 0;
		}

		private int GetActiveTransportEffect(TransportSnapshot transportState)
		{
			if (!transportState.ActiveTransportId.HasValue
				|| !_transport.TryGet(transportState.ActiveTransportId.Value, out TransportDefinition definition))
			{
				return 0;
			}

			return definition.TravelTimeReductionBps;
		}

		private static bool CanActivateHousing(
			HousingDefinition definition,
			bool isOwned,
			bool isActive,
			long walletMinor)
		{
			if (isActive)
			{
				return false;
			}

			switch (definition.OwnershipType)
			{
				case HousingOwnershipType.Free:
					return true;
				case HousingOwnershipType.Rental:
					return walletMinor >= definition.RentMinorMonthly;
				case HousingOwnershipType.Purchase:
					return isOwned;
				default:
					return false;
			}
		}

		private static int GetHousingEffect(HousingDefinition definition)
		{
			return Math.Min(definition.Comfort * 20, 2000);
		}

		private static long GetHousingMonthlyCost(HousingDefinition definition)
		{
			return definition.OwnershipType == HousingOwnershipType.Rental
				? definition.RentMinorMonthly
				: definition.MaintenanceMinorMonthly;
		}

		private long GetMonthlyExpensesAfterHousingChange(
			HousingDefinition definition,
			bool isOwned,
			long ownedHousingMaintenanceMinor,
			long activeTransportMaintenanceMinor)
		{
			long projectedOwnedMaintenanceMinor = ownedHousingMaintenanceMinor;

			if (definition.OwnershipType == HousingOwnershipType.Purchase && !isOwned)
			{
				projectedOwnedMaintenanceMinor = checked(projectedOwnedMaintenanceMinor + definition.MaintenanceMinorMonthly);
			}

			long projectedRentMinor = definition.OwnershipType == HousingOwnershipType.Rental
				? definition.RentMinorMonthly
				: 0;

			return checked(projectedRentMinor + projectedOwnedMaintenanceMinor + activeTransportMaintenanceMinor);
		}

		private long GetMonthlyExpensesAfterHousingSale(
			HousingDefinition definition,
			bool isOwned,
			HousingSnapshot housingState,
			long ownedHousingMaintenanceMinor,
			long activeTransportMaintenanceMinor)
		{
			if (!isOwned)
			{
				return checked(housingState.MonthlyRentMinor + ownedHousingMaintenanceMinor + activeTransportMaintenanceMinor);
			}

			long ownedMaintenanceAfterSaleMinor = ownedHousingMaintenanceMinor - definition.MaintenanceMinorMonthly;
			long rentAfterSaleMinor = housingState.ActiveHousingId == definition.Id ? 0 : housingState.MonthlyRentMinor;

			return checked(rentAfterSaleMinor + ownedMaintenanceAfterSaleMinor + activeTransportMaintenanceMinor);
		}
	}
}