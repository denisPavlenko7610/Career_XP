using System;

namespace CareerXP.Infrastructure.Advertising
{
	public sealed class UnavailableAdvertising : IAdvertisingPort
	{
		public PortStatus Status
		{
			get { return PortStatus.Unavailable; }
		}

		public bool CanShowRewarded
		{
			get { return false; }
		}

		public bool IsPrivacyOptionsRequired
		{
			get { return false; }
		}

		public void Initialize()
		{
		}

		public void LoadRewarded()
		{
		}

		public void ShowRewarded(Action<RewardedAdResult> onCompleted)
		{
			if (onCompleted == null)
			{
				return;
			}

			onCompleted(RewardedAdResult.Unavailable);
		}

		public void ShowPrivacyOptions()
		{
		}
	}
}
