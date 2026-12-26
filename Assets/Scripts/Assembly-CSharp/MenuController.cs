using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
	public static MenuController Instance;

	public TextMeshProUGUI text_show_errors;

	public const int curr_terms_version = 12;

	public TextMeshProUGUI[] text_to_translate;

	public GameObject[] change_font_on_translate;

	public static bool on_press_back_to_menu = false;

	public GameObject edit_slot_popup;

	public GameObject edit_slot_popup_arrow;

	public GameObject generic_menu_elements;

	public GameObject singleplayer_menu;

	public GameObject settings_menu;

	public GameObject more_stuff_menu;

	public GameObject graphics_settings_menu;

	public GameObject audio_settings_menu;

	public GameObject language_menu;

	public TextMeshProUGUI settings_version;

	public TextMeshProUGUI submenu_header;

	public Color slot_active;

	public Color slot_header_active;

	public GameObject[] sp_slots;

	public GameObject[] sp_creatures;

	public GameObject delete_general_button;

	public bool in_sumenu;

	public Image[] language_buttons;

	public Color option_selected;

	public Color option_deselected;

	public Color text_selected;

	public Color text_deselected;

	public Color audio_enabled;

	public Color audio_muted;

	public GameObject[] graphics_level_buttons;

	public GameObject[] upgrade_version_buttons;

	public Sprite spr_audio_enabled;

	public Sprite spr_audio_muted;

	public Sprite[] graphics_level_sprites;

	public Image graphics_sample_screenshot;

	public TextMeshProUGUI graphics_about_text;

	public TextMeshProUGUI graphics_about_text_R;

	public GameObject[] volumeSlider_BGmusic;

	public GameObject[] volumeSlider_sfx;

	public GameObject[] volumeSlider_footsteps;

	public GameObject[] volumeSlider_musicBoxes;

	public GameObject back_button;

	private Vector2 arrow_default_pos;

	private int editing_slot_id = -1;

	private Color slot_header_inactive;

	private Color slot_inactive;

	public GameObject puke;

	public TextMeshProUGUI narwhal_text;

	private GameObject narwhal_parent;

	private bool dialog_changeable = true;

	private int DIALOG_STATE;

	public string[] menu_creatures;

	private float currentMouseX;

	private float currentMouseY;

	public Camera menu_camera;

	private bool spinning = true;

	private float tick = 0.4f;

	private void NoteMustUpdateBy(DateTime must_update_by)
	{
		PlayerPrefs.SetString("must_update_by", must_update_by.ToString("o"));
		PlayerPrefs.SetString("last_updated_version", Application.version);
	}

	public void PressToggleShowErrors()
	{
		int num = PlayerPrefs.GetInt("show_errors");
		ConsoleControl.Instance.show_errors = num != 1;
		PlayerPrefs.SetInt("show_errors", (num != 1) ? 1 : 0);
		OnShowErrorsChanged();
	}

	private void OnShowErrorsChanged()
	{
		if (!ConsoleControl.Instance.show_errors)
		{
			text_show_errors.text = "Show Error Log: <color=#aaaaaa>OFF</color>";
			ConsoleControl.Instance.debug_log_obj.SetActive(false);
		}
		else
		{
			text_show_errors.text = "Show Error Log: <color=#ffffff>ON</color>";
			ConsoleControl.Instance.debug_log_obj.SetActive(true);
		}
	}

	private void ShowUpdatePopup()
	{
		PopupControl.Instance.on_yes_pressed = delegate
		{
			PopupControl.Instance.GotoGamePage();
		};
		string text = TranslationControl.Instance.TranslateGeneral("You have not updated your game in a while...", "Menu");
		string text2 = TranslationControl.Instance.TranslateGeneral("Would you like to check if new content is available?", "Menu");
		PopupControl.Instance.ShowYesNo(text + "\n" + text2, PopupControl.context.yesno_ACTION);
	}

	public void TranslateMenuElements()
	{
		for (int i = 0; i < text_to_translate.Length; i++)
		{
			TextMeshProUGUI text = text_to_translate[i];
			text.text = TranslationControl.Instance.TranslateGeneral(text.text, "Menu");
		}
		switch (TranslationControl.Instance.use_language)
		{
		case TranslationControl.languages.English:
		case TranslationControl.languages.Russian:
		case TranslationControl.languages.Portuguese:
		case TranslationControl.languages.Indonesian:
		case TranslationControl.languages.Spanish:
		case TranslationControl.languages.Thai:
		case TranslationControl.languages.Arabic:
		case TranslationControl.languages.German:
		case TranslationControl.languages.Japanese:
		case TranslationControl.languages.Korean:
		case TranslationControl.languages.Polish:
		case TranslationControl.languages.Turkish:
		case TranslationControl.languages.Vietnamese:
		case TranslationControl.languages.French:
		case TranslationControl.languages.Italian:
			ResourceControl.Instance.AssignMenuTitleImage(TranslationControl.Instance.use_language.ToString(), menu_title);
			break;
		}
		string file_name = "";
		switch (TranslationControl.Instance.use_language)
		{
		case TranslationControl.languages.English:
			file_name = "English-random_expressions";
			break;
		case TranslationControl.languages.Russian:
		case TranslationControl.languages.Portuguese:
		case TranslationControl.languages.Indonesian:
		case TranslationControl.languages.Spanish:
		case TranslationControl.languages.Thai:
		case TranslationControl.languages.Arabic:
		case TranslationControl.languages.German:
		case TranslationControl.languages.Japanese:
		case TranslationControl.languages.Korean:
		case TranslationControl.languages.Polish:
		case TranslationControl.languages.Turkish:
		case TranslationControl.languages.Vietnamese:
		case TranslationControl.languages.French:
		case TranslationControl.languages.Italian:
		{
			string text2 = TranslationControl.Instance.use_language.ToString();
			file_name = "Translations/lang-" + text2 + "/" + text2 + "-random_expressions";
			break;
		}
		}
		bool file_exists = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines(file_name, ref file_exists);
		if (!file_exists)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (string item in textFileLines)
		{
			if (!Startup.StringNullOrWhitespace(item))
			{
				list.Add(item);
			}
		}
		sub_title_expression.text = "\"" + list[curr_sub_text_expression].Trim() + "\"";
	}

	public void InvertedTranslateMenuElements()
	{
		for (int i = 0; i < text_to_translate.Length; i++)
		{
			TextMeshProUGUI text = text_to_translate[i];
			text.text = TranslationControl.Instance.TranslateGeneralBackwards(text.text, "Menu");
		}
	}

	public void ClickLanguageButton(int button_id)
	{
		if (TranslationControl.Instance.use_language != TranslationControl.languages.English)
		{
			InvertedTranslateMenuElements();
			AdvertUtils.Instance.InvertedTranslateMysteryBoxText();
		}
		switch (button_id)
		{
		case 0:
			TranslationControl.Instance.use_language = TranslationControl.languages.English;
			PlayerData.Instance.SetGlobalString("LANG", "ENGLISH");
			break;
		case 1:
			TranslationControl.Instance.use_language = TranslationControl.languages.Portuguese;
			PlayerData.Instance.SetGlobalString("LANG", "PORTUGUESE");
			break;
		case 2:
			TranslationControl.Instance.use_language = TranslationControl.languages.Russian;
			PlayerData.Instance.SetGlobalString("LANG", "RUSSIAN");
			break;
		case 3:
			TranslationControl.Instance.use_language = TranslationControl.languages.Indonesian;
			PlayerData.Instance.SetGlobalString("LANG", "INDONESIAN");
			break;
		case 4:
			TranslationControl.Instance.use_language = TranslationControl.languages.Spanish;
			PlayerData.Instance.SetGlobalString("LANG", "SPANISH");
			break;
		case 5:
			TranslationControl.Instance.use_language = TranslationControl.languages.Thai;
			PlayerData.Instance.SetGlobalString("LANG", "THAI");
			break;
		case 6:
			TranslationControl.Instance.use_language = TranslationControl.languages.Arabic;
			PlayerData.Instance.SetGlobalString("LANG", "ARABIC");
			break;
		case 7:
			TranslationControl.Instance.use_language = TranslationControl.languages.German;
			PlayerData.Instance.SetGlobalString("LANG", "GERMAN");
			break;
		case 8:
			TranslationControl.Instance.use_language = TranslationControl.languages.Japanese;
			PlayerData.Instance.SetGlobalString("LANG", "JAPANESE");
			break;
		case 9:
			TranslationControl.Instance.use_language = TranslationControl.languages.Korean;
			PlayerData.Instance.SetGlobalString("LANG", "KOREAN");
			break;
		case 10:
			TranslationControl.Instance.use_language = TranslationControl.languages.Polish;
			PlayerData.Instance.SetGlobalString("LANG", "POLISH");
			break;
		case 11:
			TranslationControl.Instance.use_language = TranslationControl.languages.Turkish;
			PlayerData.Instance.SetGlobalString("LANG", "TURKISH");
			break;
		case 12:
			TranslationControl.Instance.use_language = TranslationControl.languages.Vietnamese;
			PlayerData.Instance.SetGlobalString("LANG", "VIETNAMESE");
			break;
		case 13:
			TranslationControl.Instance.use_language = TranslationControl.languages.French;
			PlayerData.Instance.SetGlobalString("LANG", "FRENCH");
			break;
		case 14:
			TranslationControl.Instance.use_language = TranslationControl.languages.Italian;
			PlayerData.Instance.SetGlobalString("LANG", "ITALIAN");
			break;
		}
		RedrawLanguageScreen(button_id);
		CreatureMorpher.Instance.ClearAllHybridPrefabs();
		puke.transform.SetParent(null);
		UnityEngine.Object.Destroy(narwhal_parent);
		CreateNarwhal();
		TranslateMenuElements();
		AdvertUtils.Instance.TranslateMysteryBoxText();
	}

	public void PressCommunity()
	{
		string text = PlayerPrefs.GetString("age_gate");
		if (text == "is_child")
		{
			Cancel();
			int num = PlayerPrefs.GetInt("age_gate_min_age");
			string message = TranslationControl.Instance.TranslateGeneral("You cannot access the Community, since you specified that you are not <b>13 or older</b>!", "Menu").Replace("13", num.ToString());
			PopupControl.Instance.ShowMessage(message, PopupControl.context.message);
		}
		else if (text == "is_adult")
		{
			Application.OpenURL("https://www.reddit.com/r/HybridAnimalsGame/");
		}
	}

	public void PressMoreGames()
	{
		Application.OpenURL(developer_page_url);
	}

	public void StartDeletingSlot(int index)
	{
		PopupControl.Instance.ShowConnecting("Deleting (0%)", PopupControl.context.loading_NO_TIMEOUT);
		StartCoroutine(DelayedDeleteSlot(index));
	}

	private IEnumerator DelayedDeleteSlot(int index)
	{
		yield return new WaitForSeconds(0.1f);
		PlayerData.Instance.DeleteSlot(index, OnDeleteSlotComplete);
	}

	public void OnDeleteSlotComplete()
	{
		DrawSlot(PlayerData.Instance.slot_being_deleted, false);
		PopupControl.Instance.HideAll();
		Instance.PressPlay(false);
	}

	public void ClickTermsOfUse()
	{
		Application.OpenURL("https://www.abstractsoftwares.com/hybrid-animals-terms");
	}

	public void ClickSaveSlot(int index)
	{
		if (editing_slot_id == -1)
		{
			AudioControl.Instance.PlayGenericClick();
			EnterGame(index);
		}
	}

	public void StartMenuJoin()
	{
		StartCoroutine(DelayedMenuJoin());
	}

	public IEnumerator DelayedMenuJoin()
	{
		yield return new WaitForSeconds(0.1f);
		if (!in_sumenu)
		{
			PressPlay();
		}
		back_button.SetActive(false);
		submenu_header.text = "PICK AN ANIMAL TO JOIN WITH";
	}

	private bool TryOpenSubmenu(string overhead_txt)
	{
		if (in_sumenu)
		{
			return false;
		}
		if (PopupControl.Instance.popup_open || PopupControl.Instance.GetButtonWasPressed())
		{
			return false;
		}
		PopupControl.Instance.SetButtonWasPressed();
		in_sumenu = true;
		AudioControl.Instance.PlayGenericClick();
		PopupControl.Instance.black_background.SetActive(true);
		generic_menu_elements.SetActive(true);
		submenu_header.text = TranslationControl.Instance.TranslateGeneral(overhead_txt, "Menu");
		return true;
	}

	public void ClickSettingsSymbol()
	{
		if (!TryOpenSubmenu("SETTINGS"))
		{
			return;
		}
		settings_menu.SetActive(true);
		string text = "";
		string path = Path.Combine(Startup.persistentDataPath, "Terms.txt");
		if (File.Exists(path))
		{
			string[] array = File.ReadAllLines(path);
			string text2 = array[0].Replace("Version accepted: ", "");
			string text3 = array[1].Replace("Date accepted: ", "");
			text = text3 + " (v." + text2 + ")";
		}
		settings_version.gameObject.SetActive(true);
		settings_version.text = "<color=#ffffff>Game Version </color>" + Application.version + "\n<color=#ffffff>T&C </color>" + text;
	}

	public void ClickLanguageSettings()
	{
		settings_menu.SetActive(false);
		language_menu.SetActive(true);
		settings_version.gameObject.SetActive(false);
		submenu_header.text = "LANGUAGE";
		int selected;
		switch (TranslationControl.Instance.use_language)
		{
		case TranslationControl.languages.Russian:
			selected = 2;
			break;
		case TranslationControl.languages.Portuguese:
			selected = 1;
			break;
		case TranslationControl.languages.Indonesian:
		case TranslationControl.languages.Spanish:
		case TranslationControl.languages.Thai:
		case TranslationControl.languages.Arabic:
		case TranslationControl.languages.German:
		case TranslationControl.languages.Japanese:
		case TranslationControl.languages.Korean:
		case TranslationControl.languages.Polish:
		case TranslationControl.languages.Turkish:
		case TranslationControl.languages.Vietnamese:
		case TranslationControl.languages.French:
		case TranslationControl.languages.Italian:
			selected = (int)TranslationControl.Instance.use_language;
			break;
		default:
			selected = 0;
			break;
		}
		RedrawLanguageScreen(selected);
	}

	private void RedrawLanguageScreen(int selected)
	{
		submenu_header.text = TranslationControl.Instance.TranslateGeneral("LANGUAGE", "Menu");
		for (int i = 0; i < language_buttons.Length; i++)
		{
			if (selected == i)
			{
				language_buttons[i].color = option_selected;
			}
			else
			{
				language_buttons[i].color = option_deselected;
			}
		}
	}

	private void EnableGraphicsLevelButton(int option)
	{
		if (option != 0)
		{
			graphics_level_buttons[option].GetComponent<Image>().color = option_selected;
			graphics_level_buttons[option].transform.Find("Text").GetComponent<TextMeshProUGUI>().color = text_selected;
		}
	}

	private void DisableGraphicsLevelButton(int option)
	{
		if (option != 0)
		{
			graphics_level_buttons[option].GetComponent<Image>().color = option_deselected;
			graphics_level_buttons[option].transform.Find("Text").GetComponent<TextMeshProUGUI>().color = text_deselected;
		}
	}

	private void EnableUpgradeLevelButton(int index)
	{
		upgrade_version_buttons[index].GetComponent<Image>().color = option_selected;
		upgrade_version_buttons[index].transform.Find("Text").GetComponent<TextMeshProUGUI>().color = text_selected;
	}

	private void DisableUpgradeLevelButton(int index)
	{
		upgrade_version_buttons[index].GetComponent<Image>().color = option_deselected;
		upgrade_version_buttons[index].transform.Find("Text").GetComponent<TextMeshProUGUI>().color = text_deselected;
	}

	public void SetGraphicsLevel(int new_graphics_level)
	{
		if ((uint)(new_graphics_level - 5) < 2u && GraphicsControl.IsAndroid11OrLower())
		{
			PopupControl.Instance.ShowMessage("'High' and 'Very High' graphics are unavailable on this device. Please try a lower setting, or play on a newer device.", PopupControl.context.message);
			return;
		}
		int num = (int)GraphicsControl.Instance.GraphicsLevel_();
		PlayerPrefs.SetInt("GraphicsLevel", new_graphics_level);
		RedrawGraphicsScreen();
		if (num != new_graphics_level)
		{
			GraphicsControl.Instance.CapPixels();
		}
	}

	private void RedrawGraphicsScreen()
	{
		if (GraphicsControl.IsAndroid11OrLower())
		{
			graphics_level_buttons[5].GetComponent<CanvasGroup>().alpha = 0.2f;
			graphics_level_buttons[6].GetComponent<CanvasGroup>().alpha = 0.2f;
		}
		int num = (int)GraphicsControl.Instance.GraphicsLevel_();
		for (int i = 0; i < graphics_level_buttons.Length; i++)
		{
			if (num == i)
			{
				EnableGraphicsLevelButton(num);
			}
			else
			{
				DisableGraphicsLevelButton(i);
			}
		}
		bool flag = (uint)(num - 5) < 2u;
		string text = "" + ((num == 6) ? "Shadows: <color=#00ff00>Detailed</color>\n" : (((num & -2) == 4) ? "Shadows: <color=#ffbb00>Basic</color>\n" : "Shadows: <color=#ff0000>OFF</color>\n"));
		text = text + "Light effects: " + (GraphicsControl.Instance.ShowLightingEffects() ? "<color=#00ff00>ON</color>" : "<color=#ff0000>OFF</color>") + "\n";
		text += (((uint)(num - 3) >= 4u) ? "Particles: <color=#ff0000>33%</color>\n" : ((num == 3) ? "Particles: <color=#ffbb00>66%</color>\n" : "Particles: <color=#00ff00>100%</color>\n"));
		int num2 = (int)(GraphicsControl.Instance.GetResolutionMod() * 100f);
		if ((uint)(num - 1) < 6u)
		{
			string text2 = ((num >= 5) ? "Resolution: <color=#00ff00>" : ((num >= 3) ? "Resolution: <color=#ffbb00>" : "Resolution: <color=#ff0000>"));
			text = text + text2 + num2 + "%</color>";
		}
		graphics_about_text.text = text;
		string text3;
		if (flag)
		{
			text3 = "" + "Animations: <color=#00ff00>Smooth</color>\n";
			text3 += "Render Dist: <color=#00ff00>Always High</color>\n";
		}
		else
		{
			text3 = "" + (((uint)(num - 3) > 1u) ? "Animations: <color=#ff0000>Choppy</color>\n" : "Animations: <color=#ffbb00>Reduced</color>\n");
			text3 += ((num == 4) ? "Render Dist: <color=#ffbb00>Varies</color>\n" : "Render Dist: <color=#ff0000>Always Low</color>\n");
		}
		text3 += ((flag || num == 4) ? "Item Render: <color=#00ff00>Fast</color>\n" : ((num == 3) ? "Item Render: <color=#ffbb00>Slow</color>\n" : "Item Render: <color=#ff0000>Slowest</color>\n"));
		text3 = text3 + "Fog: " + (GraphicsControl.Instance.CanHandleFog() ? "<color=#00ff00>ON</color>" : "<color=#ff0000>OFF</color>") + "\n";
		graphics_about_text_R.text = text3;
		ResourceControl.Instance.AssignGraphicsLevelScreenshot("level-" + num, graphics_sample_screenshot);
	}

	private void RedrawAllSfxSliders()
	{
		RedrawSfxSlider(volumeSlider_BGmusic, PlayerPrefs.GetInt("volume_BGmusic"));
		RedrawSfxSlider(volumeSlider_sfx, PlayerPrefs.GetInt("volume_sfx"));
		RedrawSfxSlider(volumeSlider_footsteps, PlayerPrefs.GetInt("volume_footsteps"));
		RedrawSfxSlider(volumeSlider_musicBoxes, PlayerPrefs.GetInt("volume_musicBoxes"));
	}

	private void RedrawSfxSlider(GameObject[] sliders, int level)
	{
		for (int i = 1; i < sliders.Length - 1; i++)
		{
			Image component = sliders[i].GetComponent<Image>();
			if (i > level)
			{
				component.color = option_deselected;
			}
			else
			{
				component.color = option_selected;
			}
		}
		Image component2 = sliders[sliders.Length - 1].GetComponent<Image>();
		if (level == 0)
		{
			component2.sprite = spr_audio_muted;
			sliders[sliders.Length - 1].GetComponent<Image>().color = audio_muted;
		}
		else
		{
			component2.sprite = spr_audio_enabled;
			sliders[sliders.Length - 1].GetComponent<Image>().color = audio_enabled;
		}
	}

	public void SetBackgroundMusicLevel(int level)
	{
		PlayerPrefs.SetInt("volume_BGmusic", level);
		RedrawSfxSlider(volumeSlider_BGmusic, level);
		AudioControl.Instance.ChangedBackgroundMusicVolume();
	}

	public void SetSoundEffectsLevel(int level)
	{
		PlayerPrefs.SetInt("volume_sfx", level);
		RedrawSfxSlider(volumeSlider_sfx, level);
		AudioControl.Instance.general_sfx_volume = (float)PlayerPrefs.GetInt("volume_sfx") / 6f;
	}

	public void SetFootstepsLevel(int level)
	{
		PlayerPrefs.SetInt("volume_footsteps", level);
		RedrawSfxSlider(volumeSlider_footsteps, level);
		AudioControl.Instance.footstep_vol = (float)PlayerPrefs.GetInt("volume_footsteps") / 6f;
	}

	public void SetMusicBoxLevel(int level)
	{
		PlayerPrefs.SetInt("volume_musicBoxes", level);
		RedrawSfxSlider(volumeSlider_musicBoxes, level);
	}

	public void PressGraphicsSettings()
	{
		settings_menu.SetActive(false);
		graphics_settings_menu.SetActive(true);
		settings_version.gameObject.SetActive(false);
		submenu_header.text = "GRAPHICS SETTINGS";
		RedrawGraphicsScreen();
	}

	public void PressAudioSettings()
	{
		settings_menu.SetActive(false);
		audio_settings_menu.SetActive(true);
		settings_version.gameObject.SetActive(false);
		submenu_header.text = "AUDIO SETTINGS";
		RedrawAllSfxSliders();
	}

	public void PressPlay(bool auto_play = true)
	{
		if (!TryOpenSubmenu("SAVED GAMES"))
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < 3; i++)
		{
			short slotShort = PlayerData.Instance.GetSlotShort("PLAYER_ALIVE", PlayerData.filename_t.general, "default", i);
			if (slotShort == 1 || slotShort == 2)
			{
				flag = true;
				break;
			}
		}
		if (flag || !auto_play)
		{
			singleplayer_menu.SetActive(true);
			for (int j = 0; j < 3; j++)
			{
				short slotShort2 = PlayerData.Instance.GetSlotShort("PLAYER_ALIVE", PlayerData.filename_t.general, "default", j);
				DrawSlot(j, slotShort2 == 1 || slotShort2 == 2);
			}
		}
		else
		{
			PopupControl.Instance.black_background.SetActive(false);
			generic_menu_elements.SetActive(false);
			EnterGame(0);
		}
	}

	public void PressSlotEditButton(int index)
	{
		editing_slot_id = index;
		sp_slots[0].SetActive(index == 0);
		sp_slots[1].SetActive(index == 1);
		sp_slots[2].SetActive(index == 2);
		sp_slots[index].transform.Find("edit").gameObject.SetActive(false);
		submenu_header.text = TranslationControl.Instance.TranslateGeneral("EDIT", "Menu") + " " + TranslationControl.Instance.TranslateGeneral("Slot " + (index + 1), "Menu").ToUpper();
		edit_slot_popup.SetActive(true);
		if (index < 2)
		{
			edit_slot_popup_arrow.transform.localPosition = new Vector3(arrow_default_pos.x, arrow_default_pos.y, 0f);
			edit_slot_popup_arrow.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
		}
		else if (index == 2)
		{
			edit_slot_popup_arrow.transform.localPosition = arrow_default_pos + Vector2.right * 204f;
			edit_slot_popup_arrow.transform.localRotation = Quaternion.Euler(0f, 0f, -180f);
		}
		float x = ((index >= 2) ? ((index == 2) ? (-22f) : 0f) : ((index == 0) ? 24f : 189f));
		edit_slot_popup.transform.localPosition = new Vector3(x, edit_slot_popup.transform.localPosition.y, 0f);
	}

	public void PressDelete()
	{
		string message = TranslationControl.Instance.TranslateGeneral("Are you sure you want to delete this slot?", "Menu");
		switch (editing_slot_id)
		{
		case 0:
			PopupControl.Instance.ShowYesNo(message, PopupControl.context.delete_0);
			break;
		case 1:
			PopupControl.Instance.ShowYesNo(message, PopupControl.context.delete_1);
			break;
		case 2:
			PopupControl.Instance.ShowYesNo(message, PopupControl.context.delete_2);
			break;
		}
	}

	public void DrawSlot(int index, bool active)
	{
		sp_slots[index].SetActive(true);
		sp_slot_draw_versions[index]++;
		if (active)
		{
			if (sp_creatures[index] != null)
			{
				UnityEngine.Object.Destroy(sp_creatures[index]);
			}
			int slotShort = PlayerData.Instance.GetSlotShort("n_morphed_creatures", PlayerData.filename_t.general, "default", index);
			List<string> list = new List<string>();
			for (int i = 0; i < slotShort; i++)
			{
				list.Add(PlayerData.Instance.GetSlotString("parent" + i, PlayerData.filename_t.general, "default", index));
			}
			GameObject gameObject = CreatureMorpher.Instance.GetHybridLite_(list, LiteModel.context.menu_save_slots, false, true);
			gameObject.transform.SetParent(sp_slots[index].transform.Find("creature-point").transform);
			gameObject.transform.localScale = Vector3.one;
			CreatureMorpherUtils.Instance.SetLocalHeight(gameObject, Vector3.zero);
			gameObject.transform.localRotation = Quaternion.identity;
			sp_creatures[index] = gameObject;
			LiteModel component = gameObject.GetComponent<LiteModel>();
			if (sp_loading_spinners[index] != null)
			{
				sp_loading_spinners[index].SetActive(true);
			}
			Transform transform = sp_slots[index].transform.Find("shadow");
			if (transform != null)
			{
				transform.gameObject.SetActive(false);
			}
			StartCoroutine(WaitForSlotCreatureReady(index, sp_slot_draw_versions[index], component));
			component.StartAnimation(0);
			CreatureMorpherUtils.Instance.CreateMutantParticle(component);
			sp_slots[index].GetComponent<Image>().color = slot_active;
			sp_slots[index].transform.Find("slot num").gameObject.GetComponent<TextMeshProUGUI>().color = slot_header_active;
			sp_slots[index].transform.Find("text_newgame").gameObject.SetActive(false);
			sp_slots[index].transform.Find("edit").gameObject.SetActive(true);
			sp_slots[index].transform.Find("text_creaturename").gameObject.SetActive(true);
			sp_slots[index].transform.Find("text_creaturename").GetComponent<TextMeshProUGUI>().text = CorrectedString(PlayerData.Instance.GetSlotString("creatureName", PlayerData.filename_t.general, "default", index));
			sp_slots[index].transform.Find("text_creatureLvl").gameObject.SetActive(true);
			int num = Mathf.Max(0, PlayerData.Instance.GetSlotLong("new_playerLevel", PlayerData.filename_t.general, "default", index));
			sp_slots[index].transform.Find("text_creatureLvl").GetComponent<TextMeshProUGUI>().text = "Level " + num;
		}
		else
		{
			if (sp_creatures[index] != null)
			{
				UnityEngine.Object.Destroy(sp_creatures[index]);
				sp_creatures[index] = null;
			}
			if (sp_loading_spinners[index] != null)
			{
				sp_loading_spinners[index].SetActive(false);
			}
			sp_slots[index].GetComponent<Image>().color = slot_inactive;
			sp_slots[index].transform.Find("slot num").gameObject.GetComponent<TextMeshProUGUI>().color = slot_header_inactive;
			sp_slots[index].transform.Find("text_newgame").gameObject.SetActive(true);
			sp_slots[index].transform.Find("text_creaturename").gameObject.SetActive(false);
			sp_slots[index].transform.Find("text_creatureLvl").gameObject.SetActive(false);
			sp_slots[index].transform.Find("edit").gameObject.SetActive(false);
			sp_slots[index].transform.Find("shadow").gameObject.SetActive(false);
		}
	}

	private string CorrectedString(string input)
	{
		List<char> list = new List<char>();
		bool flag = false;
		for (int i = 0; i < input.Length; i++)
		{
			string text = input[i].ToString();
			if (i == 0)
			{
				list.Add(text.ToUpper()[0]);
				continue;
			}
			text = ((!flag) ? text.ToLower() : text.ToUpper());
			list.Add(text[0]);
			flag = list[i] == ' ';
		}
		return new string(list.ToArray());
	}

	public void PressBack()
	{
		if (BackupControl.Instance != null && BackupControl.Instance.noButtonMessageLock)
		{
			return;
		}
		if (BackupControl.Instance != null && BackupControl.Instance.TryHandleMenuBack())
		{
			return;
		}
		AudioControl.Instance.PlayGenericClick();
		if (BackupControl.Instance != null && BackupControl.Instance.HasActiveOperation())
		{
			BackupControl.Instance.CancelCurrentOperation();
		}
		Cancel();
	}

	public void Cancel()
	{
		in_sumenu = false;
		PopupControl.Instance.black_background.SetActive(false);
		generic_menu_elements.SetActive(false);
		settings_menu.SetActive(false);
		audio_settings_menu.SetActive(false);
		input_settings_menu.SetActive(false);
		graphics_settings_menu.SetActive(false);
		settings_version.gameObject.SetActive(false);
		language_menu.SetActive(false);
		more_stuff_menu.SetActive(false);
		settings_debug.SetActive(false);
		backup_menu.SetActive(false);
		backup_menu_save_or_load.SetActive(false);
		editing_slot_id = -1;
		edit_slot_popup.SetActive(false);
		CloseSinglePlayerMenu();
	}

	private void CloseSinglePlayerMenu()
	{
		singleplayer_menu.SetActive(false);
		for (int i = 0; i < sp_creatures.Length; i++)
		{
			GameObject gameObject = sp_creatures[i];
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
		}
	}

	public void EnterGame(int index)
	{
		PlayerData.Instance.SLOT = index;
		Cancel();
		PopupControl.Instance.ShowConnecting("Loading (0%)", PopupControl.context.loading_NO_TIMEOUT);
		StartCoroutine(AsyncLoadGame());
	}

	private IEnumerator AsyncLoadGame()
	{
		PlayerData.Instance.GetSlotFilesGroup(-1);
		PopupControl.Instance.ShowConnecting("Entering Game", PopupControl.context.loading_NO_TIMEOUT);
		AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("Game");
		while (!asyncLoad.isDone)
		{
			yield return null;
		}
	}

	private void CreateNarwhal()
	{
		int request_id = ++narwhal_setup_request_id;
		string parent = ((GlobalInitializer.curr_n_sessions == 0) ? "narwhal" : menu_creatures[UnityEngine.Random.Range(0, menu_creatures.Length)]);
		narwhal_parent = new GameObject("Narwhal");
		narwhal_parent.AddComponent<Rigidbody>();
		narwhal_parent.GetComponent<Rigidbody>().useGravity = false;
		narwhal_parent.GetComponent<Rigidbody>().isKinematic = false;
		narwhal_parent.GetComponent<Rigidbody>().angularVelocity = UnityEngine.Random.insideUnitSphere * 0.31f;
		narwhal_parent.GetComponent<Rigidbody>().angularDrag = 0f;
		narwhal_parent.transform.position = Vector3.zero;
		narwhal_parent.transform.localScale = Vector3.one * 2.4f;
		narwhal_parent.transform.localRotation = Quaternion.Euler(5f, 160f, 0f);
		GameObject hybridLite = CreatureMorpher.Instance.GetHybridLite_(parent, LiteModel.context.menu_narwhal, true, true);
		LiteModel component = hybridLite.GetComponent<LiteModel>();
		hybridLite.transform.SetParent(narwhal_parent.transform);
		hybridLite.transform.localPosition = Vector3.zero;
		hybridLite.transform.localRotation = Quaternion.identity;
		hybridLite.transform.localScale = Vector3.one;
		StartCoroutine(AttachPukeWhenNarwhalReady(hybridLite, component, request_id));
	}

	private void Update()
	{
		if (GamepadInput.Instance != null && GamepadInput.Instance.GetKeyDown(KeyCode.O))
		{
			PopupControl.Instance.ShowMessage("Yeet", PopupControl.context.message);
		}
		// Changed to stop a NullReferenceException each frame until GlobalInitializer assigns GamepadInput.Instance (about
		// half a second). The shipped game has no check here and throws too; the commented-out line below is how it looks there.
		// if (!in_sumenu)
		if (!in_sumenu && GamepadInput.Instance != null)
		{
			Vector3 mousePosition = GamepadInput.Instance.GetMousePosition();
			if (GamepadInput.Instance.GetLMBDown())
			{
				currentMouseX = mousePosition.x;
				currentMouseY = mousePosition.y;
			}
			if (GamepadInput.Instance.GetLMB())
			{
				float num = currentMouseX;
				float num2 = currentMouseY;
				currentMouseX = mousePosition.x;
				currentMouseY = mousePosition.y;
				if (narwhal_parent != null)
				{
					Rigidbody component = narwhal_parent.GetComponent<Rigidbody>();
					if (component != null)
					{
						float num3 = mousePosition.y - num2;
						component.angularVelocity += Vector3.right * num3 * 0.2f;
						float num4 = mousePosition.x - num;
						component.angularVelocity += Vector3.down * num4 * 0.2f;
					}
					else
					{
						Debug.Log("Caught error: narwhal_parent.Rigidbody == null");
					}
				}
				else
				{
					Debug.Log("Caught error: narwhal_parent == null");
				}
			}
		}
		switch (DIALOG_STATE)
		{
		case 0:
			if (IsSpinning())
			{
				TalkingAnimalSpeak("AGGGHH!!", 3f, 1);
			}
			break;
		case 1:
			TalkingAnimalSpeak("WHYY!?", 4f, 2);
			break;
		case 2:
			TalkingAnimalSpeak("i'm going to be sick", 4.5f, 3);
			break;
		case 3:
			TalkingAnimalSpeak("*BLEGH*", 10f, 4);
			break;
		case 4:
			TalkingAnimalSpeak("such is life", 8f, 5);
			break;
		case 5:
			TalkingAnimalSpeak("wheee!", 2.5f, -1);
			break;
		case 9:
			TalkingAnimalSpeak("I hate spinning.", 6f, 10);
			break;
		case 10:
			TalkingAnimalSpeak("where am I?", 6f, 11);
			break;
		case 11:
			TalkingAnimalSpeak("what is this void?", 6f, 12);
			break;
		case 12:
			TalkingAnimalSpeak("who are you?", 6f, 13);
			break;
		case 13:
			TalkingAnimalSpeak("Echo.. Echo..", 6f, -1);
			break;
		case -1:
			TalkingAnimalSpeak("", 2f, -1);
			break;
		case 6:
		case 7:
		case 8:
			break;
		}
	}

	private void TalkingAnimalSpeak(string text, float waitTimer, int nextStage)
	{
		if (dialog_changeable)
		{
			if (DIALOG_STATE == 3)
			{
				StartCoroutine(Puke());
			}
			DIALOG_STATE = nextStage;
			Animation component = narwhal_text.gameObject.GetComponent<Animation>();
			component.Stop();
			component.Play();
			narwhal_text.text = TranslationControl.Instance.TranslateGeneral(text, "Menu");
			StartCoroutine(ProcessTalkingAnimal(waitTimer));
			dialog_changeable = false;
		}
	}

	public bool IsSpinning()
	{
		if (narwhal_parent == null)
		{
			return false;
		}
		return narwhal_parent.GetComponent<Rigidbody>().angularVelocity.magnitude > 1.7f;
	}

	private IEnumerator ProcessTalkingAnimal(float waitTimer)
	{
		float counter = waitTimer;
		while (true)
		{
			yield return new WaitForSeconds(tick);
			counter -= tick;
			if (counter < 0f)
			{
				dialog_changeable = true;
				yield break;
			}
			if (!spinning)
			{
				if (IsSpinning())
				{
					OnResumedSpinning();
					yield break;
				}
			}
			else if (!IsSpinning())
			{
				break;
			}
		}
		OnStoppedSpinning();
	}

	private void OnStoppedSpinning()
	{
		dialog_changeable = true;
		spinning = false;
		TalkingAnimalSpeak("thank you", 3f, 9);
	}

	private void OnResumedSpinning()
	{
		dialog_changeable = true;
		spinning = true;
		TalkingAnimalSpeak("NOOO!!!", 3f, 1);
	}

	private IEnumerator Puke()
	{
		puke.SetActive(true);
		yield return new WaitForSeconds(4.5f);
		ParticleSystem.EmissionModule emission = puke.transform.Find("particles").GetComponent<ParticleSystem>().emission;
		emission.enabled = false;
		yield return new WaitForSeconds(3f);
		puke.SetActive(false);
	}


	public Image menu_title;


	public Animation play_button;


	public Animation community_button;


	public static int curr_sub_text_expression;


	public TextMeshProUGUI sub_title_expression;


	public GameObject input_settings_menu;


	public GameObject settings_debug;


	public GameObject backup_menu;


	public GameObject backup_menu_save_or_load;


	private GameObject[] sp_loading_spinners;


	private int[] sp_slot_draw_versions;


	public GameObject[] inputSlider_thirdPersonSensitivity;


	public GameObject age_gate_window;


	private int narwhal_setup_request_id;


	public static string developer_page_url => (Application.platform == RuntimePlatform.IPhonePlayer) ? "https://apps.apple.com/us/developer/abstract-software-inc/id1127937061" : "https://play.google.com/store/apps/dev?id=5467259863721202255";


	public void Init()
	{
		GameServicesControl.GetOrCreate().Init();
		if (CreatureMorpherUtils.Instance.all_creature_names.Count == 0)
		{
			CreatureMorpherUtils.Instance.LoadCreatureList();
		}
		CreateNarwhal();
		arrow_default_pos = edit_slot_popup_arrow.transform.localPosition;
		sp_creatures = new GameObject[3];
		sp_loading_spinners = new GameObject[3];
		sp_slot_draw_versions = new int[3];
		for (int i = 0; i < 3; i++)
		{
			sp_loading_spinners[i] = sp_slots[i].transform.Find("loading-spinner").gameObject;
		}
		slot_header_inactive = sp_slots[0].transform.Find("slot num").gameObject.GetComponent<TextMeshProUGUI>().color;
		slot_inactive = sp_slots[0].GetComponent<Image>().color;
		PopupControl.Instance.black_background.GetComponent<Canvas>().worldCamera = Camera.main;
		if (!GraphicsControl.Instance.initial_pixel_cap)
		{
			GraphicsControl.Instance.DelayedInitialCap();
			GraphicsControl.Instance.initial_pixel_cap = true;
		}
		if (on_press_back_to_menu)
		{
			PopupControl.Instance.HideAll();
			AudioControl.Instance.PlayMenuMusic();
			on_press_back_to_menu = false;
			GraphicsControl.Instance.TryDisableFog();
		}
		AudioControl.Instance.footstep_vol = (float)PlayerPrefs.GetInt("volume_footsteps") / 6f;
		AudioControl.Instance.general_sfx_volume = (float)PlayerPrefs.GetInt("volume_sfx") / 6f;
		AudioControl.Instance.SetMusicPitch(1f);
		AudioControl.Instance.EndBattleMusic();
		PopupControl.Instance.error_log = "";
		ConsoleControl.Instance.show_errors = PlayerPrefs.GetInt("show_errors") == 1;
		OnShowErrorsChanged();
		if (!PopupControl.Instance.TryShowTermsAndConditionsOnStartup())
		{
			TryShowPopupUpdateGame();
		}
		if (AdvertControl.Instance.Sdk_initialized)
		{
			age_gate_window.SetActive(false);
		}
		Instance.TranslateMenuElements();
		ArrangeMainButtons();
	}


	public void PressDebugMode()
	{
		AudioControl.Instance.PlayGenericClick();
		if (PlayerPrefs.GetInt("debug_enabled") == 1)
		{
			settings_menu.SetActive(false);
			settings_debug.SetActive(true);
			settings_version.gameObject.SetActive(false);
			submenu_header.text = "DEBUG MODE";
		}
		else
		{
			PopupControl.Instance.checking_for_eighteen_clicks = true;
			PopupControl.Instance.ShowMessage("<link=\"EighteenClicks\">Error</link>\n\nDebug Mode is not available", PopupControl.context.check_18_clicks);
		}
	}


	public void PressMaxMediationDebugger()
	{
		AdvertsMax.Instance.ShowMediationDebugger();
	}


	public void PressMaxTestAd()
	{
		AdvertsMax.Instance.TryShowInterstitial();
	}


	public void PressUnityTestAd()
	{
	}


	public void PressReviewScreen()
	{
		PopupControl.Instance.ShowMessage("Review screen must be launched during gameplay, with 'review' or 'rate' command", PopupControl.context.message);
	}


	private bool TryShowPopupUpdateGame()
	{
		string s = PlayerPrefs.GetString("must_update_by");
		string a = PlayerPrefs.GetString("last_updated_version");
		if (!string.IsNullOrWhiteSpace(s) && !(a != Application.version))
		{
			DateTime must_update_by;
			if (!DateTime.TryParseExact(s, "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out must_update_by))
			{
				return false;
			}
			if (!(DateTime.UtcNow > must_update_by))
			{
				return false;
			}
			ShowUpdatePopup();
			NoteMustUpdateBy(DateTime.UtcNow.AddDays(84.0));
			return true;
		}
		NoteMustUpdateBy(DateTime.UtcNow.AddDays(84.0));
		return false;
	}


	public void ArrangeMainButtons()
	{
		int curr_n_sessions = GlobalInitializer.curr_n_sessions;
		play_button.gameObject.SetActive(true);
		if (curr_n_sessions < 1)
		{
			play_button.transform.localPosition = new Vector3(0f, 24.5f, 0f);
			play_button.Play();
			community_button.gameObject.SetActive(false);
		}
		else
		{
			play_button.transform.localPosition = new Vector3(-110f, 24.5f, 0f);
			play_button.Play();
			community_button.gameObject.SetActive(true);
			community_button.transform.localPosition = new Vector3(110f, 24.5f, 0f);
			community_button.Play();
		}
	}


	public void PressManagePrivacy()
	{
		AdvertsMax.Instance.RelaunchPrivacyWindow();
	}


	public void PressMoreStuff()
	{
		if (TryOpenSubmenu("MORE STUFF"))
		{
			more_stuff_menu.SetActive(true);
		}
	}


	public void PressYoutube()
	{
		if (GlobalInitializer.OldEnoughForSocials())
		{
			GlobalInitializer.TryGotoYoutubeChannel();
			return;
		}
		Cancel();
		GlobalInitializer.ShowSocialsAgeDeny();
	}


	public void PressTikTok()
	{
		if (GlobalInitializer.OldEnoughForSocials())
		{
			GlobalInitializer.TryGotoTikTokChannel();
			return;
		}
		Cancel();
		GlobalInitializer.ShowSocialsAgeDeny();
	}


	public static void GotoDeveloperPage()
	{
		Application.OpenURL(developer_page_url);
	}


	public void PressBackupOrTransfer()
	{
		settings_menu.SetActive(false);
		backup_menu.SetActive(true);
		settings_version.gameObject.SetActive(false);
		submenu_header.text = TranslationControl.Instance.TranslateGeneral("Back Up / Transfer", "Menu").ToUpper();
	}


	public void PressSaveToCloud()
	{
		backup_menu.SetActive(false);
		backup_menu_save_or_load.SetActive(true);
		submenu_header.text = TranslationControl.Instance.TranslateGeneral("Upload Saves To Cloud", "Menu").ToUpper();
		BackupControl orCreate = BackupControl.GetOrCreate();
		if (orCreate != null)
		{
			orCreate.PressSaveToCloud();
		}
	}


	public void PressLoadFromCloud()
	{
		backup_menu.SetActive(false);
		backup_menu_save_or_load.SetActive(true);
		submenu_header.text = TranslationControl.Instance.TranslateGeneral("Download Saves From Cloud", "Menu").ToUpper();
		BackupControl orCreate = BackupControl.GetOrCreate();
		if (orCreate != null)
		{
			orCreate.PressLoadFromCloud();
		}
	}


	public void ClickInputSettings()
	{
		settings_menu.SetActive(false);
		input_settings_menu.SetActive(true);
		settings_version.gameObject.SetActive(false);
		submenu_header.text = "INPUT SETTINGS";
		RedrawAllInputSliders();
	}


	private void RedrawAllInputSliders()
	{
		RedrawInputSlider(inputSlider_thirdPersonSensitivity, PlayerPrefs.GetInt("third_person_input_sensitivity"));
	}


	private void RedrawInputSlider(GameObject[] sliders, int level)
	{
		for (int i = 1; i < sliders.Length; i++)
		{
			Image component = sliders[i].GetComponent<Image>();
			if (level < i)
			{
				component.color = option_deselected;
			}
			else
			{
				component.color = option_selected;
			}
		}
	}


	public void Set3rdPersonInputSensitivityLevel(int level)
	{
		PlayerPrefs.SetInt("third_person_input_sensitivity", level);
		RedrawInputSlider(inputSlider_thirdPersonSensitivity, level);
		GamepadInput.Instance.OnSensitivityChanged();
	}


	private IEnumerator WaitForSlotCreatureReady(int index, int draw_version, LiteModel model)
	{
		while (model != null && !model.visuals_ready)
		{
			yield return null;
		}
		if (index < 0 || index >= sp_slots.Length || sp_slot_draw_versions[index] != draw_version || sp_creatures[index] == null || model == null || sp_creatures[index] != model.gameObject)
		{
			yield break;
		}
		if (sp_loading_spinners[index] != null)
		{
			sp_loading_spinners[index].SetActive(false);
		}
		Transform transform = sp_slots[index].transform.Find("shadow");
		if (transform != null)
		{
			transform.gameObject.SetActive(true);
		}
	}


	private IEnumerator AttachPukeWhenNarwhalReady(GameObject narwhal, LiteModel narwhal_model, int request_id)
	{
		while (narwhal_model != null && !narwhal_model.visuals_ready)
		{
			yield return null;
		}
		if (request_id != narwhal_setup_request_id || narwhal == null || narwhal_model == null)
		{
			yield break;
		}
		int head_limb_index = narwhal_model.head_limb_index;
		if (head_limb_index >= 0 && head_limb_index < narwhal_model.limbs_.Length)
		{
			narwhal_model.hat = puke;
			puke.transform.SetParent(narwhal.transform);
			puke.transform.localScale = narwhal_model.limbs_[narwhal_model.head_limb_index].visual_transform_localScale;
		}
	}
}
