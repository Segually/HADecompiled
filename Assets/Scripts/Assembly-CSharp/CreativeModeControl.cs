using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreativeModeControl : MonoBehaviour, OrderedStart
{
	public static CreativeModeControl Instance;

	public static bool enemies_can_see_player;

	public static bool player_is_invinsible;

	public static bool player_hits_are_insta_kill;

	public GameObject creative_button_obj_gui;

	public Image creative_button_bg_img;

	public Sprite creative_off_sprite;

	public Sprite creative_on_sprite;

	public TextMeshProUGUI creative_button_label;

	public TextMeshProUGUI creative_on_off_text;

	private float empty_slot_alpha;

	private TMP_InputField item_input;

	private ItemSprite[] item_sprites;

	private TextMeshProUGUI[] item_names;

	private CanvasGroup[] item_alphas;

	private Button[] item_buttons;

	private string[] displayed_items;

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
	}

	public void Start_0()
	{
	}

	public void Start_1()
	{
	}

	public void ClickCreativeModeButton()
	{
	}

	public bool CreativeModeEnabledOnCurrentSlot()
	{
		return false;
	}

	public void RefreshCreativeModeButtonVisual()
	{
	}

	private void EnableCreativeModeOnCurrentSlot()
	{
	}

	private void OpenCreativeModeScreen()
	{
	}

	public static bool MobsShouldIgnorePlayer()
	{
		return false;
	}

	public static bool PlayerIsInvincible()
	{
		return false;
	}

	public static bool PlayerHitsAreInstakill()
	{
		return false;
	}

	private void EnsureAutoComplete()
	{
	}

	private void CachePageReferences(Transform creative_screen)
	{
	}

	private void WirePageButtons()
	{
	}

	private Transform FindRequiredChild(Transform parent, string child_name)
	{
		return null;
	}

	private TextMeshProUGUI FindRequiredText(Transform parent, string child_path)
	{
		return null;
	}

	private void TranslateCreativeModeScreen()
	{
	}

	private void SetTranslatedText(TextMeshProUGUI label, string english_text)
	{
	}

	private string TranslateCreativeMode(string text)
	{
		return null;
	}

	private void ShowGiveItemPage()
	{
	}

	private void ShowGodModePage()
	{
	}

	private void SetActivePage(GameObject page_to_show)
	{
	}

	private void CycleEnemiesCanSeeYou()
	{
	}

	private void CycleInvinsibility()
	{
	}

	private void CycleInstaKill()
	{
	}

	private void RefreshGodModeButtonTexts()
	{
	}

	private void SetGodModeButtonText(TextMeshProUGUI label, bool value)
	{
	}

	private void ClearPlayerFromMobTargetLists()
	{
	}

	private void CacheItemSlot(Transform slot, int index)
	{
	}

	private Button EnsureSlotButton(GameObject item_sprite_obj)
	{
		return null;
	}

	private void ClickGiveItemSlot(int index)
	{
	}

	private InventoryItem CreateCreativeItem(string item_name)
	{
		return null;
	}

	public void AcceptGiveItem()
	{
	}

	private void OnItemInputChanged(string typed_text)
	{
	}

	private void RefreshClosestMatches(string typed_text)
	{
	}

	private void RedrawCreativeSlotIfNeeded(int index, string item_name)
	{
	}
}
