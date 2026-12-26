using System.Collections;
using UnityEngine;

public class RateAppControl : MonoBehaviour, OrderedStart
{
	private enum rate_style_t
	{
		variant_1 = 0,
		variant_2 = 1,
		variant_3 = 2
	}

	public static RateAppControl Instance;

	public void Start_0()
	{
		Instance = this;
	}

	public void Start_1()
	{
		ad_number = PlayerPrefs.GetInt("ad_number");
	}

	public bool TryOpenRatingWindow()
	{
		ad_number++;
		PlayerPrefs.SetInt("ad_number", ad_number);
		if (PlayerPrefs.GetInt("showed_review_screen") == 0 && ad_number == 2)
		{
			PlayerPrefs.SetInt("showed_review_screen", 1);
			ShowPopupRateScreen1();
			return true;
		}
		if (PlayerPrefs.GetInt("showed_review_screen2") == 0 && ad_number == 4)
		{
			PlayerPrefs.SetInt("showed_review_screen2", 1);
			if (PlayerPrefs.GetInt("player_loves_game") != 1)
			{
				if (odds_NFS <= Random.value)
				{
					Debug.Log(">= odds_NFS");
					return false;
				}
				Debug.Log("< odds_NFS");
			}
			ShowPopupRateScreen2();
			return true;
		}
		return false;
	}

	public void PressRatingStar(int id)
	{
		GameObject stars = WindowPrefabsControl.Instance.GetScreen("Rating Stars").transform.Find("Stars").gameObject;
		GameObject loading = WindowPrefabsControl.Instance.GetScreen("Rating Stars").transform.Find("Loading").gameObject;
		stars.SetActive(false);
		loading.SetActive(true);
		if (id == 5)
		{
			PlayerPrefs.SetInt("player_loves_game", 1);
		}
		StartCoroutine(DelayedCloseScreen1());
	}

	public void ShowInAppReview()
	{
		LaunchReviewScreenAndroid();
	}

	public void LaunchReviewScreenAndroid()
	{
		GoogleInAppReview.RequestReview(delegate(bool ok, string err)
		{
			Debug.Log(string.Format("In-App Review finished. success={0}, error={1}", ok, err));
		});
	}

	public float odds_NFS = 0.2f;

	private int ad_number;

	public void ShowPopupRateScreen1()
	{
		string message = TranslationControl.Instance.TranslateGeneral("FEEDBACK", "GUI") + "\n\n" + TranslationControl.Instance.TranslateGeneral("How much are you enjoying the game?", "GUI");
		string item_name = ((Application.platform == RuntimePlatform.IPhonePlayer) ? "DEBUG-happy-header-ios" : "DEBUG-happy-header-android");
		PopupControl.Instance.ShowMessage(message, PopupControl.context.message, new InventoryItem(item_name));
		PopupControl.Instance.okay_button.SetActive(false);
		WindowPrefabsControl.Instance.CreateScreen("Rating Stars", WindowPrefabsControl.build_into_t.persistent_global_screen, WindowPrefabsControl.set_transform_t.over_top);
	}

	private IEnumerator DelayedCloseScreen1()
	{
		yield return new WaitForSeconds(1f);
		WindowPrefabsControl.Instance.DestroyScreen("Rating Stars");
		PopupControl.Instance.HideAll();
		AdvertControl.Instance.TryAd(AdvertControl.ad_context.FORCED);
	}

	public void ShowPopupRateScreen2()
	{
		string message = TranslationControl.Instance.TranslateGeneral("REVIEW", "GUI") + "\n\n" + TranslationControl.Instance.TranslateGeneral("Please submit a review for us! It helps us a lot.", "GUI");
		string item_name = ((Application.platform == RuntimePlatform.IPhonePlayer) ? "DEBUG-happy-header-ios" : "DEBUG-happy-header-android");
		PopupControl.Instance.ShowMessage(message, PopupControl.context.rate_show_InAppReview, new InventoryItem(item_name));
	}
}
