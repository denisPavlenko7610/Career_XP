namespace CareerXP.Infrastructure.Purchases
{
	public sealed class UnavailablePurchases : IPurchasePort
	{
		public PortStatus Status
		{
			get { return PortStatus.Unavailable; }
		}
	}
}
