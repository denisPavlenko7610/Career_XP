using System;
using System.Globalization;

namespace CareerXP
{
	public sealed class BusinessIncomeCommandHandler
	{
		private readonly GameState _state;
		private readonly ContentCatalog<BusinessDefinition> _businesses;

		public BusinessIncomeCommandHandler(GameState state, ContentCatalog<BusinessDefinition> businesses)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
		}

		public long Advance(int activeMilliseconds)
		{
			if (activeMilliseconds < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(activeMilliseconds), activeMilliseconds, "activeMilliseconds must not be negative");
			}

			GetRates(out long grossPerMinuteMinor, out long upkeepPerMinuteMinor);

			if (grossPerMinuteMinor == 0)
			{
				return 0;
			}

			long walletDeltaMinor = 0;
			int remaining = activeMilliseconds;

			while (remaining > 0)
			{
				int step = Math.Min(remaining, _state.BusinessIncome.MillisecondsToJournal);

				if (!_state.BusinessIncome.TryAccrue(
					step,
					grossPerMinuteMinor,
					upkeepPerMinuteMinor,
					_state.Character.Wallet,
					out BusinessIncomePayout payout))
				{
					break;
				}

				walletDeltaMinor = checked(walletDeltaMinor + payout.WalletDeltaMinor);

				if (payout.ClosesPeriod)
				{
					RecordPeriod(payout);
				}

				remaining -= step;
			}

			return walletDeltaMinor;
		}

		private void GetRates(out long grossPerMinuteMinor, out long upkeepPerMinuteMinor)
		{
			grossPerMinuteMinor = 0;
			upkeepPerMinuteMinor = 0;

			foreach (BusinessOwnershipSnapshot ownership in _state.Businesses.OwnedBusinesses)
			{
				if (ownership.OwnerId != BusinessSnapshot.PlayerOwnerId)
				{
					continue;
				}

				if (!_businesses.TryGet(ownership.BusinessId, out BusinessDefinition definition))
				{
					throw new InvalidOperationException("Owned business " + ownership.BusinessId.Value + " is missing from the catalog");
				}

				definition.GetAmountsPerMinute(ownership.Level, out long gross, out long upkeep);
				grossPerMinuteMinor = checked(grossPerMinuteMinor + gross);
				upkeepPerMinuteMinor = checked(upkeepPerMinuteMinor + upkeep);
			}
		}

		private void RecordPeriod(BusinessIncomePayout payout)
		{
			string period = payout.ClosedPeriod.ToString(CultureInfo.InvariantCulture);

			if (payout.PeriodGrossMinor > 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					"business.payout.income." + period,
					FinancialTransactionType.Income,
					"finance.journal.source.business_income",
					_state.Clock.TotalMinutes,
					payout.PeriodGrossMinor,
					payout.PeriodGrossMinor,
					0));
			}

			if (payout.PeriodUpkeepMinor > 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					"business.payout.expenses." + period,
					FinancialTransactionType.Expense,
					"finance.journal.source.business_expenses",
					_state.Clock.TotalMinutes,
					payout.PeriodUpkeepMinor,
					-payout.PeriodUpkeepMinor,
					0));
			}
		}
	}
}