using System;

namespace CareerXP
{
	public interface IAdvertisingPort
	{
		PortStatus Status { get; }

		bool CanShowRewarded { get; }

		bool IsPrivacyOptionsRequired { get; }

		void Initialize();

		void LoadRewarded();

		void ShowRewarded(Action<RewardedAdResult> onCompleted);

		void ShowPrivacyOptions();
	}
}
