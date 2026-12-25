namespace CareerXP
{
	public readonly struct BusinessIncomePayout
	{
		internal BusinessIncomePayout(
			long walletDeltaMinor,
			bool closesPeriod,
			long closedPeriod,
			long periodGrossMinor,
			long periodUpkeepMinor)
		{
			WalletDeltaMinor = walletDeltaMinor;
			ClosesPeriod = closesPeriod;
			ClosedPeriod = closedPeriod;
			PeriodGrossMinor = periodGrossMinor;
			PeriodUpkeepMinor = periodUpkeepMinor;
		}

		public long WalletDeltaMinor { get; }

		public bool ClosesPeriod { get; }

		public long ClosedPeriod { get; }

		public long PeriodGrossMinor { get; }

		public long PeriodUpkeepMinor { get; }
	}
}