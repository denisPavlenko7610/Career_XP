using CareerXP.Infrastructure.Advertising;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class UnavailableAdvertisingTests
	{
		[Test]
		public void ShowRewarded_WhenUnavailable_ReportsUnavailableOnce()
		{
			UnavailableAdvertising advertising = new UnavailableAdvertising();
			int callCount = 0;
			RewardedAdResult result = RewardedAdResult.Earned;

			advertising.ShowRewarded(value =>
			{
				callCount++;
				result = value;
			});

			Assert.AreEqual(1, callCount, "The callback must run exactly once.");
			Assert.AreEqual(RewardedAdResult.Unavailable, result, "An unavailable adapter must never report a reward.");
		}

		[Test]
		public void ShowRewarded_WithoutCallback_DoesNotThrow()
		{
			UnavailableAdvertising advertising = new UnavailableAdvertising();

			Assert.DoesNotThrow(() => advertising.ShowRewarded(null));
		}

		[Test]
		public void Adapter_WhenUnavailable_HasNoAdsOrPrivacyOptions()
		{
			UnavailableAdvertising advertising = new UnavailableAdvertising();
			advertising.Initialize();
			advertising.LoadRewarded();

			Assert.AreEqual(PortStatus.Unavailable, advertising.Status);
			Assert.IsFalse(advertising.CanShowRewarded, "No rewarded ad can be shown.");
			Assert.IsFalse(advertising.IsPrivacyOptionsRequired, "No privacy entry point is needed without ads.");
		}
	}
}
