using System;

namespace CareerXP
{
	public sealed class BusinessIncomeState
	{
		public const int RatePeriodMilliseconds = 60000;
		public const int JournalPeriodMilliseconds = 300000;

		private BusinessIncomeSnapshot _snapshot = BusinessIncomeSnapshot.Empty;

		public int MillisecondsToJournal
		{
			get { return JournalPeriodMilliseconds - _snapshot.ElapsedMilliseconds; }
		}

		public BusinessIncomeSnapshot Capture()
		{
			return _snapshot;
		}

		public void Restore(BusinessIncomeSnapshot snapshot)
		{
			_snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
		}

		public bool TryAccrue(
			int milliseconds,
			long grossPerMinuteMinor,
			long upkeepPerMinuteMinor,
			Wallet wallet,
			out BusinessIncomePayout payout)
		{
			if (milliseconds <= 0 || milliseconds > MillisecondsToJournal)
			{
				throw new ArgumentOutOfRangeException(nameof(milliseconds), milliseconds, "milliseconds must stay inside the current journal period");
			}

			if (upkeepPerMinuteMinor < 0 || grossPerMinuteMinor < upkeepPerMinuteMinor)
			{
				throw new ArgumentOutOfRangeException(nameof(upkeepPerMinuteMinor), upkeepPerMinuteMinor, "upkeep must be between zero and the gross income");
			}

			if (wallet == null)
			{
				throw new ArgumentNullException(nameof(wallet));
			}

			long grossUnits = checked(_snapshot.GrossUnits + grossPerMinuteMinor * milliseconds);
			long upkeepUnits = checked(_snapshot.UpkeepUnits + upkeepPerMinuteMinor * milliseconds);
			long paidBeforeMinor = (_snapshot.GrossUnits - _snapshot.UpkeepUnits) / RatePeriodMilliseconds;
			long paidMinor = (grossUnits - upkeepUnits) / RatePeriodMilliseconds;
			long walletDeltaMinor = paidMinor - paidBeforeMinor;

			if (walletDeltaMinor > 0 && !wallet.TryDeposit(Money.FromCents(walletDeltaMinor)))
			{
				payout = default;

				return false;
			}

			if (milliseconds < MillisecondsToJournal)
			{
				_snapshot = new BusinessIncomeSnapshot(
					_snapshot.ClosedPeriods,
					_snapshot.ElapsedMilliseconds + milliseconds,
					grossUnits,
					upkeepUnits);
				payout = new BusinessIncomePayout(walletDeltaMinor, false, 0, 0, 0);

				return true;
			}

			long upkeepMinor = upkeepUnits / RatePeriodMilliseconds;
			long grossMinor = checked(paidMinor + upkeepMinor);
			long closedPeriods = checked(_snapshot.ClosedPeriods + 1);
			long carriedUnits = grossUnits - upkeepUnits - paidMinor * RatePeriodMilliseconds;
			_snapshot = new BusinessIncomeSnapshot(closedPeriods, 0, carriedUnits, 0);
			payout = new BusinessIncomePayout(walletDeltaMinor, true, closedPeriods, grossMinor, upkeepMinor);

			return true;
		}
	}
}