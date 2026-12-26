using UnityEngine;
using System.Collections;
using System.Diagnostics;

public class AdvertControl : MonoBehaviour
{
	private enum launch_progress_t
	{
		launching = 0,
		failed = 1,
		launch_succeed = 2
	}

	private enum interstitial_state_t
	{
		none = 0,
		loading = 1,
		ready_to_show = 2,
		failed_try_again = 3
	}

	public enum ad_context
	{
		unknown = 0,
		on_breeder = 1,
		FORCED = 2,
		reward = 3
	}


	public static AdvertControl Instance;

	public bool showingRewardAdUsingInterstitial;

	public int ADS_num_rebreeds;

	public void OnInterstitialComplete(ad_show_completion_state showCompletionState)
	{
		if (!showingRewardAdUsingInterstitial)
		{
			if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Game")
			{
				if (PoolGameControl.Instance != null)
				{
					PoolGameControl.Instance.AdFinished();
				}
				else if (KaraokeControl.Instance != null)
				{
					KaraokeControl.Instance.AdFinished();
				}
			}
			PopupControl.Instance.HideAll();
			return;
		}
		switch (showCompletionState)
		{
		case ad_show_completion_state.SKIPPED:
			PopupControl.Instance.HideAll();
			PopupControl.Instance.ShowMessage(TranslationControl.Instance.TranslateGeneral("You must finish the whole video to receive the reward!", "Market"), PopupControl.context.reward_ad_skipped_or_failed);
			break;
		case ad_show_completion_state.COMPLETED:
			PopupControl.Instance.HideAll();
			PopupControl.Instance.ShowRewardCompletePopup();
			break;
		default:
			PopupControl.Instance.HideAll();
			PopupControl.Instance.ShowMessage("Oops! The ad could not be loaded.", PopupControl.context.reward_ad_skipped_or_failed);
			break;
		}
		showingRewardAdUsingInterstitial = false;
	}

	public enum RamBucket
	{
		LessThan0_5GB = 0,
		From0_5To1GB = 1,
		From1To1_5GB = 2,
		From1_5To2GB = 3,
		From2To3GB = 4,
		From3To4GB = 5,
		From4To5GB = 6,
		From5To6GB = 7,
		From6To8GB = 8,
		AtLeast8GB = 9
	}


	public enum ad_show_completion_state
	{
		unknown = 0,
		COMPLETED = 1,
		SKIPPED = 2
	}


	public bool Sdk_initialized;


	public bool Interstitials_initialized;


	public const bool ANDROID_selective_init_on_first_playthrough = false;


	public const bool ANDROID_disable_ads_below_3gb = false;


	public const bool ANDROID_selective_init_on_medium_or_worse_devices = false;


	private const int RAM_BUCKET_BOUNDARY_TOLERANCE_MB = 32;


	private int cross_promotion_ad_ms = 5000;


	private IEnumerator cross_promotion_redraw_okay_button;


	private Stopwatch cross_promotion_stopwatch;


	public void Init()
	{
		Screen.orientation = ScreenOrientation.LandscapeLeft;
		if (PlayerPrefs.HasKey("age_gate"))
		{
			MenuController.Instance.age_gate_window.SetActive(false);
			OnAgeGateComplete();
		}
		else
		{
			CreateAgeGateWindow();
		}
	}


	public void TryInitAds()
	{
		Init();
	}


	public bool ShouldLoadAdsAtAll()
	{
		return true;
	}


	public void CreateAgeGateWindow()
	{
		MenuController.Instance.age_gate_window.SetActive(true);
		MenuController.Instance.age_gate_window.GetComponent<AgeGate>().Init();
	}


	public void OnAgeGateComplete()
	{
		ShouldLoadAdsAtAll();
		if (PlayerPrefs.GetString("age_gate") != "is_adult")
		{
			Sdk_initialized = true;
			Interstitials_initialized = true;
			return;
		}
		AdvertsMax.Instance.StartMax();
	}


	private static int NormalizeReportedRamMb(int ramMb)
	{
		int[] array = new int[9] { 512, 1024, 1536, 2048, 3072, 4096, 5120, 6144, 8192 };
		foreach (int num in array)
		{
			if (Mathf.Abs(ramMb - num) <= RAM_BUCKET_BOUNDARY_TOLERANCE_MB)
			{
				return num;
			}
		}
		return ramMb;
	}


	public static RamBucket GetRamBucket(int ramMb)
	{
		if (ramMb <= 0)
		{
			return RamBucket.LessThan0_5GB;
		}
		int num = NormalizeReportedRamMb(ramMb);
		if (num < 512)
		{
			return RamBucket.LessThan0_5GB;
		}
		if (num < 1024)
		{
			return RamBucket.From0_5To1GB;
		}
		if (num < 1536)
		{
			return RamBucket.From1To1_5GB;
		}
		if (num < 2048)
		{
			return RamBucket.From1_5To2GB;
		}
		if (num < 3072)
		{
			return RamBucket.From2To3GB;
		}
		if (num < 4096)
		{
			return RamBucket.From3To4GB;
		}
		if (num < 5120)
		{
			return RamBucket.From4To5GB;
		}
		if (num < 6144)
		{
			return RamBucket.From5To6GB;
		}
		if (num < 8192)
		{
			return RamBucket.From6To8GB;
		}
		return RamBucket.AtLeast8GB;
	}


	public bool CanCloseCrossPromotion()
	{
		return cross_promotion_stopwatch.ElapsedMilliseconds >= cross_promotion_ad_ms;
	}


	private IEnumerator CrossPromotionRedrawOkayButton()
	{
		string skip = TranslationControl.Instance.TranslateGeneral("Skip", "GUI");
		while (!CanCloseCrossPromotion())
		{
			PopupControl.Instance.okay_text.text = skip + " (" + ((float)(cross_promotion_ad_ms - cross_promotion_stopwatch.ElapsedMilliseconds) / 1000f).ToString("F0") + ")";
			yield return new WaitForEndOfFrame();
		}
		PopupControl.Instance.okay_text.text = skip;
		PopupControl.Instance.okay_button_canvas_group.alpha = 1f;
		cross_promotion_stopwatch.Stop();
	}


	private void ShowCrossPromotion()
	{
		if (cross_promotion_stopwatch == null)
		{
			cross_promotion_stopwatch = new Stopwatch();
			cross_promotion_stopwatch.Start();
		}
		else
		{
			cross_promotion_stopwatch.Restart();
		}
		PopupControl.Instance.HideAll();
		PopupControl.Instance.ShowCrossPromotionScreen();
		if (cross_promotion_redraw_okay_button != null)
		{
			StopCoroutine(cross_promotion_redraw_okay_button);
			cross_promotion_redraw_okay_button = null;
		}
		cross_promotion_redraw_okay_button = CrossPromotionRedrawOkayButton();
		StartCoroutine(cross_promotion_redraw_okay_button);
	}


	public void TryAd(ad_context context)
	{
		InAppPurchaseControl.subscription_status curr_subscription_status = InAppPurchaseControl.Instance.curr_subscription_status;
		if (curr_subscription_status != InAppPurchaseControl.subscription_status.NOT_SUBSCRIBED)
		{
			bool flag = false;
			if (curr_subscription_status == InAppPurchaseControl.subscription_status.SUBSCRIBED)
			{
				if (context == ad_context.reward && AdvertUtils.Instance.reward_ad_type_t == AdvertUtils.reward_ad_type.on_free_gems_button)
				{
					flag = true;
				}
				else
				{
					UnityEngine.Debug.Log("User subscribed: skipping ad.");
				}
			}
			if (!flag)
			{
				if (context == ad_context.reward)
				{
					showingRewardAdUsingInterstitial = true;
					OnInterstitialComplete(ad_show_completion_state.unknown);
				}
				else
				{
					showingRewardAdUsingInterstitial = false;
					OnInterstitialComplete(ad_show_completion_state.COMPLETED);
				}
				return;
			}
		}
		if (curr_subscription_status == InAppPurchaseControl.subscription_status.NOT_SUBSCRIBED && context == ad_context.on_breeder)
		{
			showingRewardAdUsingInterstitial = false;
			int num = 0;
			bool flag2 = ADS_num_rebreeds + 1 < 2;
			if (flag2)
			{
				num = ADS_num_rebreeds + 1;
			}
			ADS_num_rebreeds = num;
			if (flag2)
			{
				showingRewardAdUsingInterstitial = false;
				OnInterstitialComplete(ad_show_completion_state.COMPLETED);
				return;
			}
		}
		else
		{
			showingRewardAdUsingInterstitial = context == ad_context.reward;
		}
		if (Interstitials_initialized && PlayerPrefs.GetString("age_gate") == "is_adult")
		{
			int @int = PlayerPrefs.GetInt("n_ads_since_cross_promotion");
			if (@int >= 10)
			{
				ShowCrossPromotion();
				PlayerPrefs.SetInt("n_ads_since_cross_promotion", 0);
				return;
			}
			if (AdvertsMax.Instance.TryShowInterstitial())
			{
				PlayerPrefs.SetInt("n_ads_since_cross_promotion", @int + 1);
				return;
			}
		}
		ShowCrossPromotion();
	}


	public string GetCurrSceneName()
	{
		return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
	}
}
