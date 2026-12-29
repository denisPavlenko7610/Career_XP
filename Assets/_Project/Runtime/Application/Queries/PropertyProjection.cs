using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class PropertyProjection
	{
		private readonly IReadOnlyList<HousingOptionProjection> _housing;
		private readonly IReadOnlyList<TransportOptionProjection> _transport;

		internal PropertyProjection(
			long currentMonthlyExpensesMinor,
			int currentHousingEffectBps,
			int currentTransportEffectBps,
			IEnumerable<HousingOptionProjection> housing,
			IEnumerable<TransportOptionProjection> transport)
		{
			if (currentMonthlyExpensesMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentMonthlyExpensesMinor));
			}

			if (housing == null)
			{
				throw new ArgumentNullException(nameof(housing));
			}

			if (transport == null)
			{
				throw new ArgumentNullException(nameof(transport));
			}

			CurrentMonthlyExpensesMinor = currentMonthlyExpensesMinor;
			CurrentHousingEffectBps = currentHousingEffectBps;
			CurrentTransportEffectBps = currentTransportEffectBps;
			_housing = new List<HousingOptionProjection>(housing).AsReadOnly();
			_transport = new List<TransportOptionProjection>(transport).AsReadOnly();
		}

		public long CurrentMonthlyExpensesMinor { get; }

		public int CurrentHousingEffectBps { get; }

		public int CurrentTransportEffectBps { get; }

		public IReadOnlyList<HousingOptionProjection> Housing
		{
			get { return _housing; }
		}

		public IReadOnlyList<TransportOptionProjection> Transport
		{
			get { return _transport; }
		}
	}

	public sealed class HousingOptionProjection
	{
		internal HousingOptionProjection(
			HousingDefinition definition,
			bool isOwned,
			bool isActive,
			bool canActivate,
			bool canPurchase,
			bool canSell,
			int effectBps,
			long monthlyCostMinor,
			long projectedMonthlyExpensesMinor,
			long projectedMonthlyExpensesAfterSaleMinor,
			string nameKey = null)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			NameKey = nameKey ?? definition.NameKey;
			IsOwned = isOwned;
			IsActive = isActive;
			CanActivate = canActivate;
			CanPurchase = canPurchase;
			CanSell = canSell;
			EffectBps = effectBps;
			MonthlyCostMinor = monthlyCostMinor;
			ProjectedMonthlyExpensesMinor = projectedMonthlyExpensesMinor;
			ProjectedMonthlyExpensesAfterSaleMinor = projectedMonthlyExpensesAfterSaleMinor;
		}

		public HousingDefinition Definition { get; }

		public string NameKey { get; }

		public bool IsOwned { get; }

		public bool IsActive { get; }

		public bool CanActivate { get; }

		public bool CanPurchase { get; }

		public bool CanSell { get; }

		public int EffectBps { get; }

		public long MonthlyCostMinor { get; }

		public long ProjectedMonthlyExpensesMinor { get; }

		public long ProjectedMonthlyExpensesAfterSaleMinor { get; }
	}

	public sealed class TransportOptionProjection
	{
		internal TransportOptionProjection(
			TransportDefinition definition,
			bool isActive,
			bool canPurchase,
			bool canSell,
			long projectedMonthlyExpensesMinor,
			long projectedMonthlyExpensesAfterSaleMinor,
			string nameKey = null)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			NameKey = nameKey ?? definition.NameKey;
			IsActive = isActive;
			CanPurchase = canPurchase;
			CanSell = canSell;
			ProjectedMonthlyExpensesMinor = projectedMonthlyExpensesMinor;
			ProjectedMonthlyExpensesAfterSaleMinor = projectedMonthlyExpensesAfterSaleMinor;
		}

		public TransportDefinition Definition { get; }

		public string NameKey { get; }

		public bool IsActive { get; }

		public bool CanPurchase { get; }

		public bool CanSell { get; }

		public long ProjectedMonthlyExpensesMinor { get; }

		public long ProjectedMonthlyExpensesAfterSaleMinor { get; }
	}
}