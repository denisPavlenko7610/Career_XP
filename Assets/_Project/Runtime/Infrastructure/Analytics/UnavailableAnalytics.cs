namespace CareerXP.Infrastructure.Analytics
{
	public sealed class UnavailableAnalytics : IAnalyticsPort
	{
		public PortStatus Status
		{
			get { return PortStatus.Unavailable; }
		}
	}
}
