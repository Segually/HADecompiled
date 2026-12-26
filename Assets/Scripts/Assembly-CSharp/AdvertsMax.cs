using UnityEngine;

public class AdvertsMax : MonoBehaviour
{
	private enum max_mode_t
	{
		lite = 0,
		full = 1
	}

	public static AdvertsMax Instance;

	private string interstitialAdUnitId;

	private string interstitialAdUnitId_LITE;

	private string contentUrl;

	private static max_mode_t max_mode;

	private int interstitialRetryAttempt;

	public void Init()
	{
	}

	public void StartMax()
	{
	}

	private void LiteInit()
	{
	}

	private void FullInit()
	{
	}

	private void InitializeInterstitialAds()
	{
	}

	private void LoadInterstitial()
	{
	}

	private void OnInterstitialLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
	}

	private void OnInterstitialLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
	{
	}

	private void OnInterstitialDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
	}

	private void OnInterstitialAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
	{
	}

	private void OnInterstitialClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
	}

	private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
	{
	}

	public bool TryShowInterstitial()
	{
		return false;
	}

	public void RelaunchPrivacyWindow()
	{
	}

	public void ShowMediationDebugger()
	{
	}
}
