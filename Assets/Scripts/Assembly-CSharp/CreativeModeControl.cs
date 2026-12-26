using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreativeModeControl : MonoBehaviour, OrderedStart
{
	public static CreativeModeControl Instance;

	public static bool enemies_can_see_player = true;

	public static bool player_is_invinsible;

	public static bool player_hits_are_insta_kill;

	public GameObject creative_button_obj_gui;

	public Image creative_button_bg_img;

	public Sprite creative_off_sprite;

	public Sprite creative_on_sprite;

	public TextMeshProUGUI creative_button_label;

	public TextMeshProUGUI creative_on_off_text;

	private float empty_slot_alpha = 0.2f;

	private TMP_InputField item_input;

	private ItemSprite[] item_sprites = new ItemSprite[4];

	private TextMeshProUGUI[] item_names = new TextMeshProUGUI[4];

	private CanvasGroup[] item_alphas = new CanvasGroup[4];

	private Button[] item_buttons = new Button[4];

	private string[] displayed_items = new string[4];

	private Button give_item_page_button;

	private Button god_mode_page_button;

	private GameObject page_give_item;

	private GameObject page_god_mode;

	private Button visible_button;

	private Button invinsible_button;

	private Button insta_kill_button;

	private TextMeshProUGUI creative_window_header_text;

	private TextMeshProUGUI give_item_page_button_text;

	private TextMeshProUGUI god_mode_page_button_text;

	private TextMeshProUGUI give_item_prompt_text;

	private TextMeshProUGUI item_input_placeholder_text;

	private TextMeshProUGUI visible_question_text;

	private TextMeshProUGUI invinsible_question_text;

	private TextMeshProUGUI insta_kill_question_text;

	private TextMeshProUGUI visible_button_text;

	private TextMeshProUGUI invinsible_button_text;

	private TextMeshProUGUI insta_kill_button_text;

	private AutoComplete auto_complete;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void ResetCreativeModeSessionSettings()
	{
		enemies_can_see_player = true;
		player_is_invinsible = false;
		player_hits_are_insta_kill = false;
	}

	public void Start_0()
	{
		Instance = this;
		auto_complete = GetComponent<AutoComplete>();
		if (auto_complete == null)
		{
			auto_complete = base.gameObject.AddComponent<AutoComplete>();
		}
	}

	public void Start_1()
	{
		RefreshCreativeModeButtonVisual();
		if (GameplayGUIControl.Instance != null)
		{
			GameplayGUIControl.Instance.RefreshCreativeModeButton();
		}
	}

	public void ClickCreativeModeButton()
	{
		if (GameplayGUIControl.Instance != null && !GameplayGUIControl.Instance.PlayerHasCreativeModePurchase())
		{
			return;
		}
		if (CreativeModeEnabledOnCurrentSlot())
		{
			OpenCreativeModeScreen();
			return;
		}
		PopupControl.Instance.on_yes_pressed = delegate
		{
			EnableCreativeModeOnCurrentSlot();
			OpenCreativeModeScreen();
		};
		string text = TranslateCreativeMode("Do you want to enable Creative Mode on this save file?");
		string text2 = TranslateCreativeMode("NOTE: once you enable Creative Mode on this save, you cannot turn it off!");
		PopupControl.Instance.ShowYesNo(text + "\n<color=#ff0000>" + text2 + "</color>", PopupControl.context.yesno_ACTION);
	}

	public bool CreativeModeEnabledOnCurrentSlot()
	{
		if (PlayerData.Instance == null)
		{
			return false;
		}
		return PlayerData.Instance.GetSlotShort("creative_mode", PlayerData.filename_t.general, "default") == 1;
	}

	public void RefreshCreativeModeButtonVisual()
	{
		bool flag = CreativeModeEnabledOnCurrentSlot();
		if (creative_button_label != null)
		{
			creative_button_label.text = TranslateCreativeMode("CREATIVE:");
		}
		if (creative_button_bg_img != null)
		{
			creative_button_bg_img.sprite = (flag ? creative_on_sprite : creative_off_sprite);
		}
		if (creative_on_off_text != null)
		{
			creative_on_off_text.text = TranslateCreativeMode(flag ? "ON" : "OFF");
		}
	}

	private void EnableCreativeModeOnCurrentSlot()
	{
		if (!(PlayerData.Instance == null))
		{
			PlayerData.Instance.SetSlotShort("creative_mode", 1, PlayerData.filename_t.general, "default");
			RefreshCreativeModeButtonVisual();
		}
	}

	private void OpenCreativeModeScreen()
	{
		EnsureAutoComplete();
		if (item_input != null)
		{
			item_input.onValueChanged.RemoveListener(OnItemInputChanged);
		}
		WindowControl.Instance.OpenMiniwindow(WindowControl.miniwindow_type_t.creative_mode);
		WindowControl.Instance.HideMiniwindowHeaders();
		GameObject gameObject = WindowPrefabsControl.Instance.CreateScreen("CREATIVE MODE", WindowPrefabsControl.build_into_t.mini_window, WindowPrefabsControl.set_transform_t.over_top);
		CachePageReferences(gameObject.transform);
		WirePageButtons();
		TranslateCreativeModeScreen();
		SetActivePage(null);
		item_input = FindRequiredChild(page_give_item.transform, "input").GetComponent<TMP_InputField>();
		CacheItemSlot(FindRequiredChild(page_give_item.transform, "creative-item-slot-1"), 0);
		CacheItemSlot(FindRequiredChild(page_give_item.transform, "creative-item-slot-2"), 1);
		CacheItemSlot(FindRequiredChild(page_give_item.transform, "creative-item-slot-3"), 2);
		CacheItemSlot(FindRequiredChild(page_give_item.transform, "creative-item-slot-4"), 3);
		auto_complete.LoadList(AutoComplete.list_type_t.creative);
		item_input.SetTextWithoutNotify("");
		item_input.onValueChanged.AddListener(OnItemInputChanged);
		RefreshGodModeButtonTexts();
		RefreshClosestMatches("");
	}

	public static bool MobsShouldIgnorePlayer()
	{
		if (PlayerData.Instance != null && PlayerData.Instance.GetGlobalShort("dev_mode") == 1)
		{
			return true;
		}
		return !enemies_can_see_player;
	}

	public static bool PlayerIsInvincible()
	{
		if (ConsoleControl.Instance != null && ConsoleControl.Instance.god_mode_enabled)
		{
			return true;
		}
		return player_is_invinsible;
	}

	public static bool PlayerHitsAreInstakill()
	{
		if (ConsoleControl.Instance != null && ConsoleControl.Instance.god_mode_enabled)
		{
			return true;
		}
		return player_hits_are_insta_kill;
	}

	private void EnsureAutoComplete()
	{
		if (auto_complete == null)
		{
			auto_complete = GetComponent<AutoComplete>();
			if (auto_complete == null)
			{
				auto_complete = base.gameObject.AddComponent<AutoComplete>();
			}
		}
	}

	private void CachePageReferences(Transform creative_screen)
	{
		creative_window_header_text = FindRequiredText(creative_screen, "header");
		give_item_page_button = FindRequiredChild(creative_screen, "button - give item").GetComponent<Button>();
		god_mode_page_button = FindRequiredChild(creative_screen, "button - god mode").GetComponent<Button>();
		give_item_page_button_text = FindRequiredText(creative_screen, "button - give item/Text (TMP)");
		god_mode_page_button_text = FindRequiredText(creative_screen, "button - god mode/Text (TMP)");
		page_give_item = FindRequiredChild(creative_screen, "page - item give").gameObject;
		page_god_mode = FindRequiredChild(creative_screen, "page - god mode").gameObject;
		give_item_prompt_text = FindRequiredText(creative_screen, "page - item give/give");
		item_input_placeholder_text = FindRequiredText(creative_screen, "page - item give/input/Text Area/Placeholder");
		visible_button = FindRequiredChild(page_god_mode.transform, "button-visible").GetComponent<Button>();
		invinsible_button = FindRequiredChild(page_god_mode.transform, "button-invinsible").GetComponent<Button>();
		insta_kill_button = FindRequiredChild(page_god_mode.transform, "button-insta-kill").GetComponent<Button>();
		visible_question_text = FindRequiredText(creative_screen, "page - god mode/text-visible");
		invinsible_question_text = FindRequiredText(creative_screen, "page - god mode/text-invinsible");
		insta_kill_question_text = FindRequiredText(creative_screen, "page - god mode/text-insta-kill");
		visible_button_text = FindRequiredText(creative_screen, "page - god mode/button-visible/Text (TMP)");
		invinsible_button_text = FindRequiredText(creative_screen, "page - god mode/button-invinsible/Text (TMP)");
		insta_kill_button_text = FindRequiredText(creative_screen, "page - god mode/button-insta-kill/Text (TMP)");
	}

	private void WirePageButtons()
	{
		give_item_page_button.onClick.RemoveListener(ShowGiveItemPage);
		give_item_page_button.onClick.AddListener(ShowGiveItemPage);
		god_mode_page_button.onClick.RemoveListener(ShowGodModePage);
		god_mode_page_button.onClick.AddListener(ShowGodModePage);
		visible_button.onClick.RemoveListener(CycleEnemiesCanSeeYou);
		visible_button.onClick.AddListener(CycleEnemiesCanSeeYou);
		invinsible_button.onClick.RemoveListener(CycleInvinsibility);
		invinsible_button.onClick.AddListener(CycleInvinsibility);
		insta_kill_button.onClick.RemoveListener(CycleInstaKill);
		insta_kill_button.onClick.AddListener(CycleInstaKill);
	}

	private Transform FindRequiredChild(Transform parent, string child_name)
	{
		Transform transform = parent.Find(child_name);
		if (transform == null)
		{
			Debug.LogError("Creative mode UI child not found: " + child_name, parent);
		}
		return transform;
	}

	private TextMeshProUGUI FindRequiredText(Transform parent, string child_path)
	{
		Transform transform = FindRequiredChild(parent, child_path);
		if (transform == null)
		{
			return null;
		}
		TextMeshProUGUI component = transform.GetComponent<TextMeshProUGUI>();
		if (component == null)
		{
			Debug.LogError("Creative mode UI text component not found: " + child_path, transform);
		}
		return component;
	}

	private void TranslateCreativeModeScreen()
	{
		if (creative_window_header_text != null && TranslationControl.Instance != null)
		{
			creative_window_header_text.text = TranslationControl.Instance.TranslateGeneral("Creative Mode", "Market");
		}
		SetTranslatedText(give_item_page_button_text, "Give Item");
		SetTranslatedText(god_mode_page_button_text, "God Mode");
		SetTranslatedText(give_item_prompt_text, "Type to search for an item to give yourself:");
		SetTranslatedText(item_input_placeholder_text, "Enter text...");
		SetTranslatedText(visible_question_text, "Enemies can see you?");
		SetTranslatedText(invinsible_question_text, "You can be hurt?");
		SetTranslatedText(insta_kill_question_text, "Your hits are insta-kill?");
	}

	private void SetTranslatedText(TextMeshProUGUI label, string english_text)
	{
		if (label != null)
		{
			label.text = TranslateCreativeMode(english_text);
		}
	}

	private string TranslateCreativeMode(string text)
	{
		if (TranslationControl.Instance == null)
		{
			return text;
		}
		return TranslationControl.Instance.TranslateGeneral(text, "CreativeMode");
	}

	private void ShowGiveItemPage()
	{
		SetActivePage(page_give_item);
	}

	private void ShowGodModePage()
	{
		RefreshGodModeButtonTexts();
		SetActivePage(page_god_mode);
	}

	private void SetActivePage(GameObject page_to_show)
	{
		if (page_give_item != null)
		{
			page_give_item.SetActive(page_to_show == page_give_item);
		}
		if (page_god_mode != null)
		{
			page_god_mode.SetActive(page_to_show == page_god_mode);
		}
	}

	private void CycleEnemiesCanSeeYou()
	{
		enemies_can_see_player = !enemies_can_see_player;
		RefreshGodModeButtonTexts();
		if (!enemies_can_see_player)
		{
			ClearPlayerFromMobTargetLists();
		}
	}

	private void CycleInvinsibility()
	{
		player_is_invinsible = !player_is_invinsible;
		RefreshGodModeButtonTexts();
	}

	private void CycleInstaKill()
	{
		player_hits_are_insta_kill = !player_hits_are_insta_kill;
		RefreshGodModeButtonTexts();
	}

	private void RefreshGodModeButtonTexts()
	{
		SetGodModeButtonText(visible_button_text, enemies_can_see_player);
		SetGodModeButtonText(invinsible_button_text, !player_is_invinsible);
		SetGodModeButtonText(insta_kill_button_text, player_hits_are_insta_kill);
	}

	private void SetGodModeButtonText(TextMeshProUGUI label, bool value)
	{
		if (label != null)
		{
			label.text = TranslateCreativeMode(value ? "Yes" : "No");
		}
	}

	private void ClearPlayerFromMobTargetLists()
	{
		if (MobControl.Instance == null || GameController.Instance == null || GameController.Instance.player == null)
		{
			return;
		}
		foreach (KeyValuePair<string, GameObject> active_combatant in MobControl.Instance.active_combatants)
		{
			GameObject value = active_combatant.Value;
			if (value == null || value == GameController.Instance.player)
			{
				continue;
			}
			CreatureBrain component = value.GetComponent<CreatureBrain>();
			SharedCreature component2 = value.GetComponent<SharedCreature>();
			if (component != null && component2 != null && component2.is_local_mob && component.GetTargetList().Contains(GameController.Instance.player))
			{
				component.RemoveFromTargetList(GameController.Instance.player);
				if (component.main_target != null)
				{
					component.PursueTarget();
				}
				else
				{
					component2.CancelMoveto();
				}
			}
		}
	}

	private void CacheItemSlot(Transform slot, int index)
	{
		Transform transform = slot.Find("item sprite");
		item_sprites[index] = transform.GetComponent<ItemSprite>();
		item_names[index] = slot.Find("name").GetComponent<TextMeshProUGUI>();
		item_alphas[index] = slot.GetComponent<CanvasGroup>();
		item_buttons[index] = EnsureSlotButton(transform.gameObject);
		displayed_items[index] = null;
		item_buttons[index].onClick.RemoveAllListeners();
		item_buttons[index].onClick.AddListener(delegate
		{
			ClickGiveItemSlot(index);
		});
	}

	private Button EnsureSlotButton(GameObject item_sprite_obj)
	{
		Button button = item_sprite_obj.GetComponent<Button>();
		if (button == null)
		{
			button = item_sprite_obj.AddComponent<Button>();
			button.transition = Selectable.Transition.None;
		}
		return button;
	}

	private void ClickGiveItemSlot(int index)
	{
		if (!string.IsNullOrEmpty(displayed_items[index]))
		{
			PopupControl.Instance.SetButtonWasPressed();
			AudioControl.Instance.PlayGenericClick();
			InventoryItem inventoryItem = CreateCreativeItem(displayed_items[index]);
			inventory_ctr.Instance.trying_to_craft = new ItemCountPair(inventoryItem, 1);
			ShopControl.Instance.ShowShopPopup("ACCEPT", ShopControl.button_color_t.yes_green, "CANCEL", ShopControl.button_color_t.no_red, false, "Give how many?", Color.white, inventoryItem, 1, new Color(0.29803923f, 0.50980395f, 0.5294118f, 1f), ShopControl.popup_context.creative_give_yes_no, 100);
		}
	}

	private InventoryItem CreateCreativeItem(string item_name)
	{
		ExtraInventoryData data = new ExtraInventoryData();
		if (LootControl.Instance != null)
		{
			LootControl.Instance.ResolveLootExtraData(item_name, data);
		}
		return new InventoryItem(item_name, data);
	}

	public void AcceptGiveItem()
	{
		inventory_ctr.Instance.GiveItem(inventory_ctr.Instance.trying_to_craft.item, inventory_ctr.Instance.trying_to_craft.count, "");
	}

	private void OnItemInputChanged(string typed_text)
	{
		RefreshClosestMatches(typed_text);
	}

	private void RefreshClosestMatches(string typed_text)
	{
		List<string> list = new List<string>();
		if (!string.IsNullOrWhiteSpace(typed_text))
		{
			list = AutoComplete.GetClosestMatches(auto_complete.item_list, typed_text, 4);
		}
		for (int i = 0; i < displayed_items.Length; i++)
		{
			RedrawCreativeSlotIfNeeded(i, (i < list.Count) ? list[i] : "");
			if (item_alphas[i] != null)
			{
				item_alphas[i].alpha = ((i < list.Count) ? 1f : empty_slot_alpha);
			}
		}
	}

	private void RedrawCreativeSlotIfNeeded(int index, string item_name)
	{
		if (!(displayed_items[index] == item_name))
		{
			displayed_items[index] = item_name;
			if (string.IsNullOrEmpty(item_name))
			{
				item_sprites[index].RedrawAsInventoryPlaceholder();
				item_names[index].text = "???";
				return;
			}
			InventoryItem item = new InventoryItem(item_name);
			item_sprites[index].RedrawBasic(item, 1);
			item_names[index].text = inventory_ctr.Instance.GetFullItemName(item);
		}
	}
}
