using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PopupControl : MonoBehaviour
{
	public enum context
	{
		none = 0,
		message = 1,
		message_unpause_on_okay = 2,
		reward_ad_ask = 3,
		reward_ad_open = 4,
		reward_ad_skipped_or_failed = 5,
		delete_1 = 6,
		delete_2 = 7,
		delete_0 = 8,
		failed_init_market = 9,
		loading_market = 10,
		accept_Terms = 11,
		check_18_clicks = 12,
		quest_reward = 13,
		yesno_ACTION = 14,
		loading_NO_TIMEOUT = 15,
		sign_etc = 16,
		initial_load_world = 17,
		rate_show_InAppReview = 18,
		cross_promotion = 19,
		backup_reminder = 20
	}

	public static PopupControl Instance;

	private bool button_was_pressed_;

	public GameObject black_background;

	public GameObject connecting_screen;

	public GameObject message_screen;

	public GameObject okay_button;

	public GameObject yesno_buttons;

	public GameObject reward_screen;

	public GameObject reward_collect_screen;

	public Animation loading_bubbles;

	public TextMeshProUGUI message_Text;

	public TextMeshProUGUI connecting_Text;

	public TextMeshProUGUI yes_text;

	public TextMeshProUGUI no_text;

	public TextMeshProUGUI okay_text;

	public bool popup_open;

	public string error_log = "";

	public GameObject item_sprite_prefab;

	private List<GameObject> header_item_sprites = new List<GameObject>();

	public Action on_yes_pressed;

	public Action on_no_pressed;

	public context curr_popup;

	private int cached_terms_version = -1;

	private IEnumerator show_cancel_coroutine;

	public void SetButtonWasPressed()
	{
		button_was_pressed_ = true;
		if (MovementInteractionControl.Instance != null)
		{
			MovementInteractionControl.Instance.OnUIButtonPressed();
		}
	}

	public bool GetButtonWasPressed()
	{
		return button_was_pressed_;
	}

	private void Update()
	{
		if (button_was_pressed_ && !GamepadInput.Instance.GetLMB())
		{
			button_was_pressed_ = false;
		}
		if (Application.isEditor && GamepadInput.Instance != null && GamepadInput.Instance.GetKeyDown(KeyCode.B) && Instance != null)
		{
			ShowBackupReminder();
		}
	}

	public void ShowMessage(string message, context popup_context, InventoryItem item)
	{
		ShowMessage(message, popup_context, new ItemCountPair(item, 1));
	}

	public void ShowMessage(string message, context popup_context, ItemCountPair pair)
	{
		ShowMessage(message, popup_context);
		CreateHeaderItemSprite(pair.item, pair.count, 0, 1);
	}

	public void ShowMessage(string message, context popup_context, List<InventoryItem> items)
	{
		List<ItemCountPair> list = new List<ItemCountPair>();
		foreach (InventoryItem item in items)
		{
			list.Add(new ItemCountPair(item, 1));
		}
		ShowMessage(message, popup_context, list);
	}

	public void ShowMessage(string message, context popup_context, List<ItemCountPair> pairs)
	{
		if (pairs.Count == 1)
		{
			ShowMessage(message, popup_context, pairs[0]);
			return;
		}
		if (pairs.Count == 0)
		{
			ShowMessage(message, popup_context);
			return;
		}
		ShowMessage(message, popup_context);
		for (int i = 0; i < pairs.Count; i++)
		{
			CreateHeaderItemSprite(pairs[i].item, pairs[i].count, i, pairs.Count);
		}
	}

	public void ShowMessage(string message, context popup_context = context.message, string okay_str = "OKAY")
	{
		if (curr_popup != context.accept_Terms)
		{
			HideAll();
			if (SceneManager.GetActiveScene().name == "Menu" && MenuController.Instance != null && MenuController.Instance.in_sumenu)
			{
				MenuController.Instance.Cancel();
			}
			popup_open = true;
			black_background.SetActive(true);
			message_screen.SetActive(true);
			okay_button.SetActive(true);
			okay_button_canvas_group.alpha = 1f;
			okay_text.text = okay_str;
			message_Text.text = message;
			curr_popup = popup_context;
			DestroyAllHeaderSprites();
		}
	}

	public void ShowYesNo(string message, string Yes, string No, context popup_context, InventoryItem obj, int count)
	{
		ShowYesNo(message, Yes, No, popup_context);
		CreateHeaderItemSprite(obj, count, 0, 1);
	}

	public void ShowYesNo(string message, string Yes, string No, context popup_context)
	{
		if (popup_context == context.accept_Terms || curr_popup != context.accept_Terms)
		{
			HideAll();
			if (SceneManager.GetActiveScene().name == "Menu" && MenuController.Instance.in_sumenu)
			{
				MenuController.Instance.Cancel();
			}
			popup_open = true;
			black_background.SetActive(true);
			message_screen.SetActive(true);
			message_Text.text = message;
			yesno_buttons.SetActive(true);
			yes_text.text = Yes;
			no_text.text = No;
			curr_popup = popup_context;
			DestroyAllHeaderSprites();
		}
	}

	private void CreateHeaderItemSprite(InventoryItem item, int count, int x_index, int x_total)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(item_sprite_prefab);
		gameObject.transform.SetParent(message_Text.gameObject.transform.parent);
		gameObject.transform.localPosition = Vector2.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one * 0.435f;
		header_item_sprites.Add(gameObject);
		ItemSprite component = gameObject.GetComponent<ItemSprite>();
		component.RedrawBasic(item, count);
		component.gameObject.SetActive(true);
		float y = message_Text.transform.localPosition.y;
		float preferredHeight = message_Text.preferredHeight;
		component.transform.localPosition = new Vector3((float)(x_index * 80) - (float)(x_total * 40 - 40), y + preferredHeight * 0.5f + 50f, 0f);
	}

	private void DestroyAllHeaderSprites()
	{
		foreach (GameObject header_item_sprite in header_item_sprites)
		{
			UnityEngine.Object.Destroy(header_item_sprite);
		}
		header_item_sprites.Clear();
	}

	public void ShowConnecting(string connect_string)
	{
		ShowConnecting(connect_string, context.none);
	}

	public void ShowConnecting(string connect_string, context popup_context)
	{
		if (curr_popup != context.accept_Terms)
		{
			HideAll();
			popup_open = true;
			black_background.SetActive(true);
			connecting_Text.text = connect_string;
			connecting_screen.SetActive(true);
			loading_bubbles.Play();
			curr_popup = popup_context;
			if (show_cancel_coroutine != null)
			{
				StopCoroutine(show_cancel_coroutine);
			}
			show_cancel_coroutine = ShowCancel();
			StartCoroutine(show_cancel_coroutine);
		}
	}

	public void ShowRewardAskPopup(AdvertUtils.reward_ad_type reward_ad_type_t)
	{
		AdvertUtils.Instance.reward_ad_type_t = reward_ad_type_t;
		GameController.Instance.PAUSE_GAME();
		ShowMessage("", context.reward_ad_ask);
		reward_screen.SetActive(true);
	}

	public void ShowRewardCompletePopup()
	{
		curr_popup = context.reward_ad_open;
		popup_open = true;
		black_background.SetActive(true);
		reward_collect_screen.SetActive(true);
		RewardsControl.Instance.PlayMysteryBoxAppear();
	}

	private void OnPressYes()
	{
		if (button_was_pressed_)
		{
			return;
		}
		SetButtonWasPressed();
		context context = curr_popup;
		switch (context)
		{
		case context.delete_1:
			MenuController.Instance.StartDeletingSlot(1);
			return;
		case context.delete_2:
			MenuController.Instance.StartDeletingSlot(2);
			return;
		case context.delete_0:
			MenuController.Instance.StartDeletingSlot(0);
			return;
		case context.failed_init_market:
			ShopControl.Instance.PressRetryLoadMarket();
			return;
		}
		AudioControl.Instance.PlayGenericClick();
		HideAll();
		if (context == context.yesno_ACTION)
		{
			if (on_yes_pressed != null)
			{
				on_yes_pressed();
			}
			on_yes_pressed = null;
			on_no_pressed = null;
		}
	}

	private void OnPressNo()
	{
		if (button_was_pressed_)
		{
			return;
		}
		SetButtonWasPressed();
		context context = curr_popup;
		if ((uint)(context - 6) < 3u)
		{
			HideAll();
			MenuController.Instance.PressPlay(false);
		}
		else
		{
			switch (context)
			{
			case context.failed_init_market:
				ShopControl.Instance.CloseLoadingMarketScreen();
				AudioControl.Instance.PlayGenericClick();
				HideAll();
				return;
			default:
				AudioControl.Instance.PlayGenericClick();
				HideAll();
				if (context == context.yesno_ACTION)
				{
					if (on_no_pressed != null)
					{
						on_no_pressed();
					}
					on_yes_pressed = null;
					on_no_pressed = null;
				}
				return;
			case context.accept_Terms:
				break;
			}
			yesno_buttons.SetActive(false);
			ShowMessage("You must accept to play.", context.accept_Terms);
		}
		AudioControl.Instance.PlayGenericClick();
	}

	private void OnPressOkay()
	{
		if (button_was_pressed_)
		{
			return;
		}
		SetButtonWasPressed();
		bool flag = true;
		switch (curr_popup)
		{
		case context.message_unpause_on_okay:
			GameController.Instance.UNPAUSE_GAME();
			break;
		case context.reward_ad_ask:
			AdvertControl.Instance.TryAd(AdvertControl.ad_context.reward);
			flag = false;
			break;
		case context.reward_ad_open:
			if (AdvertUtils.Instance != null && WindowControl.Instance.curr_window == (WindowControl.window_type_t)0 && WindowControl.Instance.curr_miniwindow == (WindowControl.miniwindow_type_t)0 && ConstructionControl.Instance.done_button_context == (ConstructionControl.button_state)0)
			{
				GameplayGUIControl.Instance.ShowGameplayGui();
				GameController.Instance.UNPAUSE_GAME();
			}
			RewardsControl.Instance.GiveItemsToPlay();
			break;
		case context.reward_ad_skipped_or_failed:
			if (WindowControl.Instance.curr_window == (WindowControl.window_type_t)0 && WindowControl.Instance.curr_miniwindow == (WindowControl.miniwindow_type_t)0 && ConstructionControl.Instance.done_button_context == (ConstructionControl.button_state)0)
			{
				GameplayGUIControl.Instance.ShowGameplayGui();
				GameController.Instance.UNPAUSE_GAME();
			}
			break;
		case context.loading_market:
			ShopControl.Instance.CloseLoadingMarketScreen();
			break;
		case context.accept_Terms:
			WriteAcceptedTerms();
			break;
		case context.check_18_clicks:
			if (checking_for_eighteen_clicks)
			{
				if (header_clicks == 18)
				{
					PlayerPrefs.SetInt("debug_enabled", 1);
					curr_popup = context.message;
					message_Text.text = "Debug Mode Enabled";
					flag = false;
				}
				else
				{
					header_clicks = 0;
				}
				checking_for_eighteen_clicks = false;
			}
			break;
		case context.quest_reward:
			QuestControl.Instance.ShowQuestCompletePopup(QuestControl.Instance.show_quest_complete_popup_after);
			QuestControl.Instance.show_quest_complete_popup_after = "";
			flag = false;
			break;
		case context.initial_load_world:
			TransitionControl.Instance.EndTransitionNow(false);
			break;
		case context.rate_show_InAppReview:
			RateAppControl.Instance.ShowInAppReview();
			break;
		case context.cross_promotion:
			if (AdvertControl.Instance.CanCloseCrossPromotion())
			{
				AdvertControl.Instance.OnInterstitialComplete(AdvertControl.ad_show_completion_state.COMPLETED);
			}
			flag = false;
			break;
		case context.backup_reminder:
			WindowPrefabsControl.Instance.DestroyScreen("Backup Reminder");
			break;
		}
		AudioControl.Instance.PlayGenericClick();
		if (flag)
		{
			HideAll();
		}
	}

	public void GotoGamePage()
	{
		if (Application.platform == RuntimePlatform.Android || Application.isEditor)
		{
			Application.OpenURL("https://play.google.com/store/apps/details?id=com.abstractsoft.hybridanimals");
		}
		else if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.OSXPlayer)
		{
			Application.OpenURL("https://apps.apple.com/us/app/hybrid-animals/id1127937062");
		}
	}

	public int CurrAcceptedTermVersion()
	{
		if (cached_terms_version == -1)
		{
			string path = Path.Combine(Startup.persistentDataPath, "Terms.txt");
			if (!File.Exists(path))
			{
				cached_terms_version = 0;
			}
			else
			{
				cached_terms_version = int.Parse(File.ReadAllLines(path)[0].Replace("Version accepted: ", ""), Startup.parse_culture);
			}
		}
		return cached_terms_version;
	}

	public IEnumerator ShowCancel()
	{
		yield return new WaitForSeconds(12f);
		if (curr_popup != context.loading_NO_TIMEOUT)
		{
			okay_button.SetActive(true);
			okay_button_canvas_group.alpha = 1f;
			okay_text.text = "CANCEL";
		}
	}

	public void HideAll()
	{
		if (curr_popup != context.accept_Terms || CurrAcceptedTermVersion() == MenuController.curr_terms_version)
		{
			popup_open = false;
			curr_popup = context.none;
			connecting_screen.SetActive(false);
			black_background.SetActive(false);
			yesno_buttons.SetActive(false);
			message_screen.SetActive(false);
			okay_button.SetActive(false);
			reward_collect_screen.SetActive(false);
			reward_screen.SetActive(false);
			cross_promotion_window.SetActive(false);
			DestroyAllHeaderSprites();
			if (show_cancel_coroutine != null)
			{
				StopCoroutine(show_cancel_coroutine);
				show_cancel_coroutine = null;
			}
		}
	}

	public void PressOkay()
	{
		OnPressOkay();
	}

	public void PressNo()
	{
		OnPressNo();
	}

	public void PressYes()
	{
		OnPressYes();
	}


	public int header_clicks;


	public bool checking_for_eighteen_clicks;


	public GameObject cross_promotion_window;


	public TextMeshProUGUI cross_promotion_text;


	public CanvasGroup okay_button_canvas_group;


	public void Init()
	{
		UnityEngine.Object.DontDestroyOnLoad(black_background);
	}


	public void ShowYesNo(string message, context popup_context)
	{
		ShowYesNo(message, TranslationControl.Instance.TranslateGeneral("Yes", "GUI"), TranslationControl.Instance.TranslateGeneral("No", "GUI"), popup_context);
	}


	public void ShowCrossPromotionScreen()
	{
		curr_popup = context.cross_promotion;
		string text = "<link>" + TranslationControl.Instance.TranslateGeneral("I make other games too! Tap above to check them out!", "GUI") + "</link>";
		cross_promotion_text.text = text.Replace("<link>", "<link=\"" + MenuController.developer_page_url + "\">");
		popup_open = true;
		black_background.SetActive(true);
		cross_promotion_window.SetActive(true);
		okay_button.SetActive(true);
		okay_button_canvas_group.alpha = 0.33f;
	}


	public void ShowBackupReminder()
	{
		Instance.ShowMessage("", context.backup_reminder);
		WindowPrefabsControl.Instance.CreateScreen("Backup Reminder", WindowPrefabsControl.build_into_t.persistent_global_screen);
		GameObject screen = WindowPrefabsControl.Instance.GetScreen("Backup Reminder");
		TextMeshProUGUI component = screen.transform.Find("Upper-text").GetComponent<TextMeshProUGUI>();
		TextMeshProUGUI component2 = screen.transform.Find("Lower-text").GetComponent<TextMeshProUGUI>();
		component.text = TranslationControl.Instance.TranslateGeneral("You haven't backed up your saves to the Cloud in a while. You should do that soon, so you don't lose your progress!", "GUI");
		component2.text = TranslationControl.Instance.TranslateGeneral("To back up your saves to the Cloud, press 'Back Up / Transfer' in the Settings screen at the Main Menu.", "GUI");
	}


	public void ClickedCrossPromotionImage()
	{
		MenuController.GotoDeveloperPage();
	}


	public bool TryShowTermsAndConditionsOnStartup()
	{
		int num = CurrAcceptedTermVersion();
		if (num < 10)
		{
			if (!PlayerPrefs.HasKey("age_gate"))
			{
				return true;
			}
		}
		else if (num == MenuController.curr_terms_version)
		{
			return false;
		}
		ActuallyShowTermsAndConditions();
		return true;
	}


	public void ActuallyShowTermsAndConditions()
	{
		string @string = PlayerPrefs.GetString("age_gate");
		string text = TranslationControl.Instance.TranslateGeneral("We've updated our Terms & Conditions / Privacy Policy", "Menu");
		string text2;
		if (@string == "is_child")
		{
			text2 = TranslationControl.Instance.TranslateGeneral("Because you’re under 13, a parent or guardian must agree the new <link><b><u>Terms & Conditions</u></b></link> and <link><b><u>Privacy Policy</u></b></link> on your behalf for you to keep using the game. Please have them press 'Continue' to confirm acceptance and proceed.", "Menu");
			text2 = text2.Replace("13", PlayerPrefs.GetInt("age_gate_min_age").ToString());
		}
		else
		{
			text2 = TranslationControl.Instance.TranslateGeneral("To continue using the game, you must agree to the new <link><b><u>Terms & Conditions</u></b></link> and affirm you have reviewed our new <link><b><u>Privacy Policy</u></b></link>. Please press “Continue” to acknowledge and proceed.", "Menu");
		}
		text2 = text2.Replace("<link>", "<link=\"https://www.abstractsoftwares.com/hybrid-animals-terms\">");
		ShowMessage(text + "\n\n" + text2, context.accept_Terms, TranslationControl.Instance.TranslateGeneral("CONTINUE", "Menu"));
	}


	public void WriteAcceptedTerms()
	{
		List<string> list = new List<string>();
		list.Add("Version accepted: " + MenuController.curr_terms_version);
		list.Add("Date accepted: " + DateTime.Now.ToString());
		File.WriteAllLines(Path.Combine(Startup.persistentDataPath, "Terms.txt"), list.ToArray());
		cached_terms_version = MenuController.curr_terms_version;
	}
}
