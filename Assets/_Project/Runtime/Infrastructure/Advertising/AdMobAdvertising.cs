#if UNITY_ANDROID
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace CareerXP.Infrastructure.Advertising
{
	public sealed class AdMobAdvertising : IAdvertisingPort
	{
		private const float ReloadDelaySeconds = 30f;

		private RewardedAd _rewardedAd;
		private Action<RewardedAdResult> _showCallback;
		private bool _earned;
		private bool _initializeRequested;
		private bool _sdkInitializeRequested;
		private bool _sdkReady;
		private bool _loading;

		private static string RewardedUnitId
		{
			get { return Debug.isDebugBuild ? AdMobUnitIds.TestRewarded : AdMobUnitIds.ReleaseRewarded; }
		}

		public PortStatus Status
		{
			get { return _sdkReady && ConsentInformation.CanRequestAds() ? PortStatus.Available : PortStatus.Unavailable; }
		}

		public bool CanShowRewarded
		{
			get { return Status == PortStatus.Available && _rewardedAd != null && _rewardedAd.CanShowAd(); }
		}

		public bool IsPrivacyOptionsRequired
		{
			get { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
		}

		public void Initialize()
		{
			if (_initializeRequested)
			{
				return;
			}

			_initializeRequested = true;
			MobileAdsEventExecutor.Initialize();
			ConsentInformation.Update(
				new ConsentRequestParameters(),
				error => MobileAdsEventExecutor.ExecuteInUpdate(() => OnConsentInfoUpdated(error)));
		}

		public void LoadRewarded()
		{
			if (!_sdkReady || _loading || string.IsNullOrEmpty(RewardedUnitId) || !ConsentInformation.CanRequestAds())
			{
				return;
			}

			if (_rewardedAd != null && _rewardedAd.CanShowAd())
			{
				return;
			}

			DestroyAd();
			_loading = true;
			RewardedAd.Load(
				RewardedUnitId,
				new AdRequest(),
				(ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdLoaded(ad, error)));
		}

		public void ShowRewarded(Action<RewardedAdResult> onCompleted)
		{
			if (onCompleted == null)
			{
				return;
			}

			if (_showCallback != null || !CanShowRewarded)
			{
				onCompleted(RewardedAdResult.Unavailable);
				LoadRewarded();

				return;
			}

			_earned = false;
			_showCallback = onCompleted;
			_rewardedAd.Show(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => _earned = true));
		}

		public void ShowPrivacyOptions()
		{
			if (!IsPrivacyOptionsRequired)
			{
				return;
			}

			ConsentForm.ShowPrivacyOptionsForm(formError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
			{
				if (formError != null)
				{
					Debug.LogWarning("Privacy options form failed: " + formError.Message);
				}

				InitializeSdkOrLoadRewarded();
			}));
		}

		private void OnConsentInfoUpdated(FormError updateError)
		{
			if (updateError != null)
			{
				Debug.LogWarning("Consent info update failed: " + updateError.Message);
			}

			ConsentForm.LoadAndShowConsentFormIfRequired(formError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
			{
				if (formError != null)
				{
					Debug.LogWarning("Consent form failed: " + formError.Message);
				}

				InitializeSdkOrLoadRewarded();
			}));
		}

		private void InitializeSdkOrLoadRewarded()
		{
			if (!ConsentInformation.CanRequestAds())
			{
				return;
			}

			if (_sdkReady)
			{
				LoadRewarded();

				return;
			}

			if (_sdkInitializeRequested)
			{
				return;
			}

			_sdkInitializeRequested = true;
			MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(OnSdkInitialized));
		}

		private void OnSdkInitialized()
		{
			_sdkReady = true;
			LoadRewarded();
		}

		private void OnAdLoaded(RewardedAd ad, LoadAdError error)
		{
			_loading = false;

			if (error != null || ad == null)
			{
				Debug.LogWarning("Rewarded ad failed to load: " + (error == null ? "no ad" : error.GetMessage()));
				ReloadAfterDelayAsync();

				return;
			}

			_rewardedAd = ad;
			_rewardedAd.OnAdFullScreenContentClosed +=
				() => MobileAdsEventExecutor.ExecuteInUpdate(() => FinishShow(_earned ? RewardedAdResult.Earned : RewardedAdResult.Dismissed));
			_rewardedAd.OnAdFullScreenContentFailed +=
				_ => MobileAdsEventExecutor.ExecuteInUpdate(() => FinishShow(RewardedAdResult.Failed));
		}

		private void FinishShow(RewardedAdResult result)
		{
			Action<RewardedAdResult> callback = _showCallback;
			_showCallback = null;
			_earned = false;
			DestroyAd();
			LoadRewarded();

			if (callback != null)
			{
				callback(result);
			}
		}

		private void DestroyAd()
		{
			if (_rewardedAd != null)
			{
				_rewardedAd.Destroy();
			}

			_rewardedAd = null;
		}

		private async void ReloadAfterDelayAsync()
		{
			try
			{
				await Awaitable.WaitForSecondsAsync(ReloadDelaySeconds);
				LoadRewarded();
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}
	}
}
#endif
