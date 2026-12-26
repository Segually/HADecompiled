using UnityEngine;

public class AdvertsMax : MonoBehaviour
{
	private enum max_mode_t
	{
		lite = 0,
		full = 1
	}

	public static AdvertsMax Instance;

	private string interstitialAdUnitId = "f258a612797b6279";

	private string interstitialAdUnitId_LITE = "fa9e9e368f86e317";

	private string contentUrl = "https://play.google.com/store/apps/details?id=com.abstractsoft.hybridanimals";

	private static max_mode_t max_mode;

	private int interstitialRetryAttempt;

	public void Init()
	{
	}

	public void StartMax()
	{
		MaxSdkCallbacks.OnSdkInitializedEvent += delegate(MaxSdkBase.SdkConfiguration sdkConfiguration)
		{
			Debug.Log("MAX SDK initialized");
			if (max_mode == max_mode_t.full)
			{
				FacebookAdSettings.SetLDU();
				FacebookAdSettings.SetATE(sdkConfiguration);
			}
			AdvertControl.Instance.Sdk_initialized = true;
			InitializeInterstitialAds();
		};
		MaxSdkAndroid.SetSdkKey("LIzr3B0MEvn9206Pa76eNHtznkGbaED95_pNIlAPrd07iE1_qcu_QbpTQCaiVpQaKv1sXDSyT1LoS7A_na89uc");
		FullInit();
	}

	private void LiteInit()
	{
		max_mode = max_mode_t.lite;
		MaxSdkAndroid.InitializeSdk(new string[1] { interstitialAdUnitId_LITE });
	}

	private void FullInit()
	{
		max_mode = max_mode_t.full;
		MaxSdkAndroid.InitializeSdk(new string[1] { interstitialAdUnitId });
	}

	private void InitializeInterstitialAds()
	{
		MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnInterstitialLoadedEvent;
		MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterstitialLoadFailedEvent;
		MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += OnInterstitialDisplayedEvent;
		MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterstitialAdFailedToDisplayEvent;
		MaxSdkCallbacks.Interstitial.OnAdClickedEvent += OnInterstitialClickedEvent;
		MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += OnInterstitialHiddenEvent;
		AdvertControl.Instance.Interstitials_initialized = true;
		LoadInterstitial();
	}

	private void LoadInterstitial()
	{
		Debug.Log("Loading Interstitial...");
		string adUnitIdentifier = CurrentAdUnitId();
		MaxSdkAndroid.SetInterstitialExtraParameter(adUnitIdentifier, "content_url", contentUrl);
		MaxSdkAndroid.LoadInterstitial(adUnitIdentifier);
	}

	private void OnInterstitialLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
		Debug.Log("Interstitial loaded successfully");
		interstitialRetryAttempt = 0;
	}

	private void OnInterstitialLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
	{
		Debug.LogWarning(string.Format("Interstitial failed to load with error code: {0} and message: {1}", errorInfo.Code, errorInfo.Message));
		interstitialRetryAttempt++;
		Invoke("LoadInterstitial", (float)System.Math.Pow(2.0, Mathf.Min(6, interstitialRetryAttempt)));
	}

	private void OnInterstitialDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
		Debug.Log("Interstitial displayed");
	}

	private void OnInterstitialAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
	{
		Debug.LogWarning("Interstitial failed to display: " + errorInfo.Message);
		AdvertControl.Instance.OnInterstitialComplete(AdvertControl.Instance.showingRewardAdUsingInterstitial ? AdvertControl.ad_show_completion_state.SKIPPED : AdvertControl.ad_show_completion_state.unknown);
		LoadInterstitial();
	}

	private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
		Debug.Log("Interstitial clicked");
	}

	private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
		Debug.Log("Interstitial dismissed");
		AdvertControl.Instance.OnInterstitialComplete(AdvertControl.Instance.showingRewardAdUsingInterstitial ? AdvertControl.ad_show_completion_state.COMPLETED : AdvertControl.ad_show_completion_state.unknown);
		LoadInterstitial();
	}

	public bool TryShowInterstitial()
	{
		if (MaxSdkAndroid.IsInitialized())
		{
			Debug.Log("Attempting to show interstitial!");
			string adUnitIdentifier = CurrentAdUnitId();
			if (MaxSdkAndroid.IsInterstitialReady(adUnitIdentifier))
			{
				MaxSdkAndroid.ShowInterstitial(adUnitIdentifier);
				return true;
			}
			Debug.Log("Interstitial not ready yet. Will not show.");
		}
		else
		{
			Debug.Log("ShowInterstitial() failed - Max SDK not initialized...");
		}
		return false;
	}

	public void RelaunchPrivacyWindow()
	{
		if (!MaxSdkAndroid.IsInitialized())
		{
			Debug.Log("RelaunchPrivacyWindow() failed - Max SDK not initialized...");
			return;
		}
		if (MaxSdkAndroid.GetSdkConfiguration().ConsentFlowUserGeography == MaxSdkBase.ConsentFlowUserGeography.Gdpr)
		{
			MaxSdkAndroid.CmpService.ShowCmpForExistingUser(delegate
			{
			});
		}
		else
		{
			PopupControl.Instance.ShowMessage("Nothing to show!\n\n(Did not detect that you are in a special user geography, e.g. GDPR)", PopupControl.context.message);
		}
	}

	public void ShowMediationDebugger()
	{
		MaxSdkAndroid.ShowMediationDebugger();
	}

	private string CurrentAdUnitId()
	{
		return max_mode switch
		{
			max_mode_t.full => interstitialAdUnitId,
			max_mode_t.lite => interstitialAdUnitId_LITE,
			_ => "",
		};
	}
}
