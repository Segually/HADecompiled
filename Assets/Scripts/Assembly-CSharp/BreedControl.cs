using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Globalization;

public class BreedControl : MonoBehaviour, OrderedStart
{
	public enum breeder_transition
	{
		on_death = 0,
		on_mutation = 1,
		on_companion = 2,
		on_play = 3
	}

	private enum buttons_pos
	{
		left = 0,
		right = 1
	}

	public enum banner_type
	{
		breed = 0,
		mutate = 1,
		companion = 2
	}

	public enum state
	{
		none = 0,
		select_father = 1,
		select_mother = 2,
		select_mutant = 3,
		view_companion_hatch = 4
	}

	public static BreedControl Instance;

	public Transform campos_fathr_16_by_9;

	public Transform campos_mothr_16_by_9;

	public Transform campos_fathr_4_by_3;

	public Transform campos_mothr_4_by_3;

	public Transform campos_first_animal_short;

	public Transform campos_first_animal_tall;

	public Transform campos_second_animal_short;

	public Transform campos_second_animal_tall;

	public Transform campos_result;

	public Transform cam_result_rotate_around;

	public FakeTransform spawn_mutant;

	private FakeTransform campos_fathr_gen;

	private FakeTransform campos_mothr_gen;

	private FakeTransform campos_first_gen;

	private FakeTransform campos_second_gen;

	private FakeTransform campos_mutant_gen;

	private FakeTransform rotate_around;

	private FakeTransform mid_mutant;

	private FakeTransform rot_point;

	private FakeTransform cam_curr_dest;

	public Transform spawn_father;

	public Transform spawn_mother;

	public GameObject prefab_breed_button;

	public Transform button_parent;

	public Animation header_fade;

	public Animation result_emerge;

	public RectTransform[] elements_to_reverse;

	private List<GameObject> buttons = new List<GameObject>();

	private Vector2 buttons_parent_start_pos;

	private Vector3 prev_mouse;

	private float buttons_velocity;

	public TextMeshProUGUI select_Father_text;

	public Color col_select_father_Text;

	public Color col_select_mother_Text;

	public Color col_select_mutant_text;

	public Sprite spr_select_father_button;

	public Sprite spr_select_mother_button;

	public Sprite spr_premium_button;

	public Sprite spr_mutant_button;

	public state state_t;

	public GameObject prev_button_pressed;

	public GameObject accept_button;

	private GameObject father;

	private GameObject mother;

	public GameObject result;

	public TextMeshProUGUI animal_selected_name;

	public TextMeshProUGUI animal_one_name_;

	public TextMeshProUGUI animal_two_name_;

	public GameObject plus_obj;

	public GameObject equals_obj;

	private float cam_lerp_speed;

	public float result_rot_angle;

	public float result_cam_h;

	public float result_cam_view_h;

	public float result_view_dist;

	private bool viewing_result;

	public bool view_result_rotate;

	private Vector3 elevator_start_pos;

	private bool can_interact_with_buttons;

	public TextMeshProUGUI text_result_name;

	public GameObject text_THE;

	public TextMeshProUGUI text_perk;

	public Image img_perk;

	private string father_creature;

	private string mother_creature;

	private string mutant_creature;

	private string prev_mother = "";

	private string prev_father = "";

	private List<string> creatures_created;

	private float max_buttons_y;

	private GameObject attempted_to_click_button;

	private float release_button_timer;

	private string starting_perk_key = "";

	public Animation results_anm;

	private bool cam_lerp;

	public bool initial_pick_animal = true;

	public GameObject elevator;

	public GameObject pos_elevator_finished;

	public GameObject breeder_fine_details;

	private bool on_battle_skipBreed;

	private buttons_pos curr_buttons_pos = buttons_pos.right;

	public GameObject perk_display;

	public GameObject leveup_button;

	public GameObject banner_button_A;

	public GameObject banner_button_B;

	public GameObject type_mutation_bubbles;

	private GameObject mutant;

	public Canvas canvas;

	private bool lerp_mutants;

	private GameObject bubbles;

	public bool paid_companion;

	public TextMeshProUGUI accept_Text;

	private int selected_parent_name_request_id;

	private IEnumerator dealyed_adjust_mini_the;

	private int redraw_buttons_timer;

	private int n_buttons;

	private IEnumerator blobble;

	public void Start_0()
	{
		Instance = this;
	}

	public void Start_1()
	{
		CreateCameraPoints();
		PopupControl.Instance.HideAll();
		if (!MapEditorControl.Instance.editing_map)
		{
			short slotShort = PlayerData.Instance.GetSlotShort("PLAYER_ALIVE", PlayerData.filename_t.general);
			switch (slotShort)
			{
			case 2:
				SkipBreedScreen(true, GameController.Instance.GetSavedPlayerZoneOnSlot(), GameController.Instance.GetSavedPlayerPositionOnSlot(), null, false);
				CameraAnglesControl.Instance.SnapCam(0.65f);
				GameController.Instance.sound_death();
				GameController.Instance.ShowDeathScreen("new death anm 2");
				WindowPrefabsControl.Instance.CreateScreen("You Died - bottom left", WindowPrefabsControl.build_into_t.GAME_CTR);
				break;
			case 0:
				if (PlayerData.Instance.GetGlobalShort("dev_mode") == 1)
				{
					string randomCreature = CreatureMorpherUtils.Instance.GetRandomCreature();
					string randomCreature2 = CreatureMorpherUtils.Instance.GetRandomCreature();
					BreedComplete(randomCreature, randomCreature2, "DEV MODE");
					CameraAnglesControl.Instance.SnapCam(0.65f);
					PlayBreedWhoosh();
				}
				else
				{
					GraphicsControl.Instance.SetShadowsOnBreeder();
					SetUpBreeder();
					GameController.Instance.SetBackground_Breeder();
					GameController.Instance.SetLightAngleToDadAnimal();
					CameraAnglesControl.Instance.PreloadChunksBeforeGameBegin();
				}
				break;
			default:
				SkipBreedScreen(false, GameController.Instance.GetSavedPlayerZoneOnSlot(), GameController.Instance.GetSavedPlayerPositionOnSlot(), TransitionControl.Instance.StartFadeBackInSilent, false);
				TransitionControl.Instance.ShowSplash(true);
				PopupControl.Instance.ShowConnecting("Loading world", PopupControl.context.initial_load_world);
				break;
			}
		}
		else
		{
			SkipBreedScreenMapEditor();
			MapEditorControl.Instance.OnEnterGame();
		}
		spawn_mutant = new FakeTransform();
		accept_Text.text = TranslationControl.Instance.TranslateGeneral("ACCEPT", "GUI");
		prev_mouse = GamepadInput.Instance.GetMousePosition();
		can_interact_with_buttons = true;
	}

	public void TransitionBackToBreeder(breeder_transition transition)
	{
		GameController.Instance.enabled = false;
		GameplayGUIControl.Instance.HideGameplayGui();
		GraphicsControl.Instance.SetShadowsOnBreeder();
		switch (transition)
		{
		case breeder_transition.on_death:
			initial_pick_animal = true;
			breeder_fine_details.SetActive(true);
			SetUpBreeder(state.select_father);
			GameController.Instance.SetBackground_Breeder();
			CameraAnglesControl.Instance.PreloadChunksBeforeGameBegin();
			GameController.Instance.breeder_floor_plane.SetActive(true);
			GameController.Instance.breeder_floor_plane.transform.position = Vector3.zero;
			ZoneDataControl.Instance.ColorizePlane(new Color(1f, 1f, 1f, 1f));
			break;
		case breeder_transition.on_companion:
			cam_lerp = true;
			cam_lerp_speed = 5f;
			ViewResult(CompanionController.Instance.EGG.transform, -1.5f);
			GameController.Instance.SetBackground_NPC();
			break;
		case breeder_transition.on_mutation:
			SetUpBreeder(state.select_mutant);
			GameController.Instance.SetBackground_NPC();
			break;
		}
	}

	private void DestroyButtons()
	{
		foreach (GameObject button in buttons)
		{
			UnityEngine.Object.Destroy(button);
		}
		buttons.Clear();
		n_buttons = 0;
	}

	private void SetUpBreeder(state state_t = state.select_father)
	{
		creatures_created = new List<string>();
		CreateButtons(CreatureMorpherUtils.Instance.default_creature_names, false);
		bool isEditor = Application.isEditor;
		if (PlayerData.Instance.GetGlobalShort("creature_pack_1") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Mix 2)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_2") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Mix 3)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_3") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Food 3)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_4") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Food 1)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_5") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Vehicles)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_6") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Food 2)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_7") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Mix 1)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_11") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Cute 1)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_10") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Bugs)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_8") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Dogs)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_9") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (People)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_12") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Cute 2)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_13") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Birds)"), true);
		}
		if (PlayerData.Instance.GetGlobalShort("creature_pack_14") == 1 || isEditor)
		{
			CreateButtons(CreatureMorpherUtils.Instance.GetPackCreatures("Animal Pack (Jungle)"), true);
		}
		List<string> list = new List<string>();
		for (int i = 0; i < PlayerData.Instance.GetGlobalShort("n_free_creatures"); i++)
		{
			string globalString = PlayerData.Instance.GetGlobalString("free_animal_" + i);
			if (!creatures_created.Contains(globalString))
			{
				list.Add(globalString);
			}
		}
		if (list.Count != 0)
		{
			CreateButtons(list, true);
		}
		max_buttons_y = (float)(int)((float)(n_buttons - 1) / 3f) * 110f;
		cam_lerp = true;
		SetState(state_t);
	}

	private void CreateCameraPoints()
	{
		rot_point = new FakeTransform();
		float screenRatio = GetScreenRatio();
		campos_fathr_gen = new FakeTransform();
		campos_fathr_gen.position = Vector3.Lerp(campos_fathr_4_by_3.position, campos_fathr_16_by_9.position, screenRatio);
		campos_fathr_gen.rotation = Quaternion.Lerp(campos_fathr_4_by_3.rotation, campos_fathr_16_by_9.rotation, screenRatio);
		campos_mothr_gen = new FakeTransform();
		campos_mothr_gen.position = Vector3.Lerp(campos_mothr_4_by_3.position, campos_mothr_16_by_9.position, screenRatio);
		campos_mothr_gen.rotation = Quaternion.Lerp(campos_mothr_4_by_3.rotation, campos_mothr_16_by_9.rotation, screenRatio);
		campos_first_gen = new FakeTransform();
		campos_second_gen = new FakeTransform();
		campos_mutant_gen = new FakeTransform();
		mid_mutant = new FakeTransform();
		buttons_parent_start_pos = button_parent.transform.localPosition;
		elevator_start_pos = campos_result.parent.transform.localPosition;
	}

	private void EndBreeder()
	{
		release_button_timer = 0f;
		attempted_to_click_button = null;
		prev_button_pressed = null;
		DestroyButtons();
		StopViewingResult();
		cam_lerp = false;
		HideBanners();
	}

	public void PressFinishedBreeding()
	{
		PopupControl.Instance.SetButtonWasPressed();
		if (state_t == state.view_companion_hatch)
		{
			GameController.Instance.UNPAUSE_GAME();
			StopViewingResult();
			cam_lerp = false;
			HideBanners();
			if (!paid_companion)
			{
				StartCoroutine(DelayedCompanionAd());
			}
			else
			{
				paid_companion = false;
			}
			InitializeGameplay(true);
			state_t = state.none;
			GameplayGUIControl.Instance.GiveAllOverheads();
			GameplayGUIControl.Instance.ShowGameplayGui();
			StartCoroutine(DelayedHideBreeder(2f));
			return;
		}
		EndBreeder();
		UnityEngine.Object.Destroy(mother);
		UnityEngine.Object.Destroy(father);
		BreedComplete(father_creature, mother_creature, text_result_name.text);
		PlayBreedWhoosh();
		foreach (GameObject item in ChunkControl.Instance.enable_on_accept)
		{
			if (!(item != null))
			{
				continue;
			}
			item.SetActive(true);
			if (item.GetComponent<SharedCreature>() != null && item.GetComponent<SharedCreature>().is_local_mob && (!(GameController.Instance.player != null) || !(item == GameController.Instance.player)))
			{
				item.GetComponent<SharedCreature>().ReEnable();
				item.GetComponent<CreatureBrain>().ReEnable();
			}
		}
		ChunkControl.Instance.enable_on_accept.Clear();
	}

	private void BreedComplete(string parent0, string parent1, string result_name)
	{
		GameplayGUIControl.Instance.ShowGameplayGui();
		AudioControl.Instance.PlayGenericClick();
		AudioControl.Instance.PlayIntroMusic();
		AdvertControl.Instance.ADS_num_rebreeds = 0;
		PlayerData.Instance.SetSlotShort("PLAYER_ALIVE", 1, PlayerData.filename_t.general);
		GameController.Instance.player_parent_creatures.Add(parent0);
		GameController.Instance.player_parent_creatures.Add(parent1);
		GameController.Instance.SaveParentCreaturesToDisk();
		PlayerData.Instance.SetSlotString("creatureName", result_name, PlayerData.filename_t.general);
		GameController.Instance.OverwritePlayerLevel(1, "");
		GameController.Instance.SavePlayerLevelToDisk();
		GameplayGUIControl.Instance.text_playerLevel.text = "Level 1";
		GameplayGUIControl.Instance.RedrawAllStatNibs();
		GameplayGUIControl.Instance.RedrawSkillPointsSpendableText();
		PerkControl.Instance.InitializeEmptyPerkList();
		if (starting_perk_key == "")
		{
			starting_perk_key = "perk_eagle_eye";
		}
		PerkControl.Instance.OverwritePerkLevel(starting_perk_key, PerkControl.Instance.GetPerkLevel(starting_perk_key) + 1);
		PerkControl.Instance.SavePerkLevel(starting_perk_key);
		PerkControl.Instance.perk_slot_A = starting_perk_key;
		PerkControl.Instance.SaveEquippedPerksToDisk();
		GameplayGUIControl.Instance.RedrawEquippedPerkSlots();
		GameController.Instance.animate_exp_bar = true;
		GameController.Instance.ResetVariables();
		MobControl.Instance.SpawnMainPlayer(GameController.Instance.player_parent_creatures, campos_result.transform.position + Vector3.up * SharedCreature.H, "LOCAL");
		GameplayGUIControl.Instance.DrawComboText();
		GameController.Instance.StartTrackingDepth();
		GameController.Instance.UNPAUSE_GAME();
		state_t = state.none;
		ZoneData new_zone_data = ZoneDataControl.Instance.LoadOverworld();
		ZoneDataControl.Instance.ChangeZone(new_zone_data, ZoneDataControl.change_zone_type.custom_position_no_transition, campos_result.transform.position, null, true, false, false);
		GameController.time_of_day = 0.35f;
		InitializeGameplay(false);
		StartCoroutine(DelayedHideBreeder(2f));
	}

	public void PlayBreedWhoosh()
	{
		AudioControl.Instance.Play(AudioControl.Instance.sfx_game_Start, 0.8f);
	}

	public void InitializeGameplay(bool on_mutate_or_breed)
	{
		GraphicsControl.Instance.SetShadowsOnGameplay();
		GraphicsControl.Instance.TryEnableFog();
		initial_pick_animal = false;
		GameController.Instance.enabled = true;
		GameController.Instance.SetBackground_Explore();
		GameController.Instance.start_daynight_cycle();
		breeder_fine_details.SetActive(false);
		if (!on_mutate_or_breed)
		{
			GameController.Instance.breeder_floor_plane.SetActive(false);
			return;
		}
		if (ChunkControl.Instance.player_zone == "overworld")
		{
			ShopControl.Instance.ReEnableNearbyObjects();
		}
		GameplayGUIControl.Instance.txt_GUI_player_combo.text = "";
	}

	public IEnumerator DelayedHideBreeder(float secs)
	{
		yield return new WaitForSeconds(secs);
		base.gameObject.SetActive(false);
	}

	private void RandomizeButtons()
	{
		for (int i = 0; i < 30; i++)
		{
			SwapTwoButtons(UnityEngine.Random.Range(0, buttons.Count), UnityEngine.Random.Range(0, buttons.Count));
		}
	}

	private void SwapTwoButtons(int a, int b)
	{
		string creature = buttons[a].GetComponent<BreedButton>().creature;
		Sprite sprite = buttons[a].transform.Find("Image").GetComponent<Image>().sprite;
		Sprite sprite2 = buttons[a].GetComponent<Image>().sprite;
		buttons[a].GetComponent<BreedButton>().creature = buttons[b].GetComponent<BreedButton>().creature;
		buttons[a].transform.Find("Image").GetComponent<Image>().sprite = buttons[b].transform.Find("Image").GetComponent<Image>().sprite;
		buttons[a].GetComponent<Image>().sprite = buttons[b].GetComponent<Image>().sprite;
		buttons[b].GetComponent<BreedButton>().creature = creature;
		buttons[b].transform.Find("Image").GetComponent<Image>().sprite = sprite;
		buttons[b].GetComponent<Image>().sprite = sprite2;
	}

	public void PressTryBreedAgain()
	{
		if (state_t == state.view_companion_hatch)
		{
			PressRenameCompanion();
			return;
		}
		GetComponent<Animation>().Play("hide-banners");
		UnityEngine.Object.Destroy(mother);
		StopViewingResult();
		SetState(state.select_father);
		GameController.Instance.SetLightAngleToDadAnimal();
		AdvertControl.Instance.TryAd(AdvertControl.ad_context.on_breeder);
	}

	private IEnumerator SwitchToMother()
	{
		cam_curr_dest = campos_mothr_gen;
		cam_lerp_speed = 1f;
		yield return new WaitForSeconds(0.5f);
		SetState(state.select_mother);
	}

	private void CreateResultAnimal(bool reset_elevator)
	{
		if (result != null)
		{
			UnityEngine.Object.Destroy(result);
		}
		if (reset_elevator)
		{
			campos_result.parent.transform.localPosition = elevator_start_pos;
		}
		List<string> list = new List<string>();
		list.Add(father_creature);
		list.Add(mother_creature);
		result = CreatureMorpher.Instance.GetHybridLite_(list, LiteModel.context.creature_player, false, false);
		result.transform.SetParent(campos_result);
		CreatureMorpherUtils.Instance.SetLocalHeight(result, Vector3.zero);
	}

	private void SetPerkText()
	{
		starting_perk_key = result.GetComponent<LiteModel>().original.start_perk;
		text_perk.text = PerkControl.Instance.GetPerkDataForInfoDisplay(starting_perk_key).full_name;
		ResourceControl.Instance.AssignPerkSprite(starting_perk_key, img_perk);
	}

	public void PressAccept()
	{
		if (!can_interact_with_buttons)
		{
			return;
		}
		can_interact_with_buttons = false;
		HideButtons();
		switch (state_t)
		{
		case state.select_father:
			GameController.Instance.SetLightAngleToMomAnimal();
			StartCoroutine(SwitchToMother());
			break;
		case state.select_mother:
			StartCoroutine(CreateResultAnimalAndContinue(true, true));
			break;
		case state.select_mutant:
			ShopControl.Instance.mutation_scroll_white.GetComponent<Animation>().Play();
			results_anm.Play();
			break;
		}
	}

	private void SetResultText()
	{
		LiteModel component = result.GetComponent<LiteModel>();
		string creatureNameArticlePrefix = GetCreatureNameArticlePrefix(component.original.grammatical_gender);
		string text = "?";
		string grammatical_gender = component.original.grammatical_gender;
		string noun = component.original.noun;
		if (grammatical_gender == "M" || grammatical_gender == "?")
		{
			text = component.original.adjective_M;
		}
		else if (grammatical_gender == "F")
		{
			text = component.original.adjective_F;
		}
		else if (grammatical_gender == "N")
		{
			text = component.original.adjective_N;
		}
		string text2 = "?";
		switch (TranslationControl.Instance.use_language)
		{
		case TranslationControl.languages.English:
		case TranslationControl.languages.Russian:
		case TranslationControl.languages.German:
		case TranslationControl.languages.Korean:
		case TranslationControl.languages.Polish:
		case TranslationControl.languages.Turkish:
			text2 = text + " " + noun;
			break;
		case TranslationControl.languages.Portuguese:
		case TranslationControl.languages.Indonesian:
		case TranslationControl.languages.Spanish:
		case TranslationControl.languages.Arabic:
		case TranslationControl.languages.Vietnamese:
		case TranslationControl.languages.French:
		case TranslationControl.languages.Italian:
			text2 = noun + " " + text;
			break;
		case TranslationControl.languages.Thai:
			text2 = noun + text;
			break;
		case TranslationControl.languages.Japanese:
			text2 = text + noun;
			break;
		}
		SetBannerText(text2.ToUpper(), creatureNameArticlePrefix);
	}

	private void SetState(state state_t)
	{
		can_interact_with_buttons = true;
		header_fade.Play();
		RandomizeButtons();
		if (blobble != null)
		{
			StopCoroutine(blobble);
			blobble = null;
		}
		blobble = BobbleButtonsCoroutine();
		StartCoroutine(blobble);
		this.state_t = state_t;
		accept_button.GetComponent<CanvasGroup>().alpha = 1f;
		accept_button.SetActive(false);
		animal_selected_name.transform.parent.GetComponent<CanvasGroup>().alpha = 1f;
		animal_selected_name.text = "";
		button_parent.transform.localPosition = buttons_parent_start_pos;
		bool isBatchMode = Application.isBatchMode;
		buttons_pos buttons_pos;
		switch (state_t)
		{
		case state.select_mutant:
		{
			spawn_mutant.position = spawn_mother.position - spawn_father.position + GameController.Instance.player.transform.position;
			spawn_mutant.position.y = 0f;
			spawn_mutant.rotation = spawn_mother.transform.rotation;
			campos_mutant_gen.position = campos_mothr_gen.position - spawn_father.transform.position + GameController.Instance.player.transform.position;
			campos_mutant_gen.position.y = campos_mothr_gen.position.y;
			campos_mutant_gen.rotation = campos_mothr_gen.rotation;
			Vector3 vector = campos_mothr_gen.position - spawn_mother.transform.position;
			GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().StopEverything();
			Quaternion rotation = spawn_father.transform.rotation;
			GameController.Instance.player.GetComponent<SharedCreature>().SnapSpotterRotation(rotation);
			GameController.Instance.player.transform.rotation = rotation;
			cam_curr_dest = campos_mutant_gen;
			cam_lerp_speed = 3f;
			select_Father_text.text = "Pick a Mate";
			select_Father_text.color = col_select_mutant_text;
			foreach (GameObject button in buttons)
			{
				if (button.GetComponent<Image>().sprite != spr_premium_button)
				{
					button.GetComponent<Image>().sprite = spr_mutant_button;
				}
			}
			buttons_pos = buttons_pos.right;
			break;
		}
		case state.select_mother:
			select_Father_text.text = TranslationControl.Instance.TranslateGeneral("Pick a Mom", "GUI");
			select_Father_text.color = col_select_mother_Text;
			foreach (GameObject button2 in buttons)
			{
				if (button2.GetComponent<Image>().sprite != spr_premium_button)
				{
					button2.GetComponent<Image>().sprite = spr_select_mother_button;
				}
			}
			buttons_pos = buttons_pos.right;
			break;
		case state.select_father:
			cam_curr_dest = campos_fathr_gen;
			cam_lerp_speed = 3f;
			select_Father_text.text = TranslationControl.Instance.TranslateGeneral("Pick a Dad", "GUI");
			select_Father_text.color = col_select_father_Text;
			foreach (GameObject button3 in buttons)
			{
				if (button3.GetComponent<Image>().sprite != spr_premium_button)
				{
					button3.GetComponent<Image>().sprite = spr_select_father_button;
				}
			}
			buttons_pos = buttons_pos.left;
			break;
		default:
			buttons_pos = buttons_pos.left;
			break;
		}
		if (curr_buttons_pos != buttons_pos)
		{
			RectTransform[] array = elements_to_reverse;
			foreach (RectTransform r in array)
			{
				ReverseElement(r);
			}
			curr_buttons_pos = buttons_pos;
			animal_selected_name.horizontalAlignment = ((buttons_pos == buttons_pos.left) ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Left);
			if (curr_buttons_pos == buttons_pos.left)
			{
				((RectTransform)accept_button.transform).anchoredPosition = Vector2.right * 30f;
			}
			else
			{
				((RectTransform)accept_button.transform).anchoredPosition = Vector2.left * 30f;
			}
		}
	}

	private void Update()
	{
		if (Application.isEditor && GamepadInput.Instance.GetKeyDown(KeyCode.R))
		{
			if (result != null)
			{
				UnityEngine.Object.Destroy(result);
			}
			father_creature = CreatureMorpherUtils.Instance.GetRandomCreature();
			mother_creature = CreatureMorpherUtils.Instance.GetRandomCreature();
			StartCoroutine(CreateResultAnimalAndContinue(false, false));
		}
		if (can_interact_with_buttons)
		{
			if (GamepadInput.Instance.GetLMBDown())
			{
				prev_mouse = GamepadInput.Instance.GetMousePosition();
			}
			if (release_button_timer > 0f && GamepadInput.Instance.GetLMBUp())
			{
				SucceedClickButton(attempted_to_click_button);
				attempted_to_click_button = null;
				release_button_timer = 0f;
			}
			if (GamepadInput.Instance.GetLMB())
			{
				float num = (GamepadInput.Instance.GetMousePosition().y - prev_mouse.y) / canvas.scaleFactor;
				button_parent.transform.localPosition += new Vector3(0f, num, 0f);
				ClampButtonParent();
				buttons_velocity = num;
			}
			prev_mouse = GamepadInput.Instance.GetMousePosition();
		}
	}

	private void FixedUpdate()
	{
		if (state_t == state.select_mutant && lerp_mutants)
		{
			mutant.transform.position = Vector3.Lerp(mutant.transform.position, mid_mutant.position, Time.fixedDeltaTime * 3f);
			mutant.transform.localScale = Vector3.Lerp(mutant.transform.localScale, Vector3.zero, Time.fixedDeltaTime);
			GameController.Instance.player.transform.position = Vector3.Lerp(GameController.Instance.player.transform.position, mid_mutant.position, Time.fixedDeltaTime * 5f);
			GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.gameObject.transform.localScale = Vector3.Lerp(GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.gameObject.transform.localScale, Vector3.zero, Time.fixedDeltaTime * 2.5f);
		}
		if (redraw_buttons_timer == 0)
		{
			redraw_buttons_timer = 10;
			foreach (GameObject button in buttons)
			{
				if (0f - button.transform.localPosition.y - button_parent.transform.localPosition.y < 225f)
				{
					ResourceControl.Instance.AssignCreatureSprite(button.GetComponent<BreedButton>().creature, button.transform.Find("Image").GetComponent<Image>());
				}
			}
		}
		redraw_buttons_timer--;
		if (release_button_timer > 0f)
		{
			release_button_timer -= 1f;
		}
		if (viewing_result)
		{
			rot_point.position = rotate_around.position + new Vector3(Mathf.Sin(result_rot_angle) * result_view_dist, result_cam_h, Mathf.Cos(result_rot_angle) * result_view_dist);
			rot_point.LookAt(rotate_around.position + Vector3.up * result_cam_view_h);
		}
		if (view_result_rotate)
		{
			result_rot_angle -= 0.003f;
		}
		if (cam_lerp)
		{
			CameraAnglesControl.Instance.mainCamera.transform.position = Vector3.Lerp(CameraAnglesControl.Instance.mainCamera.transform.position, cam_curr_dest.position, Time.fixedDeltaTime * cam_lerp_speed);
			CameraAnglesControl.Instance.mainCamera.transform.rotation = Quaternion.Lerp(CameraAnglesControl.Instance.mainCamera.transform.rotation, cam_curr_dest.rotation, Time.fixedDeltaTime * cam_lerp_speed);
		}
		if (!GamepadInput.Instance.GetLMB())
		{
			button_parent.transform.localPosition += new Vector3(0f, buttons_velocity, 0f);
			buttons_velocity *= 0.94f;
			ClampButtonParent();
		}
	}

	public void TryClickBreedButton(GameObject clicked)
	{
		release_button_timer = 13f;
		attempted_to_click_button = clicked;
	}

	private void SucceedClickButton(GameObject clicked)
	{
		AudioControl.Instance.PlayGenericClick();
		if (prev_button_pressed != null)
		{
			prev_button_pressed.GetComponent<Animation>().Stop();
			prev_button_pressed.transform.localScale = Vector3.one;
		}
		prev_button_pressed = clicked;
		clicked.GetComponent<Animation>().Play("new-breedbutton-click");
		string creature = clicked.GetComponent<BreedButton>().creature;
		switch (state_t)
		{
		case state.select_mutant:
			mutant_creature = creature;
			break;
		case state.select_mother:
			mother_creature = creature;
			prev_mother = creature;
			break;
		case state.select_father:
			father_creature = creature;
			prev_father = creature;
			break;
		}
		accept_button.SetActive(true);
		switch (state_t)
		{
		case state.select_mutant:
			CreateParent(ref mutant, spawn_mutant.position, spawn_mutant.rotation, creature);
			break;
		case state.select_mother:
			CreateParent(ref mother, spawn_mother.transform.position, spawn_mother.transform.rotation, creature);
			break;
		case state.select_father:
			CreateParent(ref father, spawn_father.transform.position, spawn_father.transform.rotation, creature);
			break;
		}
	}

	private void ClampButtonParent()
	{
		if (button_parent.transform.localPosition.y < buttons_parent_start_pos.y)
		{
			button_parent.transform.localPosition = new Vector3(buttons_parent_start_pos.x, buttons_parent_start_pos.y, 0f);
		}
		else if (button_parent.transform.localPosition.y > max_buttons_y)
		{
			button_parent.transform.localPosition = new Vector3(buttons_parent_start_pos.x, max_buttons_y, 0f);
		}
	}

	public void AnimatedViewFirstCreature()
	{
		GameObject gameObject;
		if (state_t == state.select_mutant)
		{
			animal_one_name_.text = PlayerData.Instance.GetSlotString("creatureName", PlayerData.filename_t.general);
			gameObject = mutant;
		}
		else
		{
			animal_one_name_.text = father.GetComponent<LiteModel>().original.myName.ToUpper();
			gameObject = mother;
		}
		animal_two_name_.text = gameObject.GetComponent<LiteModel>().original.myName.ToUpper();
		AnimationFunctionsBreeder.Instance.OnTextWasSet();
		cam_lerp_speed = 3f;
		if (state_t == state.select_mutant)
		{
			float heightValue = GetHeightValue(GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.original.height);
			Vector3 position = GameController.Instance.player.transform.position;
			position.y = 0f;
			campos_first_gen.position = Vector3.Lerp(position + (campos_first_animal_short.position - spawn_father.position), position + (campos_first_animal_tall.position - spawn_father.position), heightValue);
			campos_first_gen.rotation = Quaternion.Lerp(campos_first_animal_short.rotation, campos_first_animal_tall.rotation, heightValue);
		}
		else
		{
			float heightValue2 = GetHeightValue(father.GetComponent<LiteModel>().original.height);
			campos_first_gen.position = Vector3.Lerp(campos_first_animal_short.position, campos_first_animal_tall.position, heightValue2);
			campos_first_gen.rotation = Quaternion.Lerp(campos_first_animal_short.rotation, campos_first_animal_tall.rotation, heightValue2);
			GameController.Instance.SetLightAngleToDadAnimal();
		}
		cam_curr_dest = campos_first_gen;
	}

	public void AnimatedViewSecondCreature()
	{
		if (state_t == state.select_mutant)
		{
			float heightValue = GetHeightValue(mutant.GetComponent<LiteModel>().original.height);
			campos_second_gen.position = Vector3.Lerp(spawn_mutant.position + (campos_second_animal_short.position - spawn_mother.position), spawn_mutant.position + (campos_second_animal_tall.position - spawn_mother.position), heightValue);
			campos_second_gen.rotation = Quaternion.Lerp(campos_second_animal_short.rotation, campos_second_animal_tall.rotation, heightValue);
		}
		else
		{
			float heightValue2 = GetHeightValue(mother.GetComponent<LiteModel>().original.height);
			campos_second_gen.position = Vector3.Lerp(campos_second_animal_short.position, campos_second_animal_tall.position, heightValue2);
			campos_second_gen.rotation = Quaternion.Lerp(campos_second_animal_short.rotation, campos_second_animal_tall.rotation, heightValue2);
			GameController.Instance.SetLightAngleToMomAnimal();
		}
		cam_curr_dest = campos_second_gen;
	}

	public void AnimatedViewResult()
	{
		if (state_t == state.select_mutant)
		{
			mid_mutant.position = Vector3.Lerp(mutant.transform.position, GameController.Instance.player.transform.position, 0.5f);
			mid_mutant.position.y = SharedCreature.H;
			ViewResult(mid_mutant, -1.5f);
			return;
		}
		result.transform.localRotation = Quaternion.identity;
		result.GetComponent<LiteModel>().StartAnimation(0);
		ViewResult(cam_result_rotate_around, 3f);
		GameController.Instance.SetLightAngleToResultAnimal();
	}

	public void AnimatedMergeMutants()
	{
		if (state_t == state.select_mutant)
		{
			lerp_mutants = true;
			bubbles = UnityEngine.Object.Instantiate(type_mutation_bubbles);
			bubbles.transform.position = new Vector3(mid_mutant.position.x, 0f, mid_mutant.position.z);
			AudioControl.Instance.Play(AudioControl.Instance.sfx_mutate);
		}
	}

	public void AdjustCamHeightToCreatureHeight(GameObject target_creature, bool creature_on_floor = false)
	{
		float heightValue = GetHeightValue(target_creature.GetComponent<LiteModel>().original.height);
		float num = (creature_on_floor ? 0.2f : 0f);
		result_cam_h = Mathf.Lerp(0.9f, 0.7f, heightValue) - num;
		result_cam_view_h = Mathf.Lerp(0.2f, 0.7f, heightValue) - num;
		result_view_dist = Mathf.Lerp(2.25f, 2.6f, heightValue);
	}

	public void AnimatedResultCreatureEmergeFromElevator()
	{
		if (state_t != state.select_mutant)
		{
			cam_lerp_speed = 1.5f;
			view_result_rotate = true;
			AdjustCamHeightToCreatureHeight(result);
			ShowBanners(banner_type.breed);
			result_emerge.Play();
		}
	}

	public void SetBannerText(string text, string THE_str = "")
	{
		text_result_name.text = text;
		if (THE_str != "")
		{
			text_THE.SetActive(true);
			text_THE.GetComponent<TextMeshProUGUI>().text = THE_str;
		}
		else
		{
			text_THE.SetActive(false);
		}
		if (THE_str != "")
		{
			if (dealyed_adjust_mini_the != null)
			{
				StopCoroutine(dealyed_adjust_mini_the);
				dealyed_adjust_mini_the = null;
			}
			dealyed_adjust_mini_the = DelayedAdjustMiniTHE();
			StartCoroutine(dealyed_adjust_mini_the);
		}
	}

	public void ShowBanners(banner_type banner_type_t)
	{
		GetComponent<Animation>().Play("show-banners");
		switch (banner_type_t)
		{
		case banner_type.breed:
		case banner_type.companion:
			banner_button_A.SetActive(true);
			banner_button_B.SetActive(true);
			leveup_button.SetActive(false);
			perk_display.SetActive(true);
			if (banner_type_t == banner_type.breed)
			{
				banner_button_A.transform.Find("Text").GetComponent<TextMeshProUGUI>().text = TranslationControl.Instance.TranslateGeneral("ACCEPT", "GUI");
				banner_button_B.transform.Find("Text (1)").GetComponent<TextMeshProUGUI>().text = TranslationControl.Instance.TranslateGeneral("TRY AGAIN", "GUI");
			}
			else
			{
				banner_button_A.transform.Find("Text").GetComponent<TextMeshProUGUI>().text = "OKAY";
				banner_button_B.transform.Find("Text (1)").GetComponent<TextMeshProUGUI>().text = "RENAME";
			}
			break;
		case banner_type.mutate:
			banner_button_A.SetActive(false);
			banner_button_B.SetActive(false);
			leveup_button.SetActive(true);
			perk_display.SetActive(false);
			break;
		}
	}

	public void HideBanners()
	{
		if (!on_battle_skipBreed)
		{
			GetComponent<Animation>().Play("hide-banners");
		}
	}

	private void ViewResult(Transform rotate_around, float start_rot)
	{
		FakeTransform fakeTransform = new FakeTransform();
		fakeTransform.position = rotate_around.position;
		fakeTransform.rotation = rotate_around.rotation;
		ViewResult(fakeTransform, start_rot);
	}

	private void ViewResult(FakeTransform rotate_around, float start_rot)
	{
		viewing_result = true;
		this.rotate_around = rotate_around;
		cam_curr_dest = rot_point;
		result_rot_angle = start_rot;
		result_cam_h = 0.6f;
		result_cam_view_h = 0f;
		result_view_dist = 2.4f;
	}

	private void StopViewingResult()
	{
		viewing_result = false;
		view_result_rotate = false;
	}

	public void OnMutateComplete()
	{
		if (state_t != state.select_mutant)
		{
			return;
		}
		lerp_mutants = false;
		UnityEngine.Object.Destroy(mutant);
		UnityEngine.Object.Destroy(bubbles);
		ShowBanners(banner_type.mutate);
		List<string> list = new List<string>();
		foreach (string item in GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.original.creatures_that_made_me)
		{
			list.Add(item);
		}
		list.Add(mutant.GetComponent<LiteModel>().original.creatures_that_made_me[0]);
		result = CreatureMorpher.Instance.GetHybridLite_(list, LiteModel.context.creature_player, false, false);
		result.transform.rotation = Quaternion.Euler(0f, 220f, 0f);
		result.GetComponent<LiteModel>().StartAnimation(0);
		string text = "?";
		string text2 = "?";
		string text3 = "?";
		TranslationControl.languages use_language = TranslationControl.Instance.use_language;
		switch (list.Count)
		{
		case 3:
			switch (use_language)
			{
			case TranslationControl.languages.English:
			case TranslationControl.languages.Turkish:
				text = "Mutant";
				break;
			case TranslationControl.languages.Russian:
				text = "мутировавший";
				text2 = "мутировавшая";
				text3 = "мутировавшего";
				break;
			case TranslationControl.languages.Portuguese:
			case TranslationControl.languages.Spanish:
			case TranslationControl.languages.Italian:
				text = "Mutante";
				text2 = "Mutante";
				break;
			case TranslationControl.languages.Indonesian:
				text = "Mutan";
				break;
			case TranslationControl.languages.Thai:
				text = "กลายพันธุ์";
				break;
			case TranslationControl.languages.Arabic:
				text = "متحوّل";
				text2 = "متحوّلة";
				break;
			case TranslationControl.languages.German:
				text = "Mutierter";
				text2 = "Mutierte";
				text3 = "Mutiertes";
				break;
			case TranslationControl.languages.Japanese:
				text = "突然変異の";
				break;
			case TranslationControl.languages.Korean:
				text = "돌연변이의";
				break;
			case TranslationControl.languages.Polish:
				text = "Zmutowany";
				text2 = "Zmutowana";
				text3 = "Zmutowane";
				break;
			case TranslationControl.languages.Vietnamese:
				text = "Đột Biến";
				break;
			case TranslationControl.languages.French:
				text = "Mutant";
				text2 = "Mutante";
				break;
			}
			break;
		case 4:
			switch (use_language)
			{
			case TranslationControl.languages.English:
				text = "Legendary";
				break;
			case TranslationControl.languages.Russian:
				text = "легендарный";
				text2 = "легендарная";
				text3 = "легендарное";
				break;
			case TranslationControl.languages.Portuguese:
				text = "Lendário";
				text2 = "Lendária";
				break;
			case TranslationControl.languages.Indonesian:
				text = "Legendaris";
				break;
			case TranslationControl.languages.Spanish:
				text = "Legendario";
				text2 = "Legendaria";
				break;
			case TranslationControl.languages.Thai:
				text = "ตำนาน";
				break;
			case TranslationControl.languages.Arabic:
				text = "أسطوري";
				text2 = "أسطورية";
				break;
			case TranslationControl.languages.German:
				text = "Legendärer";
				text2 = "Legendäre";
				text3 = "Legendäres";
				break;
			case TranslationControl.languages.Japanese:
				text = "伝説の";
				break;
			case TranslationControl.languages.Korean:
				text = "전설적인";
				break;
			case TranslationControl.languages.Polish:
				text = "Legendarny";
				text2 = "Legendarna";
				text3 = "Legendarne";
				break;
			case TranslationControl.languages.Turkish:
				text = "Efsanevi";
				break;
			case TranslationControl.languages.Vietnamese:
				text = "Huyền Thoại";
				break;
			case TranslationControl.languages.French:
				text = "Légendaire";
				text2 = "Légendaire";
				break;
			case TranslationControl.languages.Italian:
				text = "Leggendario";
				text2 = "Leggendaria";
				break;
			}
			break;
		case 5:
			switch (use_language)
			{
			case TranslationControl.languages.English:
				text = "God";
				break;
			case TranslationControl.languages.Russian:
				text = "Бог";
				text2 = "Бог";
				text3 = "Бог";
				break;
			case TranslationControl.languages.Portuguese:
				text = "De Deus";
				text2 = "De Deus";
				break;
			case TranslationControl.languages.Indonesian:
				text = "Tuhan";
				break;
			case TranslationControl.languages.Spanish:
				text = "Dios";
				text2 = "Dios";
				break;
			case TranslationControl.languages.Thai:
				text = "พระ เจ้า";
				break;
			case TranslationControl.languages.Arabic:
				text = "إلهيّ";
				text2 = "إلهيّة";
				break;
			case TranslationControl.languages.German:
				text = "Göttlicher";
				text2 = "Göttliche";
				text3 = "Göttliches";
				break;
			case TranslationControl.languages.Japanese:
				text = "神の";
				break;
			case TranslationControl.languages.Korean:
				text = "신의";
				break;
			case TranslationControl.languages.Polish:
				text = "Boski";
				text2 = "Boska";
				text3 = "Boskie";
				break;
			case TranslationControl.languages.Turkish:
				text = "İlahi";
				break;
			case TranslationControl.languages.Vietnamese:
				text = "Thần Thánh";
				break;
			case TranslationControl.languages.French:
				text = "Divin";
				text2 = "Divine";
				break;
			case TranslationControl.languages.Italian:
				text = "Divino";
				text2 = "Divina";
				break;
			}
			break;
		case 6:
			switch (use_language)
			{
			case TranslationControl.languages.English:
				text = "Mythical";
				break;
			case TranslationControl.languages.Russian:
				text = "мифический";
				text2 = "мифическая";
				text3 = "мифическое";
				break;
			case TranslationControl.languages.Portuguese:
			case TranslationControl.languages.Spanish:
				text = "Mítico";
				text2 = "Mítica";
				break;
			case TranslationControl.languages.Indonesian:
				text = "Mitos";
				break;
			case TranslationControl.languages.Thai:
				text = "ตํานาน";
				break;
			case TranslationControl.languages.Arabic:
				text = "أسطوري";
				text2 = "أسطورية";
				break;
			case TranslationControl.languages.German:
				text = "Mythischer";
				text2 = "Mythische";
				text3 = "Mythisches";
				break;
			case TranslationControl.languages.Japanese:
				text = "神話の";
				break;
			case TranslationControl.languages.Korean:
				text = "신화의";
				break;
			case TranslationControl.languages.Polish:
				text = "Mityczny";
				text2 = "Mityczna";
				text3 = "Mityczne";
				break;
			case TranslationControl.languages.Turkish:
				text = "Efsanevi";
				break;
			case TranslationControl.languages.Vietnamese:
				text = "Huyền Thoại";
				break;
			case TranslationControl.languages.French:
				text = "Mythique";
				text2 = "Mythique";
				break;
			case TranslationControl.languages.Italian:
				text = "Mitico";
				text2 = "Mitica";
				break;
			}
			break;
		case 7:
			switch (use_language)
			{
			case TranslationControl.languages.English:
				text = "Unholy";
				break;
			case TranslationControl.languages.Russian:
				text = "демонический";
				text2 = "демонический";
				text3 = "демоническое";
				break;
			case TranslationControl.languages.Portuguese:
			case TranslationControl.languages.Spanish:
				text = "Demoníaco";
				text2 = "Demoníaca";
				break;
			case TranslationControl.languages.Indonesian:
				text = "Jurang";
				break;
			case TranslationControl.languages.Thai:
				text = "ไม่หมกหวา";
				break;
			case TranslationControl.languages.Arabic:
				text = "نجس";
				text2 = "نجسة";
				break;
			case TranslationControl.languages.German:
				text = "Unheiliger";
				text2 = "Unheilige";
				text3 = "Unheiliges";
				break;
			case TranslationControl.languages.Japanese:
				text = "不浄な";
				break;
			case TranslationControl.languages.Korean:
				text = "불경한";
				break;
			case TranslationControl.languages.Polish:
				text = "Nieświęty";
				text2 = "Nieświęta";
				text3 = "Nieświęte";
				break;
			case TranslationControl.languages.Turkish:
				text = "Kutsal Olmayan";
				break;
			case TranslationControl.languages.Vietnamese:
				text = "Ô Uế";
				break;
			case TranslationControl.languages.French:
				text = "Impie";
				text2 = "Impure";
				break;
			case TranslationControl.languages.Italian:
				text = "Empio";
				text2 = "Empia";
				break;
			}
			break;
		default:
			switch (use_language)
			{
			case TranslationControl.languages.English:
				text = "Supreme";
				break;
			case TranslationControl.languages.Russian:
				text = "верховный";
				text2 = "высшая";
				text3 = "высшее";
				break;
			case TranslationControl.languages.Portuguese:
			case TranslationControl.languages.Spanish:
			case TranslationControl.languages.Italian:
				text = "Supremo";
				text2 = "Suprema";
				break;
			case TranslationControl.languages.Indonesian:
				text = "Tertinggi";
				break;
			case TranslationControl.languages.Thai:
				text = "ฎีกา";
				break;
			case TranslationControl.languages.Arabic:
				text = "أسمى";
				text2 = "أسمى";
				break;
			case TranslationControl.languages.German:
				text = "Oberster";
				text2 = "Oberste";
				text3 = "Oberstes";
				break;
			case TranslationControl.languages.Japanese:
				text = "至高の";
				break;
			case TranslationControl.languages.Korean:
				text = "최고의";
				break;
			case TranslationControl.languages.Polish:
				text = "Najwyższy";
				text2 = "Najwyższa";
				text3 = "Najwyższe";
				break;
			case TranslationControl.languages.Turkish:
				text = "Yüce";
				break;
			case TranslationControl.languages.Vietnamese:
				text = "Tối Cao";
				break;
			case TranslationControl.languages.French:
				text = "Suprême";
				text2 = "Suprême";
				break;
			}
			break;
		}
		StartCoroutine(FinishMutateResultWhenReady(text, text2, text3));
	}

	public void AcceptMutant()
	{
		GameController.Instance.UNPAUSE_GAME();
		EndBreeder();
		result.transform.localRotation = Quaternion.identity;
		GainExtraLevels(12);
		PlayerData.Instance.SetSlotString("creatureName", text_result_name.text, PlayerData.filename_t.general);
		GameController.Instance.player_parent_creatures.Add(mutant_creature);
		GameController.Instance.SaveParentCreaturesToDisk();
		InitializeGameplay(true);
		state_t = state.none;
		GameplayGUIControl.Instance.GiveAllOverheads();
		GameplayGUIControl.Instance.ShowGameplayGui();
		StartCoroutine(DelayedHideBreeder(2f));
	}

	private IEnumerator DelayedCompanionAd()
	{
		yield return new WaitForSeconds(1.7f);
		AdvertControl.Instance.TryAd(AdvertControl.ad_context.FORCED);
	}

	public void SkipBreedScreen(bool player_auto_dead, string start_zone, Vector3 start_position, Action on_interior_model_complete, bool send_respawn)
	{
		elevator.transform.localPosition = pos_elevator_finished.transform.localPosition;
		AudioControl.Instance.PlayIntroMusic();
		GameController.Instance.EnableElevator(false);
		GameController.Instance.ResetVariables();
		LoadEverythingFromDisk(start_position);
		InitializeGameplay(false);
		text_result_name.text = PlayerData.Instance.GetSlotString("creatureName", PlayerData.filename_t.general);
		ZoneData new_zone_data = ZoneDataControl.Instance.LoadZoneDataFromDisk(start_zone);
		ZoneDataControl.Instance.ChangeZone(new_zone_data, ZoneDataControl.change_zone_type.custom_position, start_position, on_interior_model_complete, true, false, true);
		CompanionController.Instance.RecreateAllCompanions();
		if (player_auto_dead)
		{
			UnityEngine.Object.Destroy(GameController.Instance.player);
		}
		StartCoroutine(DelayedHideBreeder(0.1f));
	}

	public void SkipBreedScreenMapEditor()
	{
		elevator.transform.localPosition = pos_elevator_finished.transform.localPosition;
		AudioControl.Instance.PlayIntroMusic();
		GameController.Instance.EnableElevator(false);
		InitializeGameplay(false);
		ZoneDataControl.Instance.ChangeZone(ZoneDataControl.Instance.LoadOverworld(), ZoneDataControl.change_zone_type.custom_position, MapEditorControl.Instance.editor_start_position, null, true, false, true);
		StartCoroutine(DelayedHideBreeder(0.1f));
	}

	public void LoadEverythingFromDisk(Vector3 player_start_position)
	{
		GameController.Instance.LoadPlayerLevelFromDisk();
		GameplayGUIControl.Instance.text_playerLevel.text = "Level " + GameController.Instance.playerLevel;
		GameController.Instance.LoadSkillPointsSpendableFromDisk();
		GameplayGUIControl.Instance.RedrawSkillPointsSpendableText();
		GameController.Instance.LoadCurrentExpFromDisk();
		GameController.Instance.animate_exp_bar = true;
		GameController.Instance.LoadPlayerStatsFromDisk();
		GameplayGUIControl.Instance.RedrawAllStatNibs();
		GameController.Instance.LoadParentCreaturesFromDisk();
		MobControl.Instance.SpawnMainPlayer(GameController.Instance.player_parent_creatures, player_start_position, "LOCAL");
		GameplayGUIControl.Instance.DrawComboText();
		GameController.Instance.StartTrackingDepth();
		CreatureMorpherUtils.Instance.CreateMutantParticle(GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.GetComponent<LiteModel>());
		GameController.Instance.prev_player_pos = player_start_position;
		PerkControl.Instance.LoadPerkLevelsFromDisk();
		PerkControl.Instance.LoadEquippedPerksFromDisk();
		PerkControl.Instance.LoadPerkScreenPositioningFromDisk();
		PerkControl.Instance.LoadGenomesFromDisk();
		GameplayGUIControl.Instance.RedrawEquippedPerkSlots();
		inventory_ctr.Instance.LoadInventory();
	}

	public void GainExtraLevels(int n_levelups)
	{
		int num = GameController.Instance.playerLevel;
		int currentEXP = GameController.Instance.currentEXP;
		int num2 = GameController.Instance.NextLevelExp(num);
		int num3 = (int)((1f - (float)currentEXP / (float)num2) * (float)num2) + 2;
		for (int i = 0; i < n_levelups - 1; i++)
		{
			num++;
			num3 += GameController.Instance.NextLevelExp(num);
		}
		GameController.Instance.currentEXP = num3 + currentEXP;
		GameController.Instance.SaveCurrentExpToDisk();
		GameController.Instance.animate_exp_bar = true;
		GameController.Instance.showOverheadNotifAbovePlayer("+" + num3 + " Exp!", true, true);
	}

	private void CreateParent(ref GameObject parent, Vector3 position, Quaternion rotation, string creature_name)
	{
		int request_id = ++selected_parent_name_request_id;
		if (parent != null)
		{
			UnityEngine.Object.Destroy(parent);
		}
		parent = CreatureMorpher.Instance.GetHybridLite_(creature_name, LiteModel.context.breed_parent_animal, false, false);
		CreatureMorpherUtils.Instance.SetLocalHeight(parent, position);
		parent.transform.rotation = rotation;
		parent.GetComponent<LiteModel>().StartAnimation(0);
		StartCoroutine(SetSelectedParentNameWhenReady(parent, request_id));
	}

	private void HideButtons()
	{
		header_fade.Play("fade_out_2");
		animal_selected_name.transform.parent.GetComponent<Animation>().Play("fade_out_2");
		accept_button.GetComponent<Animation>().Play("fade_out_2");
		foreach (GameObject button in buttons)
		{
			button.GetComponent<Animation>().Play("new-breedbutton-disappear");
		}
	}

	private IEnumerator BobbleButtonsCoroutine()
	{
		foreach (GameObject button in buttons)
		{
			button.GetComponent<Animation>().Stop();
			button.transform.localScale = Vector3.zero;
		}
		for (int i = 0; i <= 12; i++)
		{
			buttons[i].GetComponent<Animation>().Play("new-breedbutton-appear");
			AudioControl.Instance.PlayPitch(AudioControl.Instance.sfx_bubble, UnityEngine.Random.Range(0.8f, 1f), 0.6f);
			yield return new WaitForSeconds(0.05f);
		}
		for (int j = 13; j < buttons.Count; j++)
		{
			buttons[j].transform.localScale = Vector3.one;
		}
	}

	private void CreateButtons(List<string> creature_names, bool premium)
	{
		for (int i = 0; i < creature_names.Count; i++)
		{
			int num = n_buttons;
			int num2 = (int)((float)num / 3f);
			GameObject gameObject = UnityEngine.Object.Instantiate(prefab_breed_button);
			gameObject.transform.SetParent(button_parent);
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.zero;
			gameObject.transform.localPosition = new Vector3((float)(num - num2 * 3) * 110f - 110f, (float)(-num2) * 110f, 0f);
			gameObject.transform.Find("Image").GetComponent<Image>().enabled = false;
			gameObject.GetComponent<BreedButton>().creature = creature_names[i];
			creatures_created.Add(creature_names[i]);
			if (premium)
			{
				gameObject.GetComponent<Image>().sprite = spr_premium_button;
			}
			buttons.Add(gameObject);
			n_buttons++;
		}
	}

	public static string FirstCharUpper(string input, CultureInfo culture = null)
	{
		if (string.IsNullOrEmpty(input))
		{
			return input;
		}
		if (culture == null)
		{
			culture = CultureInfo.CurrentCulture;
		}
		int num = ((input.Length < 2 || !char.IsSurrogatePair(input, 0)) ? 1 : 2);
		return input.Substring(0, num).ToUpper(culture) + input.Substring(num);
	}

	private float GetHeightValue(float height)
	{
		return height * 1.9084f - 0.3416f;
	}

	private float GetScreenRatio()
	{
		return (float)Screen.width / (float)Screen.height * 2.25225f - 3.00225f;
	}

	public void ReverseElement(RectTransform R)
	{
		Vector2 vector = new Vector2(1f - R.anchorMin.x, R.anchorMax.y);
		R.anchorMin = vector;
		R.anchorMax = vector;
		R.anchoredPosition = Vector2.zero;
	}

	private void PressRenameCompanion()
	{
		GameObject gameObject = WindowPrefabsControl.Instance.CreateScreen("COMPANION_RENAME_HATCH", WindowPrefabsControl.build_into_t.breed_ctr, WindowPrefabsControl.set_transform_t.over_top);
		gameObject.transform.Find("window").Find("input").GetComponent<TMP_InputField>().SetTextWithoutNotify(Instance.text_result_name.text);
	}

	public void AcceptNewCompanionName()
	{
		string text = WindowPrefabsControl.Instance.GetScreen("COMPANION_RENAME_HATCH").transform.Find("window").Find("input").GetComponent<TMP_InputField>().text;
		WindowPrefabsControl.Instance.DestroyScreen("COMPANION_RENAME_HATCH");
		CompanionController.Instance.RenameCompanionOnHatch(text);
	}

	private void DoCreateResultAnimalAndContinue(bool reset_elevator, bool play_results_anm_on_complete)
	{
		StartCoroutine(CreateResultAnimalAndContinue(reset_elevator, play_results_anm_on_complete));
	}

	private IEnumerator CreateResultAnimalAndContinue(bool reset_elevator, bool play_results_anm_on_complete)
	{
		CreateResultAnimal(reset_elevator);
		LiteModel result_model = ((result != null) ? result.GetComponent<LiteModel>() : null);
		while (result_model != null && !result_model.visuals_ready)
		{
			yield return null;
		}
		if (!(result == null) && !(result_model == null))
		{
			SetResultText();
			SetPerkText();
			if (play_results_anm_on_complete)
			{
				results_anm.Play();
			}
		}
	}

	private IEnumerator FinishMutateResultWhenReady(string adjective_M, string adjective_F, string adjective_N)
	{
		LiteModel result_model = ((result != null) ? result.GetComponent<LiteModel>() : null);
		while (result_model != null && !result_model.visuals_ready)
		{
			yield return null;
		}
		if (result == null || result_model == null)
		{
			yield break;
		}
		string creatureNameArticlePrefix = GetCreatureNameArticlePrefix(result_model.original.grammatical_gender);
		string noun = result_model.original.noun;
		string grammatical_gender = result_model.original.grammatical_gender;
		string text = "???";
		if (!Startup.StringNullOrWhitespace(noun))
		{
			text = char.ToUpper(noun[0]) + noun.Substring(1);
		}
		string text2 = "?";
		if (grammatical_gender == "M" || grammatical_gender == "?")
		{
			text2 = adjective_M;
		}
		else if (grammatical_gender == "F")
		{
			text2 = adjective_F;
		}
		else if (grammatical_gender == "N")
		{
			text2 = adjective_N;
		}
		switch (TranslationControl.Instance.use_language)
		{
		case TranslationControl.languages.English:
		case TranslationControl.languages.Russian:
		case TranslationControl.languages.German:
		case TranslationControl.languages.Korean:
		case TranslationControl.languages.Polish:
		case TranslationControl.languages.Turkish:
			SetBannerText(text2 + " " + text, creatureNameArticlePrefix);
			break;
		case TranslationControl.languages.Portuguese:
		case TranslationControl.languages.Indonesian:
		case TranslationControl.languages.Spanish:
		case TranslationControl.languages.Arabic:
		case TranslationControl.languages.Vietnamese:
		case TranslationControl.languages.French:
		case TranslationControl.languages.Italian:
			SetBannerText(text + " " + text2, creatureNameArticlePrefix);
			break;
		case TranslationControl.languages.Thai:
			SetBannerText(text + text2, creatureNameArticlePrefix);
			break;
		case TranslationControl.languages.Japanese:
			SetBannerText(text2 + text, creatureNameArticlePrefix);
			break;
		}
		UnityEngine.Object.Destroy(GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel.gameObject);
		GameController.Instance.player.transform.position = new Vector3(mid_mutant.position.x, SharedCreature.H, mid_mutant.position.z);
		GameController.Instance.player.transform.localScale = Vector3.one;
		result.transform.SetParent(GameController.Instance.player.transform.Find("model goes here"));
		CreatureMorpherUtils.Instance.SetLocalHeight(result, Vector3.zero);
		GameController.Instance.player.GetComponent<SharedCreature>().myCreatureModel = result_model;
		GameController.Instance.player.GetComponent<SharedCreature>().OnEquipmentChanged();
		CreatureMorpherUtils.Instance.CreateMutantParticle(result_model);
		view_result_rotate = true;
		AdjustCamHeightToCreatureHeight(result, true);
	}

	private IEnumerator SetSelectedParentNameWhenReady(GameObject parent_obj, int request_id)
	{
		LiteModel model = ((parent_obj != null) ? parent_obj.GetComponent<LiteModel>() : null);
		while (model != null && !model.visuals_ready)
		{
			yield return null;
		}
		if (!(parent_obj == null) && !(model == null) && request_id == selected_parent_name_request_id)
		{
			animal_selected_name.text = FirstCharUpper(model.original.myName);
		}
	}

	private string GetCreatureNameArticlePrefix(string gender)
	{
		bool flag = gender == "M" || gender == "?";
		bool flag2 = gender == "F";
		switch (TranslationControl.Instance.use_language)
		{
		case TranslationControl.languages.English:
			return "THE";
		case TranslationControl.languages.Russian:
		case TranslationControl.languages.Indonesian:
		case TranslationControl.languages.Thai:
		case TranslationControl.languages.Japanese:
		case TranslationControl.languages.Korean:
		case TranslationControl.languages.Polish:
		case TranslationControl.languages.Turkish:
		case TranslationControl.languages.Vietnamese:
			return "";
		case TranslationControl.languages.Portuguese:
			if (flag)
			{
				return "O";
			}
			if (flag2)
			{
				return "A";
			}
			break;
		case TranslationControl.languages.Spanish:
			if (flag)
			{
				return "EL";
			}
			if (flag2)
			{
				return "LA";
			}
			break;
		case TranslationControl.languages.Arabic:
			return "الـ";
		case TranslationControl.languages.German:
			if (flag)
			{
				return "DER";
			}
			if (flag2)
			{
				return "DIE";
			}
			if (gender == "N")
			{
				return "DAS";
			}
			break;
		case TranslationControl.languages.French:
			if (flag)
			{
				return "LE";
			}
			if (flag2)
			{
				return "LA";
			}
			break;
		case TranslationControl.languages.Italian:
			if (flag)
			{
				return "IL";
			}
			if (flag2)
			{
				return "LA";
			}
			break;
		}
		return "THE";
	}

	private IEnumerator DelayedAdjustMiniTHE()
	{
		while (!text_result_name.gameObject.activeInHierarchy)
		{
			yield return new WaitForEndOfFrame();
		}
		yield return new WaitForEndOfFrame();
		int num = Mathf.Max(-32 - (int)(text_result_name.renderedWidth * 0.5f), -333);
		text_THE.transform.localPosition = new Vector3(num, text_THE.transform.localPosition.y, 0f);
	}
}
