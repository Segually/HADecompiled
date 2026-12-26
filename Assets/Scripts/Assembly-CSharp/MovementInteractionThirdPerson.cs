using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MovementInteractionThirdPerson : MonoBehaviour
{
	private enum TpButtonKind
	{
		Interact = 0,
		Attack = 1,
		TargetSelect = 2
	}

	private class TpButtonEntry
	{
		public TpButtonKind kind;

		public int targetId;

		public GameObject targetObj;

		public GameObject instance;

		public ThirdPersonInteractButton buttonScript;

		public TextMeshProUGUI text;

		public Image img;

		public Image circleImg;

		public CanvasGroup canvasGroup;
	}

	private struct TpCandidate
	{
		public GameObject obj;

		public float dot;

		public float dist;

		public float score;

		public int id;
	}

	private struct TpUnifiedCandidate
	{
		public GameObject obj;

		public bool isAttack;

		public float score;

		public int id;
	}

	private struct TpTargetSelectCandidate
	{
		public GameObject obj;

		public float distSqr;

		public int id;
	}

	private enum ThirdPersonLockPhase
	{
		None = 0,
		Phase1 = 1,
		Phase2 = 2
	}

	private enum TpTargetSelectMode
	{
		None = 0,
		CastProjectileAtEnemy = 1,
		CastProjectileAtAlly = 2,
		PickCompanionTarget = 3
	}

	private enum TpFloorPickMode
	{
		None = 0,
		PickCustomCastLocation = 1,
		PickCompanionWalkLocation = 2
	}

	private MovementInteractionControl _ctrl;

	private float third_person_interactable_highlight_radius = 3f;

	private float third_person_interactable_lock_duration = 1f;

	private const int TP_TOTAL_BUTTONS = 3;

	private readonly List<GameObject> tp_top_interact_candidates = new List<GameObject>(3);

	private readonly Dictionary<int, TpButtonEntry> tp_interact_buttons = new Dictionary<int, TpButtonEntry>(4);

	private readonly List<int> tp_interact_tmp_remove_ids = new List<int>(16);

	private readonly List<TpCandidate> tp_interact_candidate_buffer = new List<TpCandidate>(64);

	private readonly HashSet<int> tp_interact_candidate_seen_ids = new HashSet<int>();

	private readonly List<GameObject> tp_visible_interact_candidates = new List<GameObject>(4);

	private bool tp_interactable_lock_active;

	private GameObject tp_highlighted_interactable;

	private float tp_interactable_lock_phase1_end_time;

	private GameObject tp_interactable_lock_target_obj;

	private ThirdPersonLockPhase tp_interactable_lock_phase;

	private bool tp_proximity_highlight_active;

	private float third_person_attack_highlight_radius = 5f;

	private float third_person_attack_lock_duration = 1f;

	private float third_person_ranged_extra_attack_fan_half_angle_degrees = 25f;

	private float third_person_ranged_extra_attack_max_distance = 25f;

	private const int TP_RANGED_FAN_MAX_BUTTONS = 8;

	private readonly List<GameObject> tp_top_attack_candidates = new List<GameObject>(3);

	private readonly Dictionary<int, TpButtonEntry> tp_attack_buttons = new Dictionary<int, TpButtonEntry>(4);

	private readonly List<int> tp_attack_tmp_remove_ids = new List<int>(16);

	private readonly List<TpCandidate> tp_attack_candidate_buffer = new List<TpCandidate>(64);

	private readonly HashSet<int> tp_attack_candidate_seen_ids = new HashSet<int>();

	private readonly List<GameObject> tp_visible_attack_candidates = new List<GameObject>(4);

	private readonly Dictionary<int, TpButtonEntry> tp_ranged_fan_attack_buttons = new Dictionary<int, TpButtonEntry>(10);

	private readonly List<int> tp_ranged_fan_attack_tmp_remove_ids = new List<int>(10);

	private readonly List<TpCandidate> tp_ranged_fan_attack_candidate_buffer = new List<TpCandidate>(12);

	private readonly HashSet<int> tp_ranged_fan_attack_seen_ids = new HashSet<int>();

	private readonly List<GameObject> tp_visible_ranged_fan_attack_candidates = new List<GameObject>(8);

	private bool tp_attack_lock_active;

	private GameObject tp_attack_locked_target_obj;

	private int tp_attack_locked_target_id;

	private float tp_attack_lock_phase1_end_time;

	private ThirdPersonLockPhase tp_attack_lock_phase;

	private float third_person_button_alpha_locked_on = 0.2f;

	private float third_person_button_alpha_normal = 1f;

	private float tp_suppress_highlight_until_time;

	private readonly List<TpUnifiedCandidate> tp_unified_candidate_buffer = new List<TpUnifiedCandidate>(10);

	private const float TP_CANDIDATE_REFRESH_INTERVAL = 0.05f;

	private const float TP_CANDIDATE_REFRESH_MOVE_THRESHOLD_SQR = 0.04f;

	private const float TP_CANDIDATE_REFRESH_FWD_DOT_THRESHOLD = 0.99f;

	private const float TP_SPATIAL_INDEX_REFRESH_INTERVAL = 0.5f;

	private const float TP_RANGED_FAN_CANDIDATE_REFRESH_INTERVAL = 0.2f;

	private const float TP_RANGED_FAN_CANDIDATE_REFRESH_MOVE_THRESHOLD_SQR = 0.04f;

	private const float TP_RANGED_FAN_CANDIDATE_REFRESH_FWD_DOT_THRESHOLD = 0.99f;

	private bool tp_force_candidate_refresh = true;

	private bool tp_has_candidate_refresh_snapshot;

	private float tp_next_candidate_refresh_time;

	private Vector3 tp_last_candidate_refresh_player_pos = Vector3.zero;

	private Vector3 tp_last_candidate_refresh_player_fwd = Vector3.forward;

	private int tp_last_candidate_refresh_interactable_count = -1;

	private int tp_last_candidate_refresh_combatant_count = -1;

	private bool tp_last_candidate_refresh_ranged_weapon;

	private int tp_last_candidate_refresh_interact_lock_id;

	private int tp_last_candidate_refresh_attack_lock_id;

	private TpTargetSelectMode tp_last_candidate_refresh_target_select_mode;

	private bool tp_force_ranged_fan_ui_refresh = true;

	private bool tp_force_ranged_fan_candidate_refresh = true;

	private bool tp_has_ranged_fan_candidate_snapshot;

	private float tp_next_ranged_fan_candidate_refresh_time;

	private Vector3 tp_last_ranged_fan_candidate_player_pos = Vector3.zero;

	private Vector3 tp_last_ranged_fan_candidate_player_fwd = Vector3.forward;

	private int tp_last_ranged_fan_candidate_combatant_count = -1;

	private bool tp_force_spatial_index_refresh = true;

	private float tp_next_spatial_index_refresh_time;

	private int tp_last_spatial_index_interactable_count = -1;

	private int tp_last_spatial_index_combatant_count = -1;

	private readonly Dictionary<long, List<GameObject>> tp_interactable_spatial_index = new Dictionary<long, List<GameObject>>(64);

	private readonly Dictionary<long, List<GameObject>> tp_combatant_spatial_index = new Dictionary<long, List<GameObject>>(64);

	private readonly List<GameObject> tp_nearby_interactable_source_buffer = new List<GameObject>(64);

	private readonly List<GameObject> tp_nearby_attack_source_buffer = new List<GameObject>(128);

	private int third_person_target_selection_max_buttons = 15;

	private bool tp_target_select_active;

	private TpTargetSelectMode tp_target_select_mode;

	private readonly Dictionary<int, TpButtonEntry> tp_target_select_buttons = new Dictionary<int, TpButtonEntry>(32);

	private readonly List<int> tp_target_select_tmp_remove_ids = new List<int>(32);

	private readonly List<TpTargetSelectCandidate> tp_target_select_candidate_buffer = new List<TpTargetSelectCandidate>(128);

	private readonly List<GameObject> tp_visible_target_select_candidates = new List<GameObject>(32);

	private bool tp_floor_pick_active;

	private TpFloorPickMode tp_floor_pick_mode;

	private bool tp_floor_click_being_held;

	private bool tp_floor_processed_click_start;

	private bool tp_floor_processed_click_release = true;

	private Vector3 tp_floor_previous_clicked_at = Vector3.zero;

	private bool tp_floor_has_valid_hit;

	public void Initialize(MovementInteractionControl control)
	{
		_ctrl = control;
	}

	private void InvalidateThirdPersonCandidateRefreshCache()
	{
		tp_next_candidate_refresh_time = 0f;
		tp_has_ranged_fan_candidate_snapshot = false;
		tp_next_ranged_fan_candidate_refresh_time = 0f;
		tp_force_candidate_refresh = true;
		tp_has_candidate_refresh_snapshot = false;
		tp_force_ranged_fan_ui_refresh = true;
		tp_force_ranged_fan_candidate_refresh = true;
		tp_force_spatial_index_refresh = true;
		tp_next_spatial_index_refresh_time = 0f;
	}

	private void ClearHighlights()
	{
		tp_highlighted_interactable = null;
		tp_proximity_highlight_active = false;
	}

	private void ResetInteractUI()
	{
		tp_top_interact_candidates.Clear();
		tp_visible_interact_candidates.Clear();
		DestroyAllButtons(tp_interact_buttons);
	}

	private void ResetAttackUI()
	{
		tp_top_attack_candidates.Clear();
		tp_visible_attack_candidates.Clear();
		tp_visible_ranged_fan_attack_candidates.Clear();
		DestroyAllButtons(tp_attack_buttons);
		DestroyAllButtons(tp_ranged_fan_attack_buttons);
	}

	private static void DestroyButtonById(Dictionary<int, TpButtonEntry> dict, int id)
	{
		TpButtonEntry value;
		if (dict != null && dict.TryGetValue(id, out value))
		{
			if (value != null && value.instance != null)
			{
				Destroy(value.instance);
			}
			dict.Remove(id);
		}
	}

	private static void DestroyAllButtons(Dictionary<int, TpButtonEntry> dict)
	{
		if (dict == null)
		{
			return;
		}
		foreach (KeyValuePair<int, TpButtonEntry> item in dict)
		{
			TpButtonEntry value = item.Value;
			if (value != null && value.instance != null)
			{
				Destroy(value.instance);
			}
		}
		dict.Clear();
	}

	private static bool IsIdInVisibleList(int id, List<GameObject> visible, int cap)
	{
		if (visible == null || cap < 1)
		{
			return false;
		}
		for (int i = 0; i < visible.Count && i < cap; i++)
		{
			GameObject gameObject = visible[i];
			if (!(gameObject == null) && gameObject.GetInstanceID() == id)
			{
				return true;
			}
		}
		return false;
	}

	private void PruneButtons(Dictionary<int, TpButtonEntry> dict, List<GameObject> visible, int cap, int preserveId, List<int> tmpRemoveIds)
	{
		tmpRemoveIds.Clear();
		foreach (KeyValuePair<int, TpButtonEntry> item in dict)
		{
			int key = item.Key;
			TpButtonEntry value = item.Value;
			if (value == null || value.instance == null || value.targetObj == null)
			{
				tmpRemoveIds.Add(key);
			}
			else if ((preserveId == 0 || key != preserveId) && !IsIdInVisibleList(key, visible, cap))
			{
				tmpRemoveIds.Add(key);
			}
		}
		for (int i = 0; i < tmpRemoveIds.Count; i++)
		{
			DestroyButtonById(dict, tmpRemoveIds[i]);
		}
	}

	private void PlayCreationAnimationIfAny(GameObject buttonInstance)
	{
		if (!(buttonInstance == null))
		{
			Animation component = buttonInstance.GetComponent<Animation>();
			if (!(component == null))
			{
				component.Stop();
				component.Play();
			}
		}
	}

	private void ApplyCanvasGroupAlpha(CanvasGroup cg, float alpha)
	{
		if (!(cg == null))
		{
			if (alpha < 0f)
			{
				alpha = 0f;
			}
			if (Mathf.Abs(cg.alpha - alpha) > 0.0001f)
			{
				cg.alpha = alpha;
			}
		}
	}

	private void ApplyButtonAlpha(TpButtonEntry entry, float alpha)
	{
		if (entry != null)
		{
			ApplyCanvasGroupAlpha(entry.canvasGroup, alpha);
		}
	}

	private void ApplyThirdPersonButtonCircleColor(GameObject buttonInstance, bool isAttack)
	{
		if (!(buttonInstance == null))
		{
			ApplyThirdPersonButtonCircleColor(FindThirdPersonButtonCircleImage(buttonInstance), isAttack);
		}
	}

	private void ApplyThirdPersonButtonCircleColor(TpButtonEntry entry, bool isAttack)
	{
		if (entry != null)
		{
			if (entry.circleImg == null && entry.instance != null)
			{
				entry.circleImg = FindThirdPersonButtonCircleImage(entry.instance);
			}
			ApplyThirdPersonButtonCircleColor(entry.circleImg, isAttack);
		}
	}

	private static Image FindThirdPersonButtonCircleImage(GameObject buttonInstance)
	{
		if (buttonInstance == null)
		{
			return null;
		}
		Transform transform = buttonInstance.transform.Find("circle");
		if (transform != null)
		{
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				return component;
			}
		}
		Image[] componentsInChildren = buttonInstance.GetComponentsInChildren<Image>(true);
		foreach (Image image in componentsInChildren)
		{
			if (image != null && image.gameObject.name == "circle")
			{
				return image;
			}
		}
		return null;
	}

	private static void ApplyThirdPersonButtonCircleColor(Image circleImg, bool isAttack)
	{
		if (!(circleImg == null))
		{
			Color color = new Color(1f, isAttack ? 0.43f : 0.95f, 0.4f, 0.59f);
			if (circleImg.color != color)
			{
				circleImg.color = color;
			}
		}
	}

	private static void ApplyButtonLabel(TpButtonEntry entry, string label)
	{
		if (entry != null && !(entry.text == null))
		{
			string text = label ?? "";
			if (!(entry.text.text == text))
			{
				entry.text.text = text;
			}
		}
	}

	private static void ApplyButtonSprite(TpButtonEntry entry, Sprite sprite)
	{
		if (entry != null && !(entry.img == null) && !(entry.img.sprite == sprite))
		{
			entry.img.sprite = sprite;
		}
	}

	private void ApplyPrompt(TpButtonEntry entry, GameObject targetObj)
	{
		if (entry != null && !(targetObj == null) && !(entry.text == null) && !(entry.img == null))
		{
			InventoryUtils.graphic_text_pair graphicTextPair = InventoryUtils.GetGraphicTextPair(targetObj);
			ApplyButtonLabel(entry, graphicTextPair.text);
			ApplyButtonSprite(entry, graphicTextPair.graphic);
		}
	}

	private void ApplyAttackPrompt(TpButtonEntry entry, GameObject targetObj)
	{
		if (entry == null || targetObj == null || entry.text == null || entry.img == null)
		{
			return;
		}
		Combatant component = targetObj.GetComponent<Combatant>();
		string label = TranslationControl.Instance.TranslateGeneral("Attack", "PlayStyles");
		Sprite sprite = _ctrl.interact_attack;
		bool isAttack = true;
		if (component != null)
		{
			if (component.mob_type == Combatant.TYPE_T.creature)
			{
				SharedCreature component2 = targetObj.GetComponent<SharedCreature>();
				if (component2 != null)
				{
					int brain_type = (int)component2.brain_type;
					if (brain_type == 10 || brain_type == 6 || (brain_type == 7 && !component2.IsTargettingPlayerOrMyCompanions(true, true)))
					{
						label = TranslationControl.Instance.TranslateGeneral("Speak", "PlayStyles");
						sprite = _ctrl.interact_speak;
						isAttack = false;
					}
				}
			}
			else if (component.mob_type == Combatant.TYPE_T.mineral)
			{
				label = TranslationControl.Instance.TranslateGeneral("Mine", "PlayStyles");
				sprite = _ctrl.interact_mine;
			}
		}
		ApplyButtonLabel(entry, label);
		ApplyButtonSprite(entry, sprite);
		ApplyThirdPersonButtonCircleColor(entry, isAttack);
	}

	private void ApplyTargetSelectPrompt(TpButtonEntry entry, bool enemyRed)
	{
		if (entry != null && !(entry.text == null) && !(entry.img == null))
		{
			ApplyButtonLabel(entry, TranslationControl.Instance.TranslateGeneral("Target", "PlayStyles"));
			ApplyButtonSprite(entry, _ctrl.interact_target);
			ApplyThirdPersonButtonCircleColor(entry, enemyRed);
		}
	}

	private void ApplyRangedFanAttackPrompt(TpButtonEntry entry, GameObject targetObj)
	{
		if (entry != null && !(targetObj == null))
		{
			ApplyAttackPrompt(entry, targetObj);
			ApplyButtonSprite(entry, _ctrl.interact_target);
		}
	}

	private bool TryGetRectTransform(GameObject inst, out RectTransform rt)
	{
		rt = null;
		if (inst == null)
		{
			return false;
		}
		rt = inst.transform as RectTransform;
		if (rt == null)
		{
			rt = inst.GetComponent<RectTransform>();
		}
		return rt != null;
	}

	private void SnapOverhead(TpButtonEntry entry, Vector3 worldPos)
	{
		RectTransform rt;
		if (entry != null && !(entry.instance == null) && TryGetRectTransform(entry.instance, out rt))
		{
			MobControl.Instance.SnapOverheadGeneric(rt, worldPos, 0f, true);
		}
	}

	private void SnapOverheadNoMaxDistanceCutoff(TpButtonEntry entry, Vector3 worldPos)
	{
		RectTransform rt;
		if (entry == null || entry.instance == null || !TryGetRectTransform(entry.instance, out rt))
		{
			return;
		}
		Canvas gui_canvas = WindowControl.Instance.gui_canvas;
		RectTransform rect = (RectTransform)gui_canvas.transform;
		Camera main = Camera.main;
		Camera worldCamera = gui_canvas.worldCamera;
		if (CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person)
		{
			float num = Mathf.Clamp01((Vector3.Distance(worldPos, CameraAnglesControl.Instance.follow_position) - 4f) / 6f);
			rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, num);
		}
		Vector3 vector = main.WorldToScreenPoint(worldPos);
		Vector2 localPoint;
		if (vector.z <= 0f)
		{
			rt.anchoredPosition = Vector2.one * 999f;
		}
		else if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, vector, worldCamera, out localPoint))
		{
			rt.anchoredPosition = localPoint;
		}
	}

	private void SnapInteractButton(TpButtonEntry entry, GameObject targetObj)
	{
		if (entry != null && !(targetObj == null))
		{
			SnapOverhead(entry, targetObj.transform.position + Vector3.up * 0.75f);
		}
	}

	private void SnapCombatantButton(TpButtonEntry entry, GameObject targetObj)
	{
		if (entry != null && !(targetObj == null))
		{
			Combatant component = targetObj.GetComponent<Combatant>();
			Vector3 worldPos = ((component != null) ? GetCombatantAimPoint(targetObj, component) : (targetObj.transform.position + Vector3.up * 0.5f));
			SnapOverhead(entry, worldPos);
		}
	}

	private void SnapCombatantButtonNoMaxDistanceCutoff(TpButtonEntry entry, GameObject targetObj)
	{
		if (entry != null && !(targetObj == null))
		{
			Combatant component = targetObj.GetComponent<Combatant>();
			Vector3 worldPos = ((component != null) ? GetCombatantAimPoint(targetObj, component) : (targetObj.transform.position + Vector3.up * 0.5f));
			SnapOverheadNoMaxDistanceCutoff(entry, worldPos);
		}
	}

	private TpButtonEntry EnsureButton(Dictionary<int, TpButtonEntry> dict, GameObject targetObj, TpButtonKind kind, ThirdPersonInteractButton.TpButtonType clickType, string missingButtonWarning, Action<TpButtonEntry> configureVisuals)
	{
		if (_ctrl == null)
		{
			return null;
		}
		if (!MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || targetObj == null)
		{
			return null;
		}
		int instanceID = targetObj.GetInstanceID();
		TpButtonEntry value;
		if (dict.TryGetValue(instanceID, out value))
		{
			if (value != null && value.instance != null)
			{
				value.targetObj = targetObj;
				value.kind = kind;
				value.targetId = instanceID;
				if (value.buttonScript != null)
				{
					value.buttonScript.BindTarget(targetObj, clickType);
				}
				if (!value.instance.activeSelf)
				{
					value.instance.SetActive(true);
				}
				if (configureVisuals != null)
				{
					configureVisuals(value);
				}
				return value;
			}
			dict.Remove(instanceID);
		}
		GameObject gameObject = Instantiate(_ctrl.third_person_interact_button_prefab, WindowControl.Instance.overheads_folder.transform, false);
		TpButtonEntry tpButtonEntry = new TpButtonEntry();
		tpButtonEntry.kind = kind;
		tpButtonEntry.targetId = instanceID;
		tpButtonEntry.targetObj = targetObj;
		tpButtonEntry.instance = gameObject;
		tpButtonEntry.buttonScript = gameObject.GetComponent<ThirdPersonInteractButton>();
		if (tpButtonEntry.buttonScript != null)
		{
			tpButtonEntry.text = tpButtonEntry.buttonScript.labelText;
			tpButtonEntry.img = tpButtonEntry.buttonScript.handImage;
			tpButtonEntry.canvasGroup = tpButtonEntry.buttonScript.canvasGroup;
		}
		if (tpButtonEntry.text == null)
		{
			Transform transform = gameObject.transform.Find("text");
			tpButtonEntry.text = ((transform != null) ? transform.GetComponent<TextMeshProUGUI>() : null);
		}
		if (tpButtonEntry.img == null)
		{
			Transform transform2 = gameObject.transform.Find("hand");
			tpButtonEntry.img = ((transform2 != null) ? transform2.GetComponent<Image>() : null);
		}
		tpButtonEntry.circleImg = FindThirdPersonButtonCircleImage(gameObject);
		if (tpButtonEntry.canvasGroup == null)
		{
			tpButtonEntry.canvasGroup = gameObject.GetComponent<CanvasGroup>();
		}
		if (tpButtonEntry.buttonScript != null)
		{
			tpButtonEntry.buttonScript.BindTarget(targetObj, clickType);
		}
		else
		{
			Debug.LogWarning(missingButtonWarning);
		}
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(true);
		}
		if (configureVisuals != null)
		{
			configureVisuals(tpButtonEntry);
		}
		PlayCreationAnimationIfAny(gameObject);
		ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, third_person_button_alpha_normal);
		dict[instanceID] = tpButtonEntry;
		return tpButtonEntry;
	}

	private TpButtonEntry EnsureInteractButtonForTarget(GameObject targetObj)
	{
		return EnsureButton(tp_interact_buttons, targetObj, TpButtonKind.Interact, ThirdPersonInteractButton.TpButtonType.Interact, "MovementInteractionThirdPerson: Interact prefab is missing ThirdPersonInteractButton component.", delegate(TpButtonEntry e)
		{
			ApplyThirdPersonButtonCircleColor(e, false);
		});
	}

	private TpButtonEntry EnsureAttackButtonForTarget(GameObject targetObj)
	{
		return EnsureButton(tp_attack_buttons, targetObj, TpButtonKind.Attack, ThirdPersonInteractButton.TpButtonType.Attack, "MovementInteractionThirdPerson: Unified prefab is missing ThirdPersonInteractButton component (needed for attack buttons too).", delegate(TpButtonEntry e)
		{
			ApplyThirdPersonButtonCircleColor(e, true);
		});
	}

	private TpButtonEntry EnsureRangedFanAttackButtonForTarget(GameObject targetObj)
	{
		return EnsureButton(tp_ranged_fan_attack_buttons, targetObj, TpButtonKind.Attack, ThirdPersonInteractButton.TpButtonType.Attack, "MovementInteractionThirdPerson: Unified prefab is missing ThirdPersonInteractButton component (needed for ranged fan attack buttons).", delegate(TpButtonEntry e)
		{
			ApplyThirdPersonButtonCircleColor(e, true);
		});
	}

	private TpButtonEntry EnsureTargetSelectButtonForTarget(GameObject targetObj)
	{
		return EnsureButton(tp_target_select_buttons, targetObj, TpButtonKind.TargetSelect, ThirdPersonInteractButton.TpButtonType.Attack, "MovementInteractionThirdPerson: Unified prefab is missing ThirdPersonInteractButton component (needed for target selection buttons).", delegate(TpButtonEntry e)
		{
			ApplyThirdPersonButtonCircleColor(e, true);
		});
	}

	public void StartupReset()
	{
		ResetInteractUI();
		ResetAttackUI();
		DestroyAllButtons(tp_target_select_buttons);
		ClearThirdPersonCombatLockMode(true);
		EndThirdPersonInteractableLockMode();
		ClearHighlights();
		tp_target_select_active = false;
		tp_target_select_mode = TpTargetSelectMode.None;
		EndThirdPersonFloorPickMode();
		tp_floor_click_being_held = false;
		tp_floor_processed_click_start = false;
		tp_floor_processed_click_release = true;
		tp_floor_previous_clicked_at = Vector3.zero;
		tp_floor_has_valid_hit = false;
		InvalidateThirdPersonCandidateRefreshCache();
	}

	public void OnCameraModeChanged(CameraAnglesControl.camera_mode from, CameraAnglesControl.camera_mode to)
	{
		if (from == CameraAnglesControl.camera_mode.third_person && to == CameraAnglesControl.camera_mode.top_down)
		{
			EndThirdPersonFloorPickMode();
			EndThirdPersonTargetSelectMode();
			EndThirdPersonInteractableLockMode();
			ClearThirdPersonCombatLockMode(true);
			ClearHighlights();
			ResetInteractUI();
			ResetAttackUI();
		}
		InvalidateThirdPersonCandidateRefreshCache();
	}

	public void FrameUpdate()
	{
		if (_ctrl == null || CameraAnglesControl.Instance == null)
		{
			return;
		}
		if (CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person || GetDesiredFloorPickMode() == TpFloorPickMode.None)
		{
			tp_floor_click_being_held = false;
			tp_floor_processed_click_start = false;
			tp_floor_processed_click_release = true;
			tp_floor_has_valid_hit = false;
			return;
		}
		if (!GamepadInput.Instance.GetLMB())
		{
			tp_floor_click_being_held = false;
			tp_floor_processed_click_start = false;
			return;
		}
		tp_floor_processed_click_release = false;
		tp_floor_click_being_held = true;
		tp_floor_has_valid_hit = false;
		Ray ray = Camera.main.ScreenPointToRay(GamepadInput.Instance.GetMousePosition());
		float enter;
		if (GameController.Instance.plane.Raycast(ray, out enter))
		{
			tp_floor_previous_clicked_at = ray.GetPoint(enter) + Vector3.up * SharedCreature.H;
			tp_floor_has_valid_hit = true;
		}
	}

	public void FixedTick()
	{
		bool flag = ShouldRefreshThirdPersonCandidateSets();
		if (UpdateThirdPersonFloorPickMode())
		{
			return;
		}
		if (!UpdateThirdPersonTargetSelectMode(flag))
		{
			UpdateThirdPersonInteractableLockMode();
			UpdateThirdPersonCombatLockMode();
			if (flag)
			{
				UpdateThirdPersonProximityHighlight();
				UpdateThirdPersonAttackProximityHighlight();
				RebuildThirdPersonVisibleCandidates();
				CommitThirdPersonCandidateRefreshSnapshot();
			}
			UpdateThirdPersonInteractButtonsUI();
			UpdateThirdPersonAttackButtonsUI();
		}
		else if (flag || tp_force_candidate_refresh)
		{
			CommitThirdPersonCandidateRefreshSnapshot();
		}
	}

	public bool IsThirdPersonMovementLockActive()
	{
		return tp_interactable_lock_active || tp_attack_lock_active;
	}

	public bool IsThirdPersonLockPhase2Active()
	{
		if (tp_interactable_lock_active && tp_interactable_lock_phase == ThirdPersonLockPhase.Phase2)
		{
			return true;
		}
		return tp_attack_lock_active && tp_attack_lock_phase == ThirdPersonLockPhase.Phase2;
	}

	public void CancelThirdPersonLockByMovementInput()
	{
		if (!tp_interactable_lock_active || tp_interactable_lock_phase != ThirdPersonLockPhase.Phase2)
		{
			if (!tp_attack_lock_active || tp_attack_lock_phase != ThirdPersonLockPhase.Phase2)
			{
				return;
			}
			if (!tp_interactable_lock_active)
			{
				CancelThirdPersonCombatLockByMovementInput();
				return;
			}
		}
		CancelThirdPersonInteractableLockByMovementInput();
	}

	public void ApplyThirdPersonOverheadsAllowedState(bool allowed)
	{
		if (!allowed)
		{
			ForceDestroyAndBlockAllThirdPersonButtons();
			return;
		}
		tp_top_interact_candidates.Clear();
		tp_visible_interact_candidates.Clear();
		tp_top_attack_candidates.Clear();
		tp_visible_attack_candidates.Clear();
		tp_suppress_highlight_until_time = Mathf.Max(tp_suppress_highlight_until_time, Time.time + 0.01f);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private void ForceDestroyAndBlockAllThirdPersonButtons()
	{
		EndThirdPersonFloorPickMode();
		EndThirdPersonTargetSelectMode();
		EndThirdPersonInteractableLockMode();
		ClearThirdPersonCombatLockMode(true);
		ClearHighlights();
		ResetInteractUI();
		ResetAttackUI();
		tp_suppress_highlight_until_time = Mathf.Max(tp_suppress_highlight_until_time, Time.time + 0.05f);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	public void OnInteractionBegan()
	{
		EndThirdPersonFloorPickMode();
		EndThirdPersonTargetSelectMode();
		EndThirdPersonInteractableLockMode();
		ClearThirdPersonCombatLockMode(true);
		ClearHighlights();
		tp_suppress_highlight_until_time = Time.time + 0.25f;
		ResetInteractUI();
		ResetAttackUI();
		InvalidateThirdPersonCandidateRefreshCache();
	}

	public void OnTargetMobKilled()
	{
		EndThirdPersonFloorPickMode();
		EndThirdPersonTargetSelectMode();
		EndThirdPersonInteractableLockMode();
		ClearThirdPersonCombatLockMode(false);
		ClearHighlights();
		tp_suppress_highlight_until_time = Time.time + 0.25f;
		ResetInteractUI();
		InvalidateThirdPersonCandidateRefreshCache();
	}

	public void OnGameplayReset()
	{
		EndThirdPersonFloorPickMode();
		EndThirdPersonTargetSelectMode();
		EndThirdPersonInteractableLockMode();
		ClearThirdPersonCombatLockMode(true);
		ClearHighlights();
		ResetInteractUI();
		ResetAttackUI();
		ApplyThirdPersonOverheadsAllowedState(MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	public void PlayerClickedThirdPersonInteractButton(GameObject targetObj)
	{
		if (MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed && CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person && !(GameController.Instance.player == null) && !(targetObj == null) && !tp_target_select_active && !tp_floor_pick_active)
		{
			BeginThirdPersonExecuteActionMode(targetObj);
		}
	}

	public void PlayerClickedThirdPersonAttackButton(GameObject targetObj)
	{
		if (MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed && CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person && !(GameController.Instance.player == null) && !(targetObj == null) && !tp_floor_pick_active)
		{
			if (tp_target_select_active)
			{
				HandleThirdPersonTargetSelectionClick(targetObj);
			}
			else if (!tp_interactable_lock_active && !(targetObj.GetComponent<Combatant>() == null))
			{
				BeginThirdPersonCombatLockMode(targetObj);
			}
		}
	}

	private TpFloorPickMode GetDesiredFloorPickMode()
	{
		if (_ctrl == null)
		{
			return TpFloorPickMode.None;
		}
		if (_ctrl.picking_cast_custom_location)
		{
			return TpFloorPickMode.PickCustomCastLocation;
		}
		return _ctrl.is_picking_companion_walk_location ? TpFloorPickMode.PickCompanionWalkLocation : TpFloorPickMode.None;
	}

	private bool ShouldProcessThirdPersonFloorPickClickLogic()
	{
		return _ctrl != null && !_ctrl.skip_input_for_one_frame && (_ctrl.picking_cast_custom_location || _ctrl.is_picking_companion_walk_location);
	}

	private void BeginThirdPersonFloorPickMode(TpFloorPickMode mode)
	{
		tp_floor_pick_active = true;
		tp_floor_pick_mode = mode;
		EndThirdPersonTargetSelectMode();
		EndThirdPersonInteractableLockMode();
		ClearThirdPersonCombatLockMode(true);
		ClearHighlights();
		ResetInteractUI();
		ResetAttackUI();
		tp_suppress_highlight_until_time = Mathf.Max(tp_suppress_highlight_until_time, Time.time + 0.01f);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private void EndThirdPersonFloorPickMode()
	{
		tp_floor_pick_active = false;
		tp_floor_pick_mode = TpFloorPickMode.None;
		tp_floor_click_being_held = false;
		tp_floor_processed_click_start = false;
		tp_floor_processed_click_release = true;
		tp_floor_has_valid_hit = false;
		tp_suppress_highlight_until_time = Mathf.Max(tp_suppress_highlight_until_time, Time.time + 0.01f);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private bool UpdateThirdPersonFloorPickMode()
	{
		TpFloorPickMode desiredFloorPickMode = GetDesiredFloorPickMode();
		if (desiredFloorPickMode != TpFloorPickMode.None && MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed && CameraAnglesControl.Instance != null && CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person && GameController.Instance.player != null)
		{
			if (!tp_floor_pick_active || tp_floor_pick_mode != desiredFloorPickMode)
			{
				BeginThirdPersonFloorPickMode(desiredFloorPickMode);
			}
			if (tp_floor_click_being_held)
			{
				if (ShouldProcessThirdPersonFloorPickClickLogic() && !tp_floor_processed_click_start)
				{
					HandleThirdPersonFloorPickClickStart();
				}
				tp_floor_processed_click_start = true;
				return true;
			}
			tp_floor_processed_click_start = false;
			tp_floor_processed_click_release = true;
			if (_ctrl != null && _ctrl.skip_input_for_one_frame)
			{
				_ctrl.skip_input_for_one_frame = false;
			}
			return true;
		}
		if (tp_floor_pick_active)
		{
			EndThirdPersonFloorPickMode();
		}
		return false;
	}

	private void HandleThirdPersonFloorPickClickStart()
	{
		if (_ctrl == null || !tp_floor_has_valid_hit)
		{
			return;
		}
		if (!_ctrl.picking_cast_custom_location)
		{
			if (_ctrl.is_picking_companion_walk_location)
			{
				ActiveCompanion currSelectedCompanion = CompanionController.Instance.GetCurrSelectedCompanion();
				if (currSelectedCompanion != null && currSelectedCompanion.obj != null)
				{
					currSelectedCompanion.obj.GetComponent<CreatureBrainCompanion>().ManuallySelectOverwriteWalkTo(tp_floor_previous_clicked_at);
				}
				ConstructionControl.Instance.DonePlacing(true, true);
			}
		}
		else
		{
			PerkControl.Instance.PlayerCastPerkAtTarget(PerkControl.Instance.about_to_cast_data, PerkControl.Instance.about_to_cast_lvl, null, tp_floor_previous_clicked_at);
			PerkControl.Instance.SpendMana(PerkControl.Instance.about_to_cast_data.GetManaCost(PerkControl.Instance.about_to_cast_lvl));
			ConstructionControl.Instance.DonePlacing(true, true);
		}
	}

	private void UpdateThirdPersonInteractButtonsUI()
	{
		if (tp_target_select_active || tp_floor_pick_active || !MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person)
		{
			ResetInteractUI();
			return;
		}
		if (tp_interactable_lock_active && tp_interactable_lock_target_obj == null)
		{
			EndThirdPersonInteractableLockMode();
		}
		if (tp_visible_interact_candidates.Count == 0)
		{
			DestroyAllButtons(tp_interact_buttons);
			return;
		}
		int num = ((tp_interactable_lock_active && tp_interactable_lock_target_obj != null) ? tp_interactable_lock_target_obj.GetInstanceID() : 0);
		for (int i = 0; i < 3 && i < tp_visible_interact_candidates.Count; i++)
		{
			GameObject gameObject = tp_visible_interact_candidates[i];
			if (gameObject == null)
			{
				continue;
			}
			TpButtonEntry tpButtonEntry = EnsureInteractButtonForTarget(gameObject);
			if (tpButtonEntry != null && !(tpButtonEntry.instance == null))
			{
				float alpha = ((num != 0 && gameObject.GetInstanceID() == num) ? third_person_button_alpha_locked_on : third_person_button_alpha_normal);
				ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, alpha);
				ApplyPrompt(tpButtonEntry, gameObject);
				SnapInteractButton(tpButtonEntry, gameObject);
			}
		}
		PruneButtons(tp_interact_buttons, tp_visible_interact_candidates, 3, num, tp_interact_tmp_remove_ids);
	}

	private void UpdateThirdPersonAttackButtonsUI()
	{
		if (tp_target_select_active || tp_floor_pick_active || !MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person)
		{
			ResetAttackUI();
			ClearThirdPersonCombatLockMode(true);
			return;
		}
		if (tp_interactable_lock_active)
		{
			ResetAttackUI();
			return;
		}
		if (tp_attack_lock_active && tp_attack_locked_target_obj == null)
		{
			ClearThirdPersonCombatLockMode(false);
		}
		if (tp_visible_attack_candidates.Count == 0)
		{
			DestroyAllButtons(tp_attack_buttons);
			UpdateThirdPersonRangedFanAttackButtonsUI();
			return;
		}
		for (int i = 0; i < 3 && i < tp_visible_attack_candidates.Count; i++)
		{
			GameObject gameObject = tp_visible_attack_candidates[i];
			if (gameObject == null)
			{
				continue;
			}
			TpButtonEntry tpButtonEntry = EnsureAttackButtonForTarget(gameObject);
			if (tpButtonEntry != null && !(tpButtonEntry.instance == null))
			{
				float alpha = ((tp_attack_lock_active && gameObject.GetInstanceID() == tp_attack_locked_target_id) ? third_person_button_alpha_locked_on : third_person_button_alpha_normal);
				ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, alpha);
				ApplyAttackPrompt(tpButtonEntry, gameObject);
				SnapCombatantButton(tpButtonEntry, gameObject);
			}
		}
		PruneButtons(tp_attack_buttons, tp_visible_attack_candidates, 3, tp_attack_lock_active ? tp_attack_locked_target_id : 0, tp_attack_tmp_remove_ids);
		UpdateThirdPersonRangedFanAttackButtonsUI();
	}

	private void RefreshThirdPersonRangedFanAttackButtons()
	{
		for (int i = 0; i < tp_visible_ranged_fan_attack_candidates.Count; i++)
		{
			GameObject gameObject = tp_visible_ranged_fan_attack_candidates[i];
			if (gameObject == null)
			{
				continue;
			}
			TpButtonEntry tpButtonEntry = EnsureRangedFanAttackButtonForTarget(gameObject);
			if (tpButtonEntry != null && !(tpButtonEntry.instance == null))
			{
				ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, third_person_button_alpha_normal);
				ApplyRangedFanAttackPrompt(tpButtonEntry, gameObject);
			}
		}
		PruneButtons(tp_ranged_fan_attack_buttons, tp_visible_ranged_fan_attack_candidates, tp_visible_ranged_fan_attack_candidates.Count, 0, tp_ranged_fan_attack_tmp_remove_ids);
		tp_force_ranged_fan_ui_refresh = false;
	}

	private void SnapThirdPersonRangedFanAttackButtons()
	{
		for (int i = 0; i < tp_visible_ranged_fan_attack_candidates.Count; i++)
		{
			GameObject gameObject = tp_visible_ranged_fan_attack_candidates[i];
			if (gameObject == null)
			{
				continue;
			}
			TpButtonEntry value;
			if (tp_ranged_fan_attack_buttons.TryGetValue(gameObject.GetInstanceID(), out value) && value != null && !(value.instance == null))
			{
				SnapCombatantButtonNoMaxDistanceCutoff(value, gameObject);
			}
		}
	}

	private void UpdateThirdPersonRangedFanAttackButtonsUI()
	{
		bool flag = !tp_target_select_active && !tp_floor_pick_active && MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed && CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person && !tp_interactable_lock_active && PlayerIsHoldingRangedWeapon();
		if (flag)
		{
			CreatureBrainLocalPlayer component = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
			flag = !(component != null && component.interaction_target != null);
		}
		if (!flag)
		{
			tp_visible_ranged_fan_attack_candidates.Clear();
			DestroyAllButtons(tp_ranged_fan_attack_buttons);
			tp_force_ranged_fan_ui_refresh = true;
			tp_force_ranged_fan_candidate_refresh = true;
			return;
		}
		if (ShouldRefreshThirdPersonRangedFanCandidates())
		{
			RebuildVisibleThirdPersonRangedFanAttackCandidates();
			CommitThirdPersonRangedFanCandidateSnapshot();
			tp_force_ranged_fan_ui_refresh = true;
		}
		if (tp_visible_ranged_fan_attack_candidates.Count == 0)
		{
			DestroyAllButtons(tp_ranged_fan_attack_buttons);
			return;
		}
		if (tp_force_ranged_fan_ui_refresh)
		{
			RefreshThirdPersonRangedFanAttackButtons();
		}
		SnapThirdPersonRangedFanAttackButtons();
	}

	private void BeginThirdPersonExecuteActionMode(GameObject targetInteractableObj)
	{
		if (!MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || targetInteractableObj == null || GameController.Instance.player == null)
		{
			return;
		}
		TpButtonEntry value;
		if (tp_interactable_lock_active && tp_interactable_lock_target_obj != null && tp_interactable_lock_target_obj != targetInteractableObj && tp_interact_buttons.TryGetValue(tp_interactable_lock_target_obj.GetInstanceID(), out value) && value != null)
		{
			ApplyCanvasGroupAlpha(value.canvasGroup, third_person_button_alpha_normal);
		}
		ClearThirdPersonCombatLockMode(true);
		CreatureBrain component = GameController.Instance.player.GetComponent<CreatureBrain>();
		if (component != null)
		{
			component.ClearAllTargets();
		}
		tp_interactable_lock_active = true;
		tp_interactable_lock_target_obj = targetInteractableObj;
		tp_interactable_lock_phase = ThirdPersonLockPhase.Phase1;
		tp_highlighted_interactable = tp_interactable_lock_target_obj;
		tp_interactable_lock_phase1_end_time = Time.time + Mathf.Max(third_person_interactable_lock_duration, 0.01f);
		tp_proximity_highlight_active = tp_interactable_lock_target_obj != null;
		InvalidateThirdPersonCandidateRefreshCache();
		TpButtonEntry tpButtonEntry = EnsureInteractButtonForTarget(targetInteractableObj);
		if (tpButtonEntry != null && tpButtonEntry.instance != null)
		{
			ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, third_person_button_alpha_locked_on);
		}
		CreatureBrainLocalPlayer component2 = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
		if (tp_interactable_lock_target_obj.GetComponent<Interactable>() != null)
		{
			component2.PursueInteractable(tp_interactable_lock_target_obj);
		}
		else
		{
			component2.PursueCollectible(tp_interactable_lock_target_obj);
		}
	}

	private void EndThirdPersonInteractableLockMode()
	{
		if (!tp_interactable_lock_active)
		{
			return;
		}
		GameObject gameObject = tp_interactable_lock_target_obj;
		tp_interactable_lock_active = false;
		tp_interactable_lock_phase = ThirdPersonLockPhase.None;
		tp_interactable_lock_phase1_end_time = 0f;
		tp_interactable_lock_target_obj = null;
		TpButtonEntry value;
		if (gameObject != null && tp_interact_buttons.TryGetValue(gameObject.GetInstanceID(), out value) && value != null)
		{
			ApplyCanvasGroupAlpha(value.canvasGroup, third_person_button_alpha_normal);
		}
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private void UpdateThirdPersonInteractableLockMode()
	{
		if (tp_interactable_lock_active)
		{
			if (tp_interactable_lock_target_obj == null)
			{
				EndThirdPersonInteractableLockMode();
				return;
			}
			if (tp_interactable_lock_phase == ThirdPersonLockPhase.Phase1 && Time.time >= tp_interactable_lock_phase1_end_time)
			{
				tp_interactable_lock_phase = ThirdPersonLockPhase.Phase2;
				tp_interactable_lock_phase1_end_time = 0f;
			}
			tp_highlighted_interactable = tp_interactable_lock_target_obj;
			tp_proximity_highlight_active = true;
		}
	}

	private void BeginThirdPersonCombatLockMode(GameObject targetCombatantObj)
	{
		if (!MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || targetCombatantObj == null || GameController.Instance.player == null)
		{
			return;
		}
		TpButtonEntry value;
		if (tp_attack_lock_active && tp_attack_locked_target_obj != null && tp_attack_locked_target_obj != targetCombatantObj && tp_attack_buttons.TryGetValue(tp_attack_locked_target_id, out value) && value != null)
		{
			ApplyCanvasGroupAlpha(value.canvasGroup, third_person_button_alpha_normal);
		}
		tp_attack_locked_target_obj = targetCombatantObj;
		tp_attack_lock_active = true;
		tp_attack_locked_target_id = targetCombatantObj.GetInstanceID();
		tp_attack_lock_phase = ThirdPersonLockPhase.Phase1;
		tp_attack_lock_phase1_end_time = Time.time + Mathf.Max(third_person_attack_lock_duration, 0.01f);
		InvalidateThirdPersonCandidateRefreshCache();
		TpButtonEntry tpButtonEntry = EnsureAttackButtonForTarget(targetCombatantObj);
		if (tpButtonEntry != null && tpButtonEntry.instance != null)
		{
			ApplyAttackPrompt(tpButtonEntry, targetCombatantObj);
			ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, third_person_button_alpha_locked_on);
		}
		CreatureBrainLocalPlayer component = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
		if (component != null)
		{
			component.SelectTarget(targetCombatantObj);
		}
	}

	private void ClearThirdPersonCombatLockMode(bool destroyAllButtons)
	{
		if (tp_attack_lock_active)
		{
			int num = tp_attack_locked_target_id;
			tp_attack_locked_target_obj = null;
			tp_attack_lock_active = false;
			tp_attack_locked_target_id = 0;
			tp_attack_lock_phase1_end_time = 0f;
			tp_attack_lock_phase = ThirdPersonLockPhase.None;
			if (num != 0)
			{
				DestroyButtonById(tp_attack_buttons, num);
			}
		}
		if (destroyAllButtons)
		{
			ResetAttackUI();
		}
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private void UpdateThirdPersonCombatLockMode()
	{
		if (tp_attack_lock_active)
		{
			if (tp_attack_locked_target_obj == null)
			{
				ClearThirdPersonCombatLockMode(false);
			}
			else if (tp_attack_lock_phase == ThirdPersonLockPhase.Phase1 && Time.time >= tp_attack_lock_phase1_end_time)
			{
				tp_attack_lock_phase1_end_time = 0f;
				tp_attack_lock_phase = ThirdPersonLockPhase.Phase2;
			}
		}
	}

	private void CancelThirdPersonInteractableLockByMovementInput()
	{
		if (GameController.Instance.player != null)
		{
			CreatureBrainLocalPlayer component = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
			if (component != null)
			{
				component.StopEverything();
			}
		}
		EndThirdPersonInteractableLockMode();
	}

	private void CancelThirdPersonCombatLockByMovementInput()
	{
		if (GameController.Instance.player != null)
		{
			CreatureBrain component = GameController.Instance.player.GetComponent<CreatureBrain>();
			if (component != null)
			{
				component.ClearAllTargets();
			}
			CreatureBrainLocalPlayer component2 = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
			if (component2 != null)
			{
				component2.StopEverything();
			}
		}
		ClearThirdPersonCombatLockMode(false);
	}

	private bool UpdateThirdPersonTargetSelectMode(bool refreshCandidates)
	{
		TpTargetSelectMode desiredTargetSelectMode = GetDesiredTargetSelectMode();
		if (desiredTargetSelectMode != TpTargetSelectMode.None && MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed && CameraAnglesControl.Instance != null && CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person && GameController.Instance.player != null)
		{
			if (!tp_target_select_active || tp_target_select_mode != desiredTargetSelectMode)
			{
				BeginThirdPersonTargetSelectMode(desiredTargetSelectMode);
				refreshCandidates = true;
			}
			UpdateThirdPersonTargetSelectButtonsUI(refreshCandidates);
			return true;
		}
		if (tp_target_select_active)
		{
			EndThirdPersonTargetSelectMode();
		}
		return false;
	}

	private TpTargetSelectMode GetDesiredTargetSelectMode()
	{
		if (_ctrl == null)
		{
			return TpTargetSelectMode.None;
		}
		if (_ctrl.casting_projectile_at_enemy)
		{
			return TpTargetSelectMode.CastProjectileAtEnemy;
		}
		if (_ctrl.casting_projectile_at_ally)
		{
			return TpTargetSelectMode.CastProjectileAtAlly;
		}
		return _ctrl.is_picking_companion_target ? TpTargetSelectMode.PickCompanionTarget : TpTargetSelectMode.None;
	}

	private void BeginThirdPersonTargetSelectMode(TpTargetSelectMode mode)
	{
		tp_target_select_active = true;
		tp_target_select_mode = mode;
		EndThirdPersonInteractableLockMode();
		ClearThirdPersonCombatLockMode(true);
		ClearHighlights();
		ResetInteractUI();
		ResetAttackUI();
		DestroyAllButtons(tp_target_select_buttons);
		tp_suppress_highlight_until_time = Mathf.Max(tp_suppress_highlight_until_time, Time.time + 0.01f);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private void EndThirdPersonTargetSelectMode()
	{
		tp_target_select_active = false;
		tp_target_select_mode = TpTargetSelectMode.None;
		tp_visible_target_select_candidates.Clear();
		tp_target_select_candidate_buffer.Clear();
		DestroyAllButtons(tp_target_select_buttons);
		tp_suppress_highlight_until_time = Mathf.Max(tp_suppress_highlight_until_time, Time.time + 0.01f);
		InvalidateThirdPersonCandidateRefreshCache();
	}

	private void HandleThirdPersonTargetSelectionClick(GameObject targetObj)
	{
		if (!tp_target_select_active || targetObj == null)
		{
			return;
		}
		if (tp_target_select_mode == TpTargetSelectMode.PickCompanionTarget || tp_target_select_mode == TpTargetSelectMode.CastProjectileAtEnemy)
		{
			if (!IsValidEnemyTarget(targetObj))
			{
				return;
			}
		}
		else if (tp_target_select_mode == TpTargetSelectMode.CastProjectileAtAlly && !IsValidAllyTarget(targetObj))
		{
			return;
		}
		DestroyAllButtons(tp_target_select_buttons);
		tp_visible_target_select_candidates.Clear();
		tp_target_select_candidate_buffer.Clear();
		if (tp_target_select_mode == TpTargetSelectMode.PickCompanionTarget)
		{
			ManuallySelectedTarget(targetObj, false, false, true);
			_ctrl.is_picking_companion_target = false;
		}
		else if (tp_target_select_mode == TpTargetSelectMode.CastProjectileAtAlly)
		{
			ManuallySelectedTarget(targetObj, false, true, false);
			_ctrl.casting_projectile_at_ally = false;
		}
		else if (tp_target_select_mode == TpTargetSelectMode.CastProjectileAtEnemy)
		{
			ManuallySelectedTarget(targetObj, true, false, false);
			_ctrl.casting_projectile_at_enemy = false;
		}
		EndThirdPersonTargetSelectMode();
	}

	private void ManuallySelectedTarget(GameObject chosenTarget, bool on_cast_projectile_at_enemies, bool on_cast_projectile_at_allies, bool on_pick_companion_target)
	{
		if (GameController.Instance.player != null)
		{
			if (chosenTarget == null)
			{
				return;
			}
			if (!on_cast_projectile_at_enemies && !on_cast_projectile_at_allies)
			{
				if (!on_pick_companion_target)
				{
					return;
				}
				ActiveCompanion currSelectedCompanion = CompanionController.Instance.GetCurrSelectedCompanion();
				if (currSelectedCompanion != null && currSelectedCompanion.obj != null)
				{
					currSelectedCompanion.obj.GetComponent<CreatureBrainCompanion>().ManuallySelectedTarget(chosenTarget);
				}
			}
			else if (on_cast_projectile_at_enemies && inventory_ctr.Instance.HasPendingThrowable())
			{
				inventory_ctr.Instance.PlayerThrowItemAtTarget(chosenTarget);
			}
			else
			{
				PerkControl.Instance.PlayerCastPerkAtTarget(PerkControl.Instance.about_to_cast_data, PerkControl.Instance.about_to_cast_lvl, chosenTarget, Vector3.zero);
				PerkControl.Instance.SpendMana(PerkControl.Instance.about_to_cast_data.GetManaCost(PerkControl.Instance.about_to_cast_lvl));
			}
		}
		ConstructionControl.Instance.DonePlacing(true, true);
	}

	private void UpdateThirdPersonTargetSelectButtonsUI(bool refreshCandidates)
	{
		if (!tp_target_select_active)
		{
			return;
		}
		if (!MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || CameraAnglesControl.Instance == null || CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person || GameController.Instance.player == null)
		{
			EndThirdPersonTargetSelectMode();
			return;
		}
		if (refreshCandidates)
		{
			RebuildVisibleThirdPersonTargetSelectCandidates();
		}
		if (tp_visible_target_select_candidates.Count == 0)
		{
			DestroyAllButtons(tp_target_select_buttons);
			return;
		}
		TpTargetSelectMode tpTargetSelectMode = tp_target_select_mode;
		for (int i = 0; i < tp_visible_target_select_candidates.Count; i++)
		{
			GameObject gameObject = tp_visible_target_select_candidates[i];
			if (gameObject == null)
			{
				continue;
			}
			TpButtonEntry tpButtonEntry = EnsureTargetSelectButtonForTarget(gameObject);
			if (tpButtonEntry != null && !(tpButtonEntry.instance == null))
			{
				ApplyCanvasGroupAlpha(tpButtonEntry.canvasGroup, third_person_button_alpha_normal);
				ApplyTargetSelectPrompt(tpButtonEntry, tpTargetSelectMode == TpTargetSelectMode.CastProjectileAtEnemy || tpTargetSelectMode == TpTargetSelectMode.PickCompanionTarget);
				SnapCombatantButton(tpButtonEntry, gameObject);
			}
		}
		PruneButtons(tp_target_select_buttons, tp_visible_target_select_candidates, tp_visible_target_select_candidates.Count, 0, tp_target_select_tmp_remove_ids);
	}

	private Vector3 GetCombatantAimPoint(GameObject obj, Combatant combatant)
	{
		if (obj == null || combatant == null)
		{
			return Vector3.zero;
		}
		if (combatant.mob_type == Combatant.TYPE_T.creature)
		{
			SharedCreature component = obj.GetComponent<SharedCreature>();
			if (component != null)
			{
				return component.TorsoPosition();
			}
		}
		return obj.transform.position + Vector3.up * 0.5f;
	}

	private bool IsValidEnemyTarget(GameObject obj)
	{
		if (obj == null)
		{
			return false;
		}
		Combatant component = obj.GetComponent<Combatant>();
		if (component == null || component.mob_type == Combatant.TYPE_T.mineral)
		{
			return false;
		}
		if (component.mob_type == Combatant.TYPE_T.creature)
		{
			SharedCreature component2 = obj.GetComponent<SharedCreature>();
			if (component2 != null)
			{
				int brain_type = (int)component2.brain_type;
				if (brain_type == 6 || brain_type == 10 || (brain_type == 7 && !component2.IsTargettingPlayerOrMyCompanions(true, true)))
				{
					return false;
				}
			}
		}
		return true;
	}

	private bool IsValidAllyTarget(GameObject obj)
	{
		if (obj == null)
		{
			return false;
		}
		Combatant component = obj.GetComponent<Combatant>();
		if (component == null || component.mob_type != Combatant.TYPE_T.creature)
		{
			return false;
		}
		SharedCreature component2 = obj.GetComponent<SharedCreature>();
		if (component2 == null)
		{
			return false;
		}
		int brain_type = (int)component2.brain_type;
		if (brain_type == 6 || brain_type == 10)
		{
			return true;
		}
		return brain_type == 7 && !component2.IsTargettingPlayerOrMyCompanions(true, true);
	}

	private bool ShouldProcessThirdPersonHighlight()
	{
		return MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed && !(Time.time < tp_suppress_highlight_until_time) && CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person && !(GameController.Instance.player == null) && GamepadInput.Instance.ShouldProcessThirdPersonInput() && !GameController.Instance.pause;
	}

	private GameObject ResolveRedirectIfNeeded(GameObject raw)
	{
		if (raw == null)
		{
			return null;
		}
		Interactable component = raw.GetComponent<Interactable>();
		if (component != null && component.redirect_to != null)
		{
			return component.redirect_to;
		}
		return raw;
	}

	private Vector3 GetThirdPersonPlayerForwardFlatNormalized()
	{
		Vector3 forward = Vector3.forward;
		if (GameController.Instance.player != null)
		{
			forward = GameController.Instance.player.transform.forward;
			forward.y = 0f;
		}
		if (forward.sqrMagnitude < 1E-06f && CameraAnglesControl.Instance.mainCamera != null)
		{
			forward = CameraAnglesControl.Instance.mainCamera.transform.forward;
			forward.y = 0f;
		}
		if (forward.sqrMagnitude < 1E-06f)
		{
			forward = Vector3.forward;
		}
		return forward.normalized;
	}

	private bool AcceptAny(GameObject obj)
	{
		return obj != null;
	}

	private bool AcceptAttackCandidate(GameObject obj)
	{
		if (obj == null)
		{
			return false;
		}
		Combatant component = obj.GetComponent<Combatant>();
		if (component == null)
		{
			return false;
		}
		return !MobControl.Instance.InvalidTarget(component, true, true, false, false);
	}

	private bool PlayerIsHoldingRangedWeapon()
	{
		if (GameController.Instance.player == null || inventory_ctr.Instance == null)
		{
			return false;
		}
		SharedCreature component = GameController.Instance.player.GetComponent<SharedCreature>();
		if (component == null)
		{
			return false;
		}
		return inventory_ctr.Instance.IsRangedWeaponItem(component.hand_);
	}

	private bool ShouldRefreshThirdPersonCandidateSets()
	{
		if (tp_force_candidate_refresh)
		{
			return true;
		}
		if (GameController.Instance == null || GameController.Instance.player == null)
		{
			return false;
		}
		Vector3 position = GameController.Instance.player.transform.position;
		Vector3 thirdPersonPlayerForwardFlatNormalized = GetThirdPersonPlayerForwardFlatNormalized();
		int num = ((ChunkControl.Instance != null && ChunkControl.Instance.active_interactibles != null) ? ChunkControl.Instance.active_interactibles.Count : 0);
		int num2 = ((MobControl.Instance != null && MobControl.Instance.active_combatants != null) ? MobControl.Instance.active_combatants.Count : 0);
		bool flag = PlayerIsHoldingRangedWeapon();
		int num3 = ((tp_interactable_lock_active && tp_interactable_lock_target_obj != null) ? tp_interactable_lock_target_obj.GetInstanceID() : 0);
		int num4 = ((tp_attack_lock_active && tp_attack_locked_target_obj != null) ? tp_attack_locked_target_id : 0);
		TpTargetSelectMode tpTargetSelectMode = (tp_target_select_active ? tp_target_select_mode : TpTargetSelectMode.None);
		if (tp_has_candidate_refresh_snapshot && num == tp_last_candidate_refresh_interactable_count && num2 == tp_last_candidate_refresh_combatant_count && tp_last_candidate_refresh_ranged_weapon == flag && num3 == tp_last_candidate_refresh_interact_lock_id && num4 == tp_last_candidate_refresh_attack_lock_id && tpTargetSelectMode == tp_last_candidate_refresh_target_select_mode && (position - tp_last_candidate_refresh_player_pos).sqrMagnitude < 0.04f && Vector3.Dot(thirdPersonPlayerForwardFlatNormalized, tp_last_candidate_refresh_player_fwd) > 0.99f)
		{
			return Time.time >= tp_next_candidate_refresh_time;
		}
		return true;
	}

	private void CommitThirdPersonCandidateRefreshSnapshot()
	{
		tp_force_candidate_refresh = false;
		if (GameController.Instance == null || GameController.Instance.player == null)
		{
			tp_has_candidate_refresh_snapshot = false;
			return;
		}
		tp_has_candidate_refresh_snapshot = true;
		tp_next_candidate_refresh_time = Time.time + 0.05f;
		tp_last_candidate_refresh_player_pos = GameController.Instance.player.transform.position;
		tp_last_candidate_refresh_player_fwd = GetThirdPersonPlayerForwardFlatNormalized();
		int num = ((ChunkControl.Instance != null && ChunkControl.Instance.active_interactibles != null) ? ChunkControl.Instance.active_interactibles.Count : 0);
		int num2 = ((MobControl.Instance != null && MobControl.Instance.active_combatants != null) ? MobControl.Instance.active_combatants.Count : 0);
		tp_last_candidate_refresh_interactable_count = num;
		tp_last_candidate_refresh_combatant_count = num2;
		tp_last_candidate_refresh_ranged_weapon = PlayerIsHoldingRangedWeapon();
		int num3 = ((tp_interactable_lock_active && tp_interactable_lock_target_obj != null) ? tp_interactable_lock_target_obj.GetInstanceID() : 0);
		int num4 = ((tp_attack_lock_active && tp_attack_locked_target_obj != null) ? tp_attack_locked_target_id : 0);
		TpTargetSelectMode tpTargetSelectMode = (tp_target_select_active ? tp_target_select_mode : TpTargetSelectMode.None);
		tp_last_candidate_refresh_interact_lock_id = num3;
		tp_last_candidate_refresh_attack_lock_id = num4;
		tp_last_candidate_refresh_target_select_mode = tpTargetSelectMode;
	}

	private bool ShouldRefreshThirdPersonRangedFanCandidates()
	{
		if (tp_force_ranged_fan_candidate_refresh)
		{
			return true;
		}
		if (GameController.Instance == null || GameController.Instance.player == null || MobControl.Instance == null)
		{
			return false;
		}
		if (tp_has_ranged_fan_candidate_snapshot && (GameController.Instance.player.transform.position - tp_last_ranged_fan_candidate_player_pos).sqrMagnitude < 0.04f && Vector3.Dot(GetThirdPersonPlayerForwardFlatNormalized(), tp_last_ranged_fan_candidate_player_fwd) > 0.99f && MobControl.Instance.active_combatants.Count == tp_last_ranged_fan_candidate_combatant_count)
		{
			return Time.time >= tp_next_ranged_fan_candidate_refresh_time;
		}
		return true;
	}

	private void CommitThirdPersonRangedFanCandidateSnapshot()
	{
		tp_force_ranged_fan_candidate_refresh = false;
		if (GameController.Instance == null || GameController.Instance.player == null || MobControl.Instance == null)
		{
			tp_has_ranged_fan_candidate_snapshot = false;
			return;
		}
		tp_has_ranged_fan_candidate_snapshot = true;
		tp_next_ranged_fan_candidate_refresh_time = Time.time + 0.2f;
		tp_last_ranged_fan_candidate_player_pos = GameController.Instance.player.transform.position;
		tp_last_ranged_fan_candidate_player_fwd = GetThirdPersonPlayerForwardFlatNormalized();
		tp_last_ranged_fan_candidate_combatant_count = MobControl.Instance.active_combatants.Count;
	}

	private static long MakeThirdPersonSpatialChunkKey(int chunkX, int chunkZ)
	{
		return ((long)chunkX << 32) | (uint)chunkZ;
	}

	private static void ClearThirdPersonSpatialIndex(Dictionary<long, List<GameObject>> index)
	{
		foreach (KeyValuePair<long, List<GameObject>> item in index)
		{
			if (item.Value != null)
			{
				item.Value.Clear();
			}
		}
	}

	private static void AddToThirdPersonSpatialIndex(Dictionary<long, List<GameObject>> index, GameObject obj)
	{
		if (!(obj == null))
		{
			long key = MakeThirdPersonSpatialChunkKey(Mathf.FloorToInt(obj.transform.position.x / 10f), Mathf.FloorToInt(obj.transform.position.z / 10f));
			List<GameObject> value;
			if (!index.TryGetValue(key, out value))
			{
				value = new List<GameObject>(8);
				index[key] = value;
			}
			value.Add(obj);
		}
	}

	private void RebuildThirdPersonSpatialIndex()
	{
		ClearThirdPersonSpatialIndex(tp_interactable_spatial_index);
		ClearThirdPersonSpatialIndex(tp_combatant_spatial_index);
		if (ChunkControl.Instance != null && ChunkControl.Instance.active_interactibles != null)
		{
			foreach (KeyValuePair<string, GameObject> active_interactible in ChunkControl.Instance.active_interactibles)
			{
				AddToThirdPersonSpatialIndex(tp_interactable_spatial_index, active_interactible.Value);
			}
		}
		if (MobControl.Instance != null && MobControl.Instance.active_combatants != null)
		{
			foreach (KeyValuePair<string, GameObject> active_combatant in MobControl.Instance.active_combatants)
			{
				AddToThirdPersonSpatialIndex(tp_combatant_spatial_index, active_combatant.Value);
			}
		}
		tp_force_spatial_index_refresh = false;
		tp_next_spatial_index_refresh_time = Time.time + 0.5f;
		int num = ((ChunkControl.Instance != null && ChunkControl.Instance.active_interactibles != null) ? ChunkControl.Instance.active_interactibles.Count : 0);
		int num2 = ((MobControl.Instance != null && MobControl.Instance.active_combatants != null) ? MobControl.Instance.active_combatants.Count : 0);
		tp_last_spatial_index_interactable_count = num;
		tp_last_spatial_index_combatant_count = num2;
	}

	private void EnsureThirdPersonSpatialIndex()
	{
		int num = ((ChunkControl.Instance != null && ChunkControl.Instance.active_interactibles != null) ? ChunkControl.Instance.active_interactibles.Count : 0);
		int num2 = ((MobControl.Instance != null && MobControl.Instance.active_combatants != null) ? MobControl.Instance.active_combatants.Count : 0);
		if (tp_force_spatial_index_refresh || num != tp_last_spatial_index_interactable_count || num2 != tp_last_spatial_index_combatant_count || !(Time.time < tp_next_spatial_index_refresh_time))
		{
			RebuildThirdPersonSpatialIndex();
		}
	}

	private void CollectThirdPersonSpatialCandidates(List<GameObject> dest, Dictionary<long, List<GameObject>> index, Vector3 playerPos, float radius)
	{
		dest.Clear();
		int num = Mathf.FloorToInt(playerPos.x / 10f);
		int num2 = Mathf.FloorToInt(playerPos.z / 10f);
		radius = Mathf.Max(radius, 0.1f);
		int num3 = Mathf.Max(1, Mathf.CeilToInt(radius / 10f) + 1);
		for (int i = -num3; i <= num3; i++)
		{
			for (int j = -num3; j <= num3; j++)
			{
				List<GameObject> value;
				if (index.TryGetValue(MakeThirdPersonSpatialChunkKey(num + j, num2 + i), out value) && value != null)
				{
					for (int k = 0; k < value.Count; k++)
					{
						dest.Add(value[k]);
					}
				}
			}
		}
	}

	private static int CompareTpCandidate(TpCandidate a, TpCandidate b)
	{
		int num = b.score.CompareTo(a.score);
		if (num == 0)
		{
			num = b.dot.CompareTo(a.dot);
		}
		if (num == 0)
		{
			num = a.dist.CompareTo(b.dist);
		}
		if (num == 0)
		{
			num = a.id.CompareTo(b.id);
		}
		return num;
	}

	private static void InsertTpCandidateSortedCapped(List<TpCandidate> buffer, TpCandidate candidate, int maxCount)
	{
		if (maxCount <= 0)
		{
			return;
		}
		int index = buffer.Count;
		for (int i = 0; i < buffer.Count; i++)
		{
			if (CompareTpCandidate(candidate, buffer[i]) < 0)
			{
				index = i;
				break;
			}
		}
		if (index < maxCount)
		{
			buffer.Insert(index, candidate);
			if (buffer.Count > maxCount)
			{
				buffer.RemoveAt(buffer.Count - 1);
			}
		}
	}

	private static int CompareTpTargetSelectCandidate(TpTargetSelectCandidate a, TpTargetSelectCandidate b)
	{
		int num = a.distSqr.CompareTo(b.distSqr);
		if (num == 0)
		{
			num = a.id.CompareTo(b.id);
		}
		return num;
	}

	private static void InsertTpTargetSelectCandidateSortedCapped(List<TpTargetSelectCandidate> buffer, TpTargetSelectCandidate candidate, int maxCount)
	{
		if (maxCount <= 0)
		{
			return;
		}
		int index = buffer.Count;
		for (int i = 0; i < buffer.Count; i++)
		{
			if (CompareTpTargetSelectCandidate(candidate, buffer[i]) < 0)
			{
				index = i;
				break;
			}
		}
		if (index < maxCount)
		{
			buffer.Insert(index, candidate);
			if (buffer.Count > maxCount)
			{
				buffer.RemoveAt(buffer.Count - 1);
			}
		}
	}

	private void RebuildTopCandidates(List<GameObject> topList, IEnumerable<GameObject> source, Func<GameObject, GameObject> resolve, Func<GameObject, bool> accept, Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius, int maxCount, List<TpCandidate> buffer, HashSet<int> seenIds)
	{
		topList.Clear();
		buffer.Clear();
		seenIds.Clear();
		foreach (GameObject item in source)
		{
			GameObject gameObject = item;
			if (gameObject == null)
			{
				continue;
			}
			if (resolve != null)
			{
				gameObject = resolve(gameObject);
			}
			if (gameObject == null || (accept != null && !accept(gameObject)))
			{
				continue;
			}
			int instanceID = gameObject.GetInstanceID();
			if (!seenIds.Add(instanceID))
			{
				continue;
			}
			Vector3 position = gameObject.transform.position;
			float num = position.x - playerPos.x;
			float num2 = position.z - playerPos.z;
			float num3 = num2 * num2 + num * num;
			if (num3 <= radius * radius)
			{
				float num4 = Mathf.Sqrt(num3);
				Vector3 rhs = playerForwardFlatNorm;
				if (num4 > 0.0001f)
				{
					rhs = new Vector3(num / num4, 0f, num2 / num4);
				}
				float num5 = Vector3.Dot(playerForwardFlatNorm, rhs);
				TpCandidate candidate = default(TpCandidate);
				candidate.obj = gameObject;
				candidate.dot = num5;
				candidate.dist = num4;
				candidate.score = (1f - Mathf.Clamp01(num4 / radius)) * 0.5f + num5 * 2f;
				candidate.id = instanceID;
				InsertTpCandidateSortedCapped(buffer, candidate, maxCount);
			}
		}
		for (int i = 0; i < buffer.Count && i < maxCount; i++)
		{
			topList.Add(buffer[i].obj);
		}
	}

	private void RebuildTopThirdPersonCandidates(Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius, int maxCount)
	{
		EnsureThirdPersonSpatialIndex();
		CollectThirdPersonSpatialCandidates(tp_nearby_interactable_source_buffer, tp_interactable_spatial_index, playerPos, radius);
		RebuildTopCandidates(tp_top_interact_candidates, tp_nearby_interactable_source_buffer, ResolveRedirectIfNeeded, AcceptAny, playerPos, playerForwardFlatNorm, radius, maxCount, tp_interact_candidate_buffer, tp_interact_candidate_seen_ids);
	}

	private void RebuildTopThirdPersonAttackCandidates(Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius, int maxCount)
	{
		EnsureThirdPersonSpatialIndex();
		CollectThirdPersonSpatialCandidates(tp_nearby_attack_source_buffer, tp_combatant_spatial_index, playerPos, radius);
		RebuildTopCandidates(tp_top_attack_candidates, tp_nearby_attack_source_buffer, null, AcceptAttackCandidate, playerPos, playerForwardFlatNorm, radius, maxCount, tp_attack_candidate_buffer, tp_attack_candidate_seen_ids);
	}

	private void RebuildVisibleThirdPersonRangedFanAttackCandidates()
	{
		tp_visible_ranged_fan_attack_candidates.Clear();
		if (GameController.Instance.player == null)
		{
			return;
		}
		Camera main = Camera.main;
		Vector3 position = GameController.Instance.player.transform.position;
		Vector3 thirdPersonPlayerForwardFlatNormalized = GetThirdPersonPlayerForwardFlatNormalized();
		float num = Mathf.Cos(Mathf.Clamp(third_person_ranged_extra_attack_fan_half_angle_degrees, 0f, 180f) * Mathf.Deg2Rad);
		float num2 = Mathf.Max(third_person_ranged_extra_attack_max_distance, 0.1f);
		EnsureThirdPersonSpatialIndex();
		CollectThirdPersonSpatialCandidates(tp_nearby_attack_source_buffer, tp_combatant_spatial_index, position, num2);
		tp_ranged_fan_attack_candidate_buffer.Clear();
		tp_ranged_fan_attack_seen_ids.Clear();
		for (int i = 0; i < tp_nearby_attack_source_buffer.Count; i++)
		{
			GameObject gameObject = tp_nearby_attack_source_buffer[i];
			if (gameObject == null || gameObject == GameController.Instance.player || !AcceptAttackCandidate(gameObject))
			{
				continue;
			}
			int instanceID = gameObject.GetInstanceID();
			if (!tp_ranged_fan_attack_seen_ids.Add(instanceID))
			{
				continue;
			}
			bool flag = false;
			for (int j = 0; j < tp_visible_attack_candidates.Count; j++)
			{
				if (tp_visible_attack_candidates[j] == gameObject)
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				continue;
			}
			Combatant component = gameObject.GetComponent<Combatant>();
			if (component == null)
			{
				continue;
			}
			Vector3 combatantAimPoint = GetCombatantAimPoint(gameObject, component);
			if (main != null && main.WorldToViewportPoint(combatantAimPoint).z <= 0f)
			{
				continue;
			}
			Vector3 position2 = gameObject.transform.position;
			float num3 = position2.x - position.x;
			float num4 = position2.z - position.z;
			float num5 = num4 * num4 + num3 * num3;
			if (num5 <= num2 * num2)
			{
				float num6 = Mathf.Sqrt(num5);
				Vector3 rhs = thirdPersonPlayerForwardFlatNormalized;
				if (num6 > 0.0001f)
				{
					rhs = new Vector3(num3 / num6, 0f, num4 / num6);
				}
				float num7 = Vector3.Dot(thirdPersonPlayerForwardFlatNormalized, rhs);
				if (num7 >= num)
				{
					TpCandidate candidate = default(TpCandidate);
					candidate.obj = gameObject;
					candidate.dot = num7;
					candidate.dist = num6;
					candidate.score = num7;
					candidate.id = instanceID;
					InsertTpCandidateSortedCapped(tp_ranged_fan_attack_candidate_buffer, candidate, 8);
				}
			}
		}
		for (int k = 0; k < tp_ranged_fan_attack_candidate_buffer.Count; k++)
		{
			tp_visible_ranged_fan_attack_candidates.Add(tp_ranged_fan_attack_candidate_buffer[k].obj);
		}
	}

	private void RebuildVisibleThirdPersonTargetSelectCandidates()
	{
		tp_visible_target_select_candidates.Clear();
		if (GameController.Instance.player == null || MobControl.Instance == null)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		Vector3 position = GameController.Instance.player.transform.position;
		int maxCount = Mathf.Max(third_person_target_selection_max_buttons, 1);
		tp_target_select_candidate_buffer.Clear();
		foreach (KeyValuePair<string, GameObject> active_combatant in MobControl.Instance.active_combatants)
		{
			GameObject value = active_combatant.Value;
			if (value == null || value == GameController.Instance.player)
			{
				continue;
			}
			Combatant component = value.GetComponent<Combatant>();
			if (component == null)
			{
				continue;
			}
			bool flag;
			if (tp_target_select_mode == TpTargetSelectMode.PickCompanionTarget || tp_target_select_mode == TpTargetSelectMode.CastProjectileAtEnemy)
			{
				flag = IsValidEnemyTarget(value);
			}
			else
			{
				if (tp_target_select_mode != TpTargetSelectMode.CastProjectileAtAlly)
				{
					continue;
				}
				flag = IsValidAllyTarget(value);
			}
			if (flag && !(main.WorldToViewportPoint(GetCombatantAimPoint(value, component)).z <= 0f))
			{
				Vector3 position2 = value.transform.position;
				float num = position2.x - position.x;
				float num2 = position2.z - position.z;
				TpTargetSelectCandidate candidate = default(TpTargetSelectCandidate);
				candidate.obj = value;
				candidate.distSqr = num2 * num2 + num * num;
				candidate.id = value.GetInstanceID();
				InsertTpTargetSelectCandidateSortedCapped(tp_target_select_candidate_buffer, candidate, maxCount);
			}
		}
		for (int i = 0; i < tp_target_select_candidate_buffer.Count; i++)
		{
			tp_visible_target_select_candidates.Add(tp_target_select_candidate_buffer[i].obj);
		}
	}

	private void ClearThirdPersonHighlightState()
	{
		ClearHighlights();
		ResetInteractUI();
	}

	private float ComputeCandidateScore(GameObject obj, Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius)
	{
		if (obj == null)
		{
			return float.NegativeInfinity;
		}
		Vector3 position = obj.transform.position;
		float num = position.x - playerPos.x;
		float num2 = position.z - playerPos.z;
		float num3 = Mathf.Sqrt(num2 * num2 + num * num);
		radius = Mathf.Max(radius, 0.1f);
		Vector3 rhs = playerForwardFlatNorm;
		if (num3 > 0.0001f)
		{
			rhs = new Vector3(num / num3, 0f, num2 / num3);
		}
		return (1f - Mathf.Clamp01(num3 / radius)) * 0.5f + Vector3.Dot(playerForwardFlatNorm, rhs) * 2f;
	}

	private void RebuildThirdPersonVisibleCandidates()
	{
		tp_visible_interact_candidates.Clear();
		tp_visible_attack_candidates.Clear();
		if (!MovementInteractionControl.Instance.ThirdPersonOverheadsAllowed || CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person || GameController.Instance.player == null)
		{
			return;
		}
		Vector3 position = GameController.Instance.player.transform.position;
		Vector3 thirdPersonPlayerForwardFlatNormalized = GetThirdPersonPlayerForwardFlatNormalized();
		if (tp_interactable_lock_active && tp_interactable_lock_target_obj != null)
		{
			tp_visible_interact_candidates.Add(tp_interactable_lock_target_obj);
			int num = 2;
			for (int i = 0; num > 0 && i < tp_top_interact_candidates.Count; i++)
			{
				GameObject gameObject = tp_top_interact_candidates[i];
				if (!(gameObject == null) && !(gameObject == tp_interactable_lock_target_obj))
				{
					tp_visible_interact_candidates.Add(gameObject);
					num--;
				}
			}
			tp_highlighted_interactable = tp_interactable_lock_target_obj;
			tp_proximity_highlight_active = true;
			return;
		}
		int num2 = 3;
		if (tp_attack_lock_active && tp_attack_locked_target_obj != null)
		{
			tp_visible_attack_candidates.Add(tp_attack_locked_target_obj);
			num2 = 2;
		}
		tp_unified_candidate_buffer.Clear();
		for (int j = 0; j < tp_top_interact_candidates.Count; j++)
		{
			GameObject gameObject2 = tp_top_interact_candidates[j];
			if (!(gameObject2 == null))
			{
				TpUnifiedCandidate item = default(TpUnifiedCandidate);
				item.obj = gameObject2;
				item.isAttack = false;
				item.score = ComputeCandidateScore(gameObject2, position, thirdPersonPlayerForwardFlatNormalized, third_person_interactable_highlight_radius);
				item.id = gameObject2.GetInstanceID();
				tp_unified_candidate_buffer.Add(item);
			}
		}
		for (int k = 0; k < tp_top_attack_candidates.Count; k++)
		{
			GameObject gameObject3 = tp_top_attack_candidates[k];
			if (!(gameObject3 == null) && !(tp_attack_lock_active && tp_attack_locked_target_obj != null && gameObject3 == tp_attack_locked_target_obj))
			{
				TpUnifiedCandidate item2 = default(TpUnifiedCandidate);
				item2.obj = gameObject3;
				item2.isAttack = true;
				item2.score = ComputeCandidateScore(gameObject3, position, thirdPersonPlayerForwardFlatNormalized, third_person_attack_highlight_radius);
				item2.id = gameObject3.GetInstanceID();
				tp_unified_candidate_buffer.Add(item2);
			}
		}
		tp_unified_candidate_buffer.Sort(delegate(TpUnifiedCandidate a, TpUnifiedCandidate b)
		{
			int num3 = b.score.CompareTo(a.score);
			if (num3 == 0)
			{
				num3 = a.isAttack.CompareTo(b.isAttack);
			}
			if (num3 == 0)
			{
				num3 = a.id.CompareTo(b.id);
			}
			return num3;
		});
		for (int l = 0; num2 > 0 && l < tp_unified_candidate_buffer.Count; l++)
		{
			TpUnifiedCandidate tpUnifiedCandidate = tp_unified_candidate_buffer[l];
			if (!(tpUnifiedCandidate.obj == null) && !tp_visible_interact_candidates.Exists((GameObject x) => x == tpUnifiedCandidate.obj) && !tp_visible_attack_candidates.Exists((GameObject x) => x == tpUnifiedCandidate.obj))
			{
				(tpUnifiedCandidate.isAttack ? tp_visible_attack_candidates : tp_visible_interact_candidates).Add(tpUnifiedCandidate.obj);
				num2--;
			}
		}
		if (tp_visible_interact_candidates.Count > 0 && tp_visible_interact_candidates[0] != null)
		{
			tp_highlighted_interactable = tp_visible_interact_candidates[0];
			tp_proximity_highlight_active = true;
		}
		else
		{
			tp_highlighted_interactable = null;
			tp_proximity_highlight_active = false;
		}
	}

	private void UpdateThirdPersonProximityHighlight()
	{
		if (!ShouldProcessThirdPersonHighlight())
		{
			return;
		}
		CreatureBrainLocalPlayer component = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
		if (component != null && component.interaction_target != null && !tp_interactable_lock_active)
		{
			ClearThirdPersonHighlightState();
			return;
		}
		RebuildTopThirdPersonCandidates(GameController.Instance.player.transform.position, GetThirdPersonPlayerForwardFlatNormalized(), third_person_interactable_highlight_radius, 3);
	}

	private void UpdateThirdPersonAttackProximityHighlight()
	{
		if (tp_interactable_lock_active)
		{
			tp_top_attack_candidates.Clear();
		}
		else
		{
			if (!ShouldProcessThirdPersonHighlight())
			{
				return;
			}
			CreatureBrainLocalPlayer component = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
			if (component != null && component.interaction_target != null)
			{
				tp_top_attack_candidates.Clear();
				DestroyAllButtons(tp_attack_buttons);
				return;
			}
			RebuildTopThirdPersonAttackCandidates(GameController.Instance.player.transform.position, GetThirdPersonPlayerForwardFlatNormalized(), third_person_attack_highlight_radius, 3);
		}
	}
}
