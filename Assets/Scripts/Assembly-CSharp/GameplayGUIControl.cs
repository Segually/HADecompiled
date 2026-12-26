using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class GameplayGUIControl : MonoBehaviour, OrderedStart
{
	public enum GUI_layout_t
	{
		classic = 0,
		classic_play_styles_button_visible = 1,
		third_person = 2,
		dev_interface = 3
	}

	private enum notif_index
	{
		neither_in_use = 0,
		notif1_in_use = 1,
		both_in_use = 2
	}

	public static GameplayGUIControl Instance;

	public GUI_layout_t curr_GUI;

	public TextMeshProUGUI[] GUI_texts_to_translate;

	public GameObject top_left_buttons;

	public GameObject levelbar;

	public GameObject top_right_buttons;

	public GameObject perkbuttons;

	public GameObject bottom_left_buttons;

	public GameObject teleport_button;

	public GameObject end_sit_button;

	public GameObject market_button;

	public GameObject inventory_button;

	public GameObject quests_button;

	public GameObject distance_display;

	public TextMeshProUGUI txt_GUI_player_combo;

	public TextMeshProUGUI coordinateDisplay;

	public TextMeshProUGUI coordinateDisplay2;

	public TextMeshProUGUI text_playerLevel;

	public TextMeshProUGUI auto_saving_text;

	public MeshRenderer teleporter_icon;

	public Material mat_teleport_icon_active;

	public Material mat_teleport_icon_inactive;

	public Image expBarYellow;

	public TextMeshProUGUI text_skillPoints;

	public Image notif_1_obj;

	public Image notif_2_obj;

	public Image notif_1_overlay;

	public Image notif_2_overlay;

	public ItemSprite notif_1_item;

	public ItemSprite notif_2_item;

	public TextMeshProUGUI notif_1_text;

	public TextMeshProUGUI notif_2_text;

	public GameObject notif_1_BG;

	public GameObject notif_2_BG;

	private InventoryItem item_2 = new InventoryItem("");

	private OnNotifClick on_A_click;

	private OnNotifClick on_B_click;

	public List<GameObject>[] instantiated_stat_nibs;

	private Vector2 notif_1_start_pos;

	private Vector2 notif_2_start_pos;

	private float notif_1_life;

	private float notif_2_life;

	private float pad = 45f;

	void OrderedStart.Start_0()
	{
		Instance = this;
		if (PlayerData.Instance.GetGlobalShort("dev_mode") == 1)
		{
			curr_GUI = GUI_layout_t.dev_interface;
		}
		else
		{
			int @int = PlayerPrefs.GetInt("camera_type");
			if (@int == 0)
			{
				curr_GUI = GUI_layout_t.classic_play_styles_button_visible;
			}
			else if (@int == 1)
			{
				curr_GUI = GUI_layout_t.third_person;
			}
		}
		instantiated_stat_nibs = new List<GameObject>[GameController.n_stats];
		for (int i = 0; i < GameController.n_stats; i++)
		{
			instantiated_stat_nibs[i] = new List<GameObject>();
		}
		mana_mask_start_pos = mana_mask.transform.localPosition;
		mana_overlay_start_pos = mana_foreground.transform.localPosition;
		notif_1_start_pos = ((RectTransform)notif_1_obj.transform).anchoredPosition;
		notif_2_start_pos = ((RectTransform)notif_2_obj.transform).anchoredPosition;
		has_shown_example_joystick_this_session = false;
	}

	void OrderedStart.Start_1()
	{
		if (Screen.safeArea.x != 0f)
		{
			top_left_buttons.transform.localPosition += Vector3.right * 13f;
			bottom_left_buttons.transform.localPosition += Vector3.right * 13f;
		}
		notif_1_life = 0f;
		notif_2_life = 0f;
		TextMeshProUGUI[] gUI_texts_to_translate = GUI_texts_to_translate;
		foreach (TextMeshProUGUI text in gUI_texts_to_translate)
		{
			text.text = TranslationControl.Instance.TranslateGeneral(text.text, "GUI");
		}
		RefreshCreativeModeButton();
		StartCoroutine(PeriodicallyTrim());
	}

	public void ShowGameplayGui()
	{
		top_left_buttons.SetActive(true);
		top_right_buttons.SetActive(true);
		bottom_left_buttons.SetActive(true);
		switch (curr_GUI)
		{
		case GUI_layout_t.classic:
		case GUI_layout_t.classic_play_styles_button_visible:
			market_button.SetActive(true);
			inventory_button.SetActive(true);
			play_styles_button.SetActive(curr_GUI == GUI_layout_t.classic_play_styles_button_visible);
			auto_saving_text.transform.localPosition = new Vector3(53f, (curr_GUI == GUI_layout_t.classic) ? (-162f) : (-233f), 0f);
			teleport_button.SetActive(true);
			quests_button.SetActive(true);
			distance_display.SetActive(true);
			on_screen_joystick_bg.SetActive(false);
			perkbuttons.SetActive(true);
			levelbar.SetActive(true);
			WindowPrefabsControl.Instance.DestroyScreen("dev - top left");
			WindowPrefabsControl.Instance.DestroyScreen("dev - bottom center");
			break;
		case GUI_layout_t.third_person:
			market_button.SetActive(true);
			inventory_button.SetActive(true);
			play_styles_button.SetActive(true);
			auto_saving_text.transform.localPosition = new Vector3(53f, -233f, 0f);
			teleport_button.SetActive(true);
			quests_button.SetActive(true);
			distance_display.SetActive(true);
			on_screen_joystick_bg.SetActive(true);
			perkbuttons.SetActive(true);
			levelbar.SetActive(true);
			WindowPrefabsControl.Instance.DestroyScreen("dev - top left");
			WindowPrefabsControl.Instance.DestroyScreen("dev - bottom center");
			if (!has_shown_example_joystick_this_session)
			{
				ShowJoystickExampleGraphic();
				has_shown_example_joystick_this_session = true;
			}
			else
			{
				on_screen_joystick_bg.GetComponent<Animation>().Stop();
				on_screen_joystick_bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 1f / 255f);
			}
			break;
		case GUI_layout_t.dev_interface:
			market_button.SetActive(false);
			inventory_button.SetActive(false);
			play_styles_button.SetActive(false);
			auto_saving_text.transform.localPosition = new Vector3(53f, -162f, 0f);
			teleport_button.SetActive(true);
			quests_button.SetActive(false);
			distance_display.SetActive(true);
			on_screen_joystick_bg.SetActive(false);
			perkbuttons.SetActive(false);
			levelbar.SetActive(false);
			WindowPrefabsControl.Instance.CreateScreen("dev - top left", WindowPrefabsControl.build_into_t.GAME_CTR);
			WindowPrefabsControl.Instance.CreateScreen("dev - bottom center", WindowPrefabsControl.build_into_t.GAME_CTR);
			DevBuildControl.Instance.RedrawBanditButtons();
			break;
		}
		((RectTransform)notif_1_obj.transform).anchoredPosition = notif_1_start_pos;
		((RectTransform)notif_2_obj.transform).anchoredPosition = notif_2_start_pos;
		if (GameController.Instance.player != null && GameController.Instance.player.GetComponent<SharedCreature>().snapped_to_chair_obj)
		{
			end_sit_button.SetActive(true);
		}
		if (QuestControl.Instance.doing_time_trial)
		{
			WindowPrefabsControl.Instance.GetScreen("QUEST COUNTDOWN").GetComponent<QuestCountdown>().game_elements.alpha = 1f;
			if (WindowPrefabsControl.Instance.GetScreen("QUEST KILL COUNT") != null)
			{
				WindowPrefabsControl.Instance.GetScreen("QUEST KILL COUNT").SetActive(true);
			}
		}
		RefreshCreativeModeButton();
	}

	public void HideGameplayGui()
	{
		top_left_buttons.SetActive(false);
		top_right_buttons.SetActive(false);
		bottom_left_buttons.SetActive(false);
		levelbar.SetActive(false);
		perkbuttons.SetActive(false);
		end_sit_button.SetActive(false);
		WindowPrefabsControl.Instance.DestroyScreen("dev - top left");
		WindowPrefabsControl.Instance.DestroyScreen("dev - bottom center");
		if (QuestControl.Instance.doing_time_trial)
		{
			WindowPrefabsControl.Instance.GetScreen("QUEST COUNTDOWN").GetComponent<QuestCountdown>().game_elements.alpha = 0f;
			if (WindowPrefabsControl.Instance.GetScreen("QUEST KILL COUNT") != null)
			{
				WindowPrefabsControl.Instance.GetScreen("QUEST KILL COUNT").SetActive(false);
			}
		}
		levelbar.GetComponent<Animation>().Stop();
		GameController.Instance.level_up_animation_playing = false;
	}

	public void RedrawSkillPointsSpendableText()
	{
		if (GameController.Instance.skillPointsSpendable == 0)
		{
			text_skillPoints.text = "<color=#cccccc>0</color> <size=33><color=#cccccc>POINTS</color></size>";
		}
		else
		{
			text_skillPoints.text = GameController.Instance.skillPointsSpendable + " <size=33><color=#cccccc>POINTS</color></size>";
		}
	}

	public void RedrawAllStatNibs()
	{
		for (int i = 0; i < GameController.n_stats; i++)
		{
			foreach (GameObject item in instantiated_stat_nibs[i])
			{
				Object.Destroy(item);
			}
			instantiated_stat_nibs[i].Clear();
		}
		for (int j = 0; j < GameController.n_stats; j++)
		{
			int num = GameController.Instance.player_stats[j];
			for (int num2 = num % 6; num2 > 0; num2--)
			{
				CreateStatNib(j);
			}
			RedrawStatName(j, num);
		}
	}

	public void CreateStatNib(int index)
	{
		GameObject gameObject = Object.Instantiate(GameController.Instance.type_levelMeter_nib);
		instantiated_stat_nibs[index].Add(gameObject);
		gameObject.transform.SetParent(GameController.Instance.stat_meters[index].transform);
		gameObject.transform.rotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one;
		gameObject.transform.localPosition = new Vector3((float)(instantiated_stat_nibs[index].Count * 40 - 40) + 61.5f, -11.3f, 0f);
		gameObject.GetComponent<Image>().color = GameController.Instance.nibColors[index];
	}

	public void RedrawStatName(int meter_index, int set_to)
	{
		string text;
		switch (meter_index)
		{
		case 0:
			text = "Mining";
			break;
		case 1:
			text = "Health Recharge";
			break;
		case 2:
			text = "Health";
			break;
		case 3:
			text = "Attack";
			break;
		case 4:
			text = "Accuracy";
			break;
		case 5:
			text = "Crafting";
			break;
		case 6:
			text = "Power Recharge";
			break;
		case 7:
			text = "Dodge";
			break;
		default:
			text = "?";
			break;
		}
		TextMeshProUGUI component = GameController.Instance.stat_meters[meter_index].transform.Find("skill_title").gameObject.GetComponent<TextMeshProUGUI>();
		if (set_to == 0)
		{
			component.text = "<color=#ffffff>" + text + "</color>";
		}
		else
		{
			component.text = "<color=#ffffff>" + text + " ~</color> " + set_to;
		}
	}

	private bool OnlyShowOneNotif()
	{
		return false;
	}

	public void DisableTeleporterButton()
	{
		CustomTeleporterControl.Instance.disable_teleport_button = true;
		teleport_button.GetComponent<CanvasGroup>().alpha = 0.2f;
		MaterialSetUtil.SetMaterial(teleporter_icon, mat_teleport_icon_inactive);
	}

	public void EnableTeleporterButton()
	{
		CustomTeleporterControl.Instance.disable_teleport_button = false;
		teleport_button.GetComponent<CanvasGroup>().alpha = 1f;
		MaterialSetUtil.SetMaterial(teleporter_icon, mat_teleport_icon_active);
	}

	public void DrawComboText()
	{
		GameObject gameObject = GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.gameObject;
		string text = "";
		if (gameObject.GetComponent<LiteModel>().original.creatures_that_made_me_TRANSLATED.Count == 2)
		{
			text = GameController.first_upper(gameObject.GetComponent<LiteModel>().original.creatures_that_made_me_TRANSLATED[0]) + " + " + GameController.first_upper(gameObject.GetComponent<LiteModel>().original.creatures_that_made_me_TRANSLATED[1]);
		}
		txt_GUI_player_combo.text = text;
	}

	public void ClickNotifA()
	{
		PopupControl.Instance.SetButtonWasPressed();
		if (on_A_click != null)
		{
			on_A_click.OnClick();
		}
	}

	public void ClickNotifB()
	{
		PopupControl.Instance.SetButtonWasPressed();
		if (on_B_click != null)
		{
			on_B_click.OnClick();
		}
	}

	private void SetNotifGraphic(int i, InventoryItem item)
	{
		switch (i)
		{
		case 1:
			notif_1_BG.SetActive(false);
			notif_1_overlay.gameObject.SetActive(false);
			notif_1_item.gameObject.SetActive(true);
			notif_1_item.RedrawBasicIgnorePremium(item, 1);
			break;
		case 2:
			notif_2_BG.gameObject.SetActive(false);
			notif_2_overlay.gameObject.SetActive(false);
			notif_2_item.gameObject.SetActive(true);
			notif_2_item.RedrawBasicIgnorePremium(item, 1);
			item_2 = item;
			break;
		}
	}

	private void SetNotifGraphic(int i, Sprite sprite)
	{
		switch (i)
		{
		case 1:
			if (sprite != null)
			{
				notif_1_BG.SetActive(true);
				notif_1_overlay.gameObject.SetActive(true);
				notif_1_overlay.sprite = sprite;
			}
			else
			{
				notif_1_BG.SetActive(false);
				notif_1_overlay.gameObject.SetActive(false);
			}
			notif_1_item.gameObject.SetActive(false);
			break;
		case 2:
			if (sprite != null)
			{
				notif_2_BG.SetActive(true);
				notif_2_overlay.gameObject.SetActive(true);
				notif_2_overlay.sprite = sprite;
			}
			else
			{
				notif_2_BG.SetActive(false);
				notif_2_overlay.gameObject.SetActive(false);
			}
			notif_2_item.gameObject.SetActive(false);
			break;
		}
	}

	public void HideAllNotifs()
	{
		notif_1_life = 0f;
		notif_1_obj.GetComponent<Animation>().Stop();
		notif_1_obj.gameObject.SetActive(false);
		notif_2_life = 0f;
		notif_2_obj.GetComponent<Animation>().Stop();
		notif_2_obj.gameObject.SetActive(false);
	}

	private void BumpNotif()
	{
		bool activeInHierarchy = notif_2_item.gameObject.activeInHierarchy;
		GameObject gameObject = notif_1_item.gameObject;
		if (activeInHierarchy)
		{
			gameObject.SetActive(true);
			notif_1_item.RedrawBasicIgnorePremium(item_2, 1);
		}
		else
		{
			gameObject.SetActive(false);
		}
		notif_1_BG.gameObject.SetActive(notif_2_BG.gameObject.activeInHierarchy);
		bool activeInHierarchy2 = notif_2_overlay.gameObject.activeInHierarchy;
		GameObject gameObject2 = notif_1_overlay.gameObject;
		if (activeInHierarchy2)
		{
			gameObject2.SetActive(true);
			notif_1_overlay.sprite = notif_2_overlay.sprite;
		}
		else
		{
			gameObject2.SetActive(false);
		}
		notif_1_text.text = notif_2_text.text;
		notif_1_obj.rectTransform.sizeDelta = notif_2_obj.rectTransform.sizeDelta;
		notif_1_obj.gameObject.GetComponent<Animation>().Stop();
		notif_1_obj.transform.localScale = Vector3.one;
		notif_1_obj.GetComponent<CanvasGroup>().alpha = 1f;
		notif_2_obj.GetComponent<Animation>().Stop();
		notif_2_obj.gameObject.SetActive(false);
		notif_1_life = notif_2_life;
		on_A_click = on_B_click;
	}

	public void ShowNotif(string text, OnNotifClick on_click)
	{
		ShowNotif(text, (Sprite)null, on_click);
	}

	public void ShowNotif(string str, InventoryItem item, int count, OnNotifClick on_click)
	{
		float num = notif_1_life;
		ShowNotif(str, (Sprite)null, on_click);
		SetNotifGraphic((num == 0f) ? 1 : 2, item);
	}

	public void ShowNotif(string str, Sprite notif_img, OnNotifClick on_click)
	{
		if (notif_1_life == 0f)
		{
			notif_1_obj.gameObject.SetActive(true);
			notif_1_obj.GetComponent<Animation>().Stop();
			notif_1_obj.GetComponent<Animation>().Play("show-notif");
			notif_1_text.text = str;
			float preferredWidth = notif_1_text.preferredWidth;
			RectTransform rectTransform = notif_1_obj.rectTransform;
			float x = Mathf.Clamp(preferredWidth + pad, 180f, 400f);
			rectTransform.sizeDelta = new Vector2(x, notif_1_obj.rectTransform.sizeDelta.y);
			if (notif_img != null)
			{
				SetNotifGraphic(1, notif_img);
			}
			else
			{
				notif_1_BG.gameObject.SetActive(false);
				notif_1_overlay.gameObject.SetActive(false);
				notif_1_item.gameObject.SetActive(false);
			}
			notif_1_life = 420f;
			on_A_click = on_click;
			return;
		}
		if (notif_2_life != 0f)
		{
			BumpNotif();
		}
		notif_2_obj.gameObject.SetActive(true);
		notif_2_obj.GetComponent<Animation>().Stop();
		notif_2_obj.GetComponent<Animation>().Play("show-notif");
		notif_2_text.text = str;
		float preferredWidth2 = notif_2_text.preferredWidth;
		RectTransform rectTransform2 = notif_2_obj.rectTransform;
		float x2 = Mathf.Clamp(preferredWidth2 + pad, 180f, 400f);
		rectTransform2.sizeDelta = new Vector2(x2, notif_2_obj.rectTransform.sizeDelta.y);
		if (notif_img != null)
		{
			SetNotifGraphic(2, notif_img);
		}
		else
		{
			notif_2_BG.gameObject.SetActive(false);
			notif_2_overlay.gameObject.SetActive(false);
			notif_2_item.gameObject.SetActive(false);
		}
		notif_2_life = 420f;
		on_B_click = on_click;
	}

	private notif_index GetEmptyNotifSlot()
	{
		if (notif_1_life == 0f)
		{
			return notif_index.neither_in_use;
		}
		if (notif_2_life == 0f)
		{
			return notif_index.notif1_in_use;
		}
		return notif_index.both_in_use;
	}

	private void FixedUpdate()
	{
		if (notif_1_life > 0f)
		{
			notif_1_life -= 1f;
			if (notif_1_life == 30f)
			{
				notif_1_obj.GetComponent<Animation>().Stop();
				notif_1_obj.GetComponent<Animation>().Play("hide-notif");
			}
			else if (notif_1_life == 1f)
			{
				if (notif_2_life == 0f)
				{
					notif_1_obj.GetComponent<Animation>().Stop();
					notif_1_obj.gameObject.SetActive(false);
				}
				else
				{
					BumpNotif();
					notif_2_life = 0f;
				}
			}
		}
		if (notif_2_life > 0f)
		{
			notif_2_life -= 1f;
			if (notif_2_life == 30f)
			{
				notif_2_obj.GetComponent<Animation>().Stop();
				notif_2_obj.GetComponent<Animation>().Play("hide-notif");
			}
			else if (notif_2_life == 1f)
			{
				notif_2_obj.GetComponent<Animation>().Stop();
				notif_2_obj.gameObject.SetActive(false);
			}
		}
	}


	public Canvas canvas;


	public GameObject scaled_parent;


	public GameObject play_styles_button;


	public GameObject on_screen_joystick_bg;


	public bool has_shown_example_joystick_this_session;


	public GameObject on_screen_joystick_example_graphic;


	public GameObject on_screen_joystick_inner;


	public GameObject slotA_main;


	public GameObject slotB_main;


	public TextMeshProUGUI mana_text;


	public Image mana_foreground;


	public Image mana_mask;


	private Vector2 mana_mask_start_pos;


	private Vector2 mana_overlay_start_pos;


	public GameObject mana_meter;


	private bool example_joystick_visible;


	public List<GameObject> destroy_on_hide_GUI = new List<GameObject>();


	public bool show_play_styles_button => true;


	public void UpdateManaVisual()
	{
		float mana_available = PerkControl.Instance.mana_available;
		mana_text.text = (int)mana_available + "%";
		float num = mana_available / PerkControl.Instance.MaxManaWithModifiers();
		mana_mask.rectTransform.sizeDelta = new Vector2(100f, num * 100f);
		float num2 = 1f - num;
		mana_mask.transform.localPosition = mana_mask_start_pos + Vector2.down * num2 * 50f;
		mana_foreground.transform.localPosition = mana_overlay_start_pos + num2 * Vector2.up * 50f;
	}


	public void UpdateMainSlotsColor()
	{
		float mana_available = PerkControl.Instance.mana_available;
		string perk_slot_A = PerkControl.Instance.perk_slot_A;
		string perk_slot_B = PerkControl.Instance.perk_slot_B;
		Color unavailable_for_casting = PerkControl.Instance.unavailable_for_casting;
		Color available_for_casting = PerkControl.Instance.available_for_casting;
		PerkData perkDataForInfoDisplay = PerkControl.Instance.GetPerkDataForInfoDisplay(perk_slot_A);
		int perkLevel = PerkControl.Instance.GetPerkLevel(perk_slot_A);
		PerkData perkDataForInfoDisplay2 = PerkControl.Instance.GetPerkDataForInfoDisplay(perk_slot_B);
		int perkLevel2 = PerkControl.Instance.GetPerkLevel(perk_slot_B);
		slotA_main.GetComponent<Image>().color = (((float)perkDataForInfoDisplay.GetManaCost(perkLevel) <= mana_available) ? available_for_casting : unavailable_for_casting);
		slotB_main.GetComponent<Image>().color = (((float)perkDataForInfoDisplay2.GetManaCost(perkLevel2) <= mana_available) ? available_for_casting : unavailable_for_casting);
	}


	public void RedrawEquippedPerkSlots()
	{
		string perk_slot_A = PerkControl.Instance.perk_slot_A;
		int perkLevel = PerkControl.Instance.GetPerkLevel(perk_slot_A);
		if (perkLevel > 0 && perk_slot_A != "")
		{
			slotA_main.SetActive(true);
			ResourceControl.Instance.AssignPerkSprite(perk_slot_A, slotA_main.GetComponent<Image>());
			GameObject gameObject = slotA_main.transform.Find("Image").gameObject;
			if (perkLevel > 1)
			{
				gameObject.SetActive(true);
				slotA_main.transform.Find("Image").Find("Text").gameObject.GetComponent<TextMeshProUGUI>().text = perkLevel.ToString() ?? "";
			}
			else
			{
				gameObject.SetActive(false);
			}
		}
		else
		{
			slotA_main.SetActive(false);
		}
		string perk_slot_B = PerkControl.Instance.perk_slot_B;
		int perkLevel2 = PerkControl.Instance.GetPerkLevel(perk_slot_B);
		if (perkLevel2 > 0 && perk_slot_B != "")
		{
			slotB_main.SetActive(true);
			ResourceControl.Instance.AssignPerkSprite(perk_slot_B, slotB_main.GetComponent<Image>());
			GameObject gameObject2 = slotB_main.transform.Find("Image").gameObject;
			if (perkLevel2 > 1)
			{
				gameObject2.SetActive(true);
				slotB_main.transform.Find("Image").Find("Text").gameObject.GetComponent<TextMeshProUGUI>().text = perkLevel2.ToString() ?? "";
			}
			else
			{
				gameObject2.SetActive(false);
			}
			mana_meter.transform.localPosition = new Vector3(-170f, 136f, 0f);
		}
		else
		{
			slotB_main.SetActive(false);
			mana_meter.transform.localPosition = new Vector3(-85f, 127f, 0f);
		}
		UpdateMainSlotsColor();
	}


	public void ShowJoystickExampleGraphic()
	{
		example_joystick_visible = true;
		on_screen_joystick_example_graphic.SetActive(true);
		on_screen_joystick_inner.SetActive(false);
		on_screen_joystick_bg.GetComponent<Animation>().Stop();
		on_screen_joystick_bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.15f);
	}


	public void HideJoystickExampleGraphic()
	{
		if (example_joystick_visible)
		{
			example_joystick_visible = false;
			on_screen_joystick_example_graphic.SetActive(false);
			on_screen_joystick_bg.GetComponent<Animation>().Play();
		}
	}


	public bool PlayerHasCreativeModePurchase()
	{
		if (PlayerData.Instance == null)
		{
			return false;
		}
		if (InAppPurchaseUtils.Instance == null)
		{
			return PlayerData.Instance.GetGlobalShort("creative_mode") == 1;
		}
		return InAppPurchaseUtils.Instance.IsPurchased("creative_mode", "");
	}


	public void DisableCreativeModeButton()
	{
		if (CreativeModeControl.Instance != null && CreativeModeControl.Instance.creative_button_obj_gui != null)
		{
			CreativeModeControl.Instance.creative_button_obj_gui.SetActive(false);
		}
	}


	public void EnableCreativeModeButton()
	{
		if (CreativeModeControl.Instance != null && CreativeModeControl.Instance.creative_button_obj_gui != null)
		{
			CreativeModeControl.Instance.creative_button_obj_gui.SetActive(true);
		}
	}


	public void RefreshCreativeModeButton()
	{
		if (!PlayerHasCreativeModePurchase())
		{
			DisableCreativeModeButton();
			return;
		}
		EnableCreativeModeButton();
		if (CreativeModeControl.Instance != null)
		{
			CreativeModeControl.Instance.RefreshCreativeModeButtonVisual();
		}
	}


	public void UpdateCoordinateDisplay(int chunk_x, int chunk_z)
	{
		if (ZoneDataControl.Instance.curr_zonedata.house_item.GetString("quest_miniworld") == "true")
		{
			coordinateDisplay2.text = "???";
		}
		else
		{
			coordinateDisplay2.text = chunk_x + ", " + chunk_z;
		}
	}


	public void UpdateDepthDisplay()
	{
		if (ZoneDataControl.Instance.curr_zonedata.house_item.GetString("quest_miniworld") == "true")
		{
			coordinateDisplay.text = "???";
		}
		else if (GameController.Instance.player != null)
		{
			coordinateDisplay.text = GameController.Instance.DepthAt(GameController.Instance.player.transform.position).ToString("F0") + "<size=21> M</size>";
		}
	}


	public void GiveAllOverheads()
	{
		foreach (KeyValuePair<string, GameObject> active_combatant in MobControl.Instance.active_combatants)
		{
			GameObject value = active_combatant.Value;
			if (value.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature && value != GameController.Instance.player && value.GetComponent<SharedCreature>().levelDisplay == null)
			{
				value.GetComponent<SharedCreature>().RedrawLevelDisplay();
			}
		}
		foreach (KeyValuePair<string, GameObject> active_interactible in ChunkControl.Instance.active_interactibles)
		{
			Interactable component = active_interactible.Value.GetComponent<Interactable>();
			if (component == null)
			{
				continue;
			}
			if (component.replace_for != null)
			{
				component = component.replace_for.GetComponent<Interactable>();
			}
			if (component.icon_spr != null || component.icon2_spr != null)
			{
				component.RedrawOverheadIcon();
			}
		}
		MovementInteractionControl.Instance.SetThirdPersonOverheadsAllowed(true);
	}


	private IEnumerator PeriodicallyTrim()
	{
		while (true)
		{
			yield return new WaitForSeconds(2f);
			for (int i = destroy_on_hide_GUI.Count - 1; i >= 0; i--)
			{
				if (destroy_on_hide_GUI[i] == null)
				{
					destroy_on_hide_GUI.RemoveAt(i);
				}
			}
		}
	}


	public void DestroyAllOverheads()
	{
		foreach (GameObject item in destroy_on_hide_GUI)
		{
			if (item != null)
			{
				Object.Destroy(item);
			}
		}
		destroy_on_hide_GUI.Clear();
		MovementInteractionControl.Instance.SetThirdPersonOverheadsAllowed(false);
	}
}
