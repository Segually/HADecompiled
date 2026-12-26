using System.Collections;
using UnityEngine;

public class GlobalInitializer : MonoBehaviour
{
	public static GlobalInitializer Instance;

	public GameObject menu_obj;

	public GameObject reward_obj;

	private static int curr_n_sessions_cached = -1;

	public static int curr_n_sessions
	{
		get
		{
			if (curr_n_sessions_cached == -1)
			{
				curr_n_sessions_cached = PlayerPrefs.GetInt("n_sessions");
				PlayerPrefs.SetInt("n_sessions", curr_n_sessions_cached + 1);
			}
			return curr_n_sessions_cached;
		}
	}

	private void Start()
	{
		if (Instance == null)
		{
			Instance = this;
			Object.DontDestroyOnLoad(base.gameObject);
			StartCoroutine(DelayedStart());
		}
		else
		{
			MenuController.Instance = menu_obj.GetComponent<MenuController>();
			MenuController.Instance.Init();
			Object.Destroy(base.gameObject);
		}
	}

	private IEnumerator DelayedStart()
	{
		PopupControl.Instance = GetComponent<PopupControl>();
		PopupControl.Instance.Init();
		PopupControl.Instance.ShowConnecting("Loading Menu");
		yield return new WaitForEndOfFrame();
		yield return new WaitForSeconds(0.5f);
		ResourceControl.Instance = GetComponent<ResourceControl>();
		PlayerData.Instance = GetComponent<PlayerData>();
		CreatureMorpher.Instance = GetComponent<CreatureMorpher>();
		CreatureMorpherUtils.Instance = GetComponent<CreatureMorpherUtils>();
		AudioControl.Instance = GetComponent<AudioControl>();
		AdvertControl.Instance = GetComponent<AdvertControl>();
		AdvertsMax.Instance = GetComponent<AdvertsMax>();
		AdvertUtils.Instance = GetComponent<AdvertUtils>();
		TranslationControl.Instance = GetComponent<TranslationControl>();
		GraphicsControl.Instance = GetComponent<GraphicsControl>();
		ConsoleControl.Instance = GetComponent<ConsoleControl>();
		GamepadInput.Instance = GetComponent<GamepadInput>();
		MapEditorControl.Instance = GetComponent<MapEditorControl>();
		InAppPurchaseControl.Instance = GetComponent<InAppPurchaseControl>();
		InAppPurchaseUtils.Instance = GetComponent<InAppPurchaseUtils>();
		RewardsControl.Instance = reward_obj.GetComponent<RewardsControl>();
		MenuController.Instance = menu_obj.GetComponent<MenuController>();
		Application.targetFrameRate = Mathf.Clamp((int)System.Math.Round(Screen.currentResolution.refreshRateRatio.value), 30, 60);
		QualitySettings.vSyncCount = 0;
		_ = curr_n_sessions;
		ResourceControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		PlayerData.Instance.Init();
		yield return new WaitForEndOfFrame();
		CreatureMorpher.Instance.Init();
		yield return new WaitForEndOfFrame();
		CreatureMorpherUtils.Instance.Init();
		yield return new WaitForEndOfFrame();
		AudioControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		AdvertControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		AdvertsMax.Instance.Init();
		yield return new WaitForEndOfFrame();
		AdvertUtils.Instance.Init();
		yield return new WaitForEndOfFrame();
		TranslationControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		GraphicsControl.Instance.TrySetDefaults();
		yield return new WaitForEndOfFrame();
		ConsoleControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		GamepadInput.Instance.Init();
		yield return new WaitForEndOfFrame();
		MapEditorControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		InAppPurchaseControl.Instance.StartCoroutine(InAppPurchaseControl.Instance.InitializeUnityGamingServicesThenIAP());
		yield return new WaitForEndOfFrame();
		InAppPurchaseUtils.Instance.Init();
		yield return new WaitForEndOfFrame();
		RewardsControl.Instance.Init();
		yield return new WaitForEndOfFrame();
		MenuController.Instance.Init();
		yield return new WaitForEndOfFrame();
		PopupControl.Instance.HideAll();
	}

	public static bool OldEnoughForSocials()
	{
		string @string = PlayerPrefs.GetString("age_gate");
		if (@string == "is_child")
		{
			return false;
		}
		return @string == "is_adult";
	}

	public static void TryGotoYoutubeChannel()
	{
		Application.OpenURL("https://www.youtube.com/channel/UCosBYjN6j3iTIf0sxFMNZPQ");
	}

	public static void TryGotoTikTokChannel()
	{
		Application.OpenURL("https://www.tiktok.com/tag/hybridanimalsgame");
	}

	public static void ShowSocialsAgeDeny()
	{
		int @int = PlayerPrefs.GetInt("age_gate_min_age");
		string text = TranslationControl.Instance.TranslateGeneral("You cannot go to the Youtube Page, since you specified that you are not <b>13 or older</b>!", "Menu");
		text = text.Replace("13", @int.ToString() ?? "");
		PopupControl.Instance.ShowMessage(text, PopupControl.context.message);
	}
}
