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

	private float third_person_interactable_highlight_radius;

	private float third_person_interactable_lock_duration;

	private const int TP_TOTAL_BUTTONS = 3;

	private readonly List<GameObject> tp_top_interact_candidates;

	private readonly Dictionary<int, TpButtonEntry> tp_interact_buttons;

	private readonly List<int> tp_interact_tmp_remove_ids;

	private readonly List<TpCandidate> tp_interact_candidate_buffer;

	private readonly HashSet<int> tp_interact_candidate_seen_ids;

	private readonly List<GameObject> tp_visible_interact_candidates;

	private bool tp_interactable_lock_active;

	private GameObject tp_highlighted_interactable;

	private float tp_interactable_lock_phase1_end_time;

	private GameObject tp_interactable_lock_target_obj;

	private ThirdPersonLockPhase tp_interactable_lock_phase;

	private bool tp_proximity_highlight_active;

	private float third_person_attack_highlight_radius;

	private float third_person_attack_lock_duration;

	private float third_person_ranged_extra_attack_fan_half_angle_degrees;

	private float third_person_ranged_extra_attack_max_distance;

	private const int TP_RANGED_FAN_MAX_BUTTONS = 8;

	private readonly List<GameObject> tp_top_attack_candidates;

	private readonly Dictionary<int, TpButtonEntry> tp_attack_buttons;

	private readonly List<int> tp_attack_tmp_remove_ids;

	private readonly List<TpCandidate> tp_attack_candidate_buffer;

	private readonly HashSet<int> tp_attack_candidate_seen_ids;

	private readonly List<GameObject> tp_visible_attack_candidates;

	private readonly Dictionary<int, TpButtonEntry> tp_ranged_fan_attack_buttons;

	private readonly List<int> tp_ranged_fan_attack_tmp_remove_ids;

	private readonly List<TpCandidate> tp_ranged_fan_attack_candidate_buffer;

	private readonly HashSet<int> tp_ranged_fan_attack_seen_ids;

	private readonly List<GameObject> tp_visible_ranged_fan_attack_candidates;

	private bool tp_attack_lock_active;

	private GameObject tp_attack_locked_target_obj;

	private int tp_attack_locked_target_id;

	private float tp_attack_lock_phase1_end_time;

	private ThirdPersonLockPhase tp_attack_lock_phase;

	private float third_person_button_alpha_locked_on;

	private float third_person_button_alpha_normal;

	private float tp_suppress_highlight_until_time;

	private readonly List<TpUnifiedCandidate> tp_unified_candidate_buffer;

	private const float TP_CANDIDATE_REFRESH_INTERVAL = 0.05f;

	private const float TP_CANDIDATE_REFRESH_MOVE_THRESHOLD_SQR = 0.04f;

	private const float TP_CANDIDATE_REFRESH_FWD_DOT_THRESHOLD = 0.99f;

	private const float TP_SPATIAL_INDEX_REFRESH_INTERVAL = 0.5f;

	private const float TP_RANGED_FAN_CANDIDATE_REFRESH_INTERVAL = 0.2f;

	private const float TP_RANGED_FAN_CANDIDATE_REFRESH_MOVE_THRESHOLD_SQR = 0.04f;

	private const float TP_RANGED_FAN_CANDIDATE_REFRESH_FWD_DOT_THRESHOLD = 0.99f;

	private bool tp_force_candidate_refresh;

	private bool tp_has_candidate_refresh_snapshot;

	private float tp_next_candidate_refresh_time;

	private Vector3 tp_last_candidate_refresh_player_pos;

	private Vector3 tp_last_candidate_refresh_player_fwd;

	private int tp_last_candidate_refresh_interactable_count;

	private int tp_last_candidate_refresh_combatant_count;

	private bool tp_last_candidate_refresh_ranged_weapon;

	private int tp_last_candidate_refresh_interact_lock_id;

	private int tp_last_candidate_refresh_attack_lock_id;

	private TpTargetSelectMode tp_last_candidate_refresh_target_select_mode;

	private bool tp_force_ranged_fan_ui_refresh;

	private bool tp_force_ranged_fan_candidate_refresh;

	private bool tp_has_ranged_fan_candidate_snapshot;

	private float tp_next_ranged_fan_candidate_refresh_time;

	private Vector3 tp_last_ranged_fan_candidate_player_pos;

	private Vector3 tp_last_ranged_fan_candidate_player_fwd;

	private int tp_last_ranged_fan_candidate_combatant_count;

	private bool tp_force_spatial_index_refresh;

	private float tp_next_spatial_index_refresh_time;

	private int tp_last_spatial_index_interactable_count;

	private int tp_last_spatial_index_combatant_count;

	private readonly Dictionary<long, List<GameObject>> tp_interactable_spatial_index;

	private readonly Dictionary<long, List<GameObject>> tp_combatant_spatial_index;

	private readonly List<GameObject> tp_nearby_interactable_source_buffer;

	private readonly List<GameObject> tp_nearby_attack_source_buffer;

	private int third_person_target_selection_max_buttons;

	private bool tp_target_select_active;

	private TpTargetSelectMode tp_target_select_mode;

	private readonly Dictionary<int, TpButtonEntry> tp_target_select_buttons;

	private readonly List<int> tp_target_select_tmp_remove_ids;

	private readonly List<TpTargetSelectCandidate> tp_target_select_candidate_buffer;

	private readonly List<GameObject> tp_visible_target_select_candidates;

	private bool tp_floor_pick_active;

	private TpFloorPickMode tp_floor_pick_mode;

	private bool tp_floor_click_being_held;

	private bool tp_floor_processed_click_start;

	private bool tp_floor_processed_click_release;

	private Vector3 tp_floor_previous_clicked_at;

	private bool tp_floor_has_valid_hit;

	public void Initialize(MovementInteractionControl control)
	{
	}

	private void InvalidateThirdPersonCandidateRefreshCache()
	{
	}

	private void ClearHighlights()
	{
	}

	private void ResetInteractUI()
	{
	}

	private void ResetAttackUI()
	{
	}

	private static void DestroyButtonById(Dictionary<int, TpButtonEntry> dict, int id)
	{
	}

	private static void DestroyAllButtons(Dictionary<int, TpButtonEntry> dict)
	{
	}

	private static bool IsIdInVisibleList(int id, List<GameObject> visible, int cap)
	{
		return false;
	}

	private void PruneButtons(Dictionary<int, TpButtonEntry> dict, List<GameObject> visible, int cap, int preserveId, List<int> tmpRemoveIds)
	{
	}

	private void PlayCreationAnimationIfAny(GameObject buttonInstance)
	{
	}

	private void ApplyCanvasGroupAlpha(CanvasGroup cg, float alpha)
	{
	}

	private void ApplyButtonAlpha(TpButtonEntry entry, float alpha)
	{
	}

	private void ApplyThirdPersonButtonCircleColor(GameObject buttonInstance, bool isAttack)
	{
	}

	private void ApplyThirdPersonButtonCircleColor(TpButtonEntry entry, bool isAttack)
	{
	}

	private static Image FindThirdPersonButtonCircleImage(GameObject buttonInstance)
	{
		return null;
	}

	private static void ApplyThirdPersonButtonCircleColor(Image circleImg, bool isAttack)
	{
	}

	private static void ApplyButtonLabel(TpButtonEntry entry, string label)
	{
	}

	private static void ApplyButtonSprite(TpButtonEntry entry, Sprite sprite)
	{
	}

	private void ApplyPrompt(TpButtonEntry entry, GameObject targetObj)
	{
	}

	private void ApplyAttackPrompt(TpButtonEntry entry, GameObject targetObj)
	{
	}

	private void ApplyTargetSelectPrompt(TpButtonEntry entry, bool enemyRed)
	{
	}

	private void ApplyRangedFanAttackPrompt(TpButtonEntry entry, GameObject targetObj)
	{
	}

	private bool TryGetRectTransform(GameObject inst, out RectTransform rt)
	{
		rt = null;
		return false;
	}

	private void SnapOverhead(TpButtonEntry entry, Vector3 worldPos)
	{
	}

	private void SnapOverheadNoMaxDistanceCutoff(TpButtonEntry entry, Vector3 worldPos)
	{
	}

	private void SnapInteractButton(TpButtonEntry entry, GameObject targetObj)
	{
	}

	private void SnapCombatantButton(TpButtonEntry entry, GameObject targetObj)
	{
	}

	private void SnapCombatantButtonNoMaxDistanceCutoff(TpButtonEntry entry, GameObject targetObj)
	{
	}

	private TpButtonEntry EnsureButton(Dictionary<int, TpButtonEntry> dict, GameObject targetObj, TpButtonKind kind, ThirdPersonInteractButton.TpButtonType clickType, string missingButtonWarning, Action<TpButtonEntry> configureVisuals)
	{
		return null;
	}

	private TpButtonEntry EnsureInteractButtonForTarget(GameObject targetObj)
	{
		return null;
	}

	private TpButtonEntry EnsureAttackButtonForTarget(GameObject targetObj)
	{
		return null;
	}

	private TpButtonEntry EnsureRangedFanAttackButtonForTarget(GameObject targetObj)
	{
		return null;
	}

	private TpButtonEntry EnsureTargetSelectButtonForTarget(GameObject targetObj)
	{
		return null;
	}

	public void StartupReset()
	{
	}

	public void OnCameraModeChanged(CameraAnglesControl.camera_mode from, CameraAnglesControl.camera_mode to)
	{
	}

	public void FrameUpdate()
	{
	}

	public void FixedTick()
	{
	}

	public bool IsThirdPersonMovementLockActive()
	{
		return false;
	}

	public bool IsThirdPersonLockPhase2Active()
	{
		return false;
	}

	public void CancelThirdPersonLockByMovementInput()
	{
	}

	public void ApplyThirdPersonOverheadsAllowedState(bool allowed)
	{
	}

	private void ForceDestroyAndBlockAllThirdPersonButtons()
	{
	}

	public void OnInteractionBegan()
	{
	}

	public void OnTargetMobKilled()
	{
	}

	public void OnGameplayReset()
	{
	}

	public void PlayerClickedThirdPersonInteractButton(GameObject targetObj)
	{
	}

	public void PlayerClickedThirdPersonAttackButton(GameObject targetObj)
	{
	}

	private TpFloorPickMode GetDesiredFloorPickMode()
	{
		return TpFloorPickMode.None;
	}

	private bool ShouldProcessThirdPersonFloorPickClickLogic()
	{
		return false;
	}

	private void BeginThirdPersonFloorPickMode(TpFloorPickMode mode)
	{
	}

	private void EndThirdPersonFloorPickMode()
	{
	}

	private bool UpdateThirdPersonFloorPickMode()
	{
		return false;
	}

	private void HandleThirdPersonFloorPickClickStart()
	{
	}

	private void UpdateThirdPersonInteractButtonsUI()
	{
	}

	private void UpdateThirdPersonAttackButtonsUI()
	{
	}

	private void RefreshThirdPersonRangedFanAttackButtons()
	{
	}

	private void SnapThirdPersonRangedFanAttackButtons()
	{
	}

	private void UpdateThirdPersonRangedFanAttackButtonsUI()
	{
	}

	private void BeginThirdPersonExecuteActionMode(GameObject targetInteractableObj)
	{
	}

	private void EndThirdPersonInteractableLockMode()
	{
	}

	private void UpdateThirdPersonInteractableLockMode()
	{
	}

	private void BeginThirdPersonCombatLockMode(GameObject targetCombatantObj)
	{
	}

	private void ClearThirdPersonCombatLockMode(bool destroyAllButtons)
	{
	}

	private void UpdateThirdPersonCombatLockMode()
	{
	}

	private void CancelThirdPersonInteractableLockByMovementInput()
	{
	}

	private void CancelThirdPersonCombatLockByMovementInput()
	{
	}

	private bool UpdateThirdPersonTargetSelectMode(bool refreshCandidates)
	{
		return false;
	}

	private TpTargetSelectMode GetDesiredTargetSelectMode()
	{
		return TpTargetSelectMode.None;
	}

	private void BeginThirdPersonTargetSelectMode(TpTargetSelectMode mode)
	{
	}

	private void EndThirdPersonTargetSelectMode()
	{
	}

	private void HandleThirdPersonTargetSelectionClick(GameObject targetObj)
	{
	}

	private void ManuallySelectedTarget(GameObject chosenTarget, bool on_cast_projectile_at_enemies, bool on_cast_projectile_at_allies, bool on_pick_companion_target)
	{
	}

	private void UpdateThirdPersonTargetSelectButtonsUI(bool refreshCandidates)
	{
	}

	private Vector3 GetCombatantAimPoint(GameObject obj, Combatant combatant)
	{
		return default;
	}

	private bool IsValidEnemyTarget(GameObject obj)
	{
		return false;
	}

	private bool IsValidAllyTarget(GameObject obj)
	{
		return false;
	}

	private bool ShouldProcessThirdPersonHighlight()
	{
		return false;
	}

	private GameObject ResolveRedirectIfNeeded(GameObject raw)
	{
		return null;
	}

	private Vector3 GetThirdPersonPlayerForwardFlatNormalized()
	{
		return default;
	}

	private bool AcceptAny(GameObject obj)
	{
		return false;
	}

	private bool AcceptAttackCandidate(GameObject obj)
	{
		return false;
	}

	private bool PlayerIsHoldingRangedWeapon()
	{
		return false;
	}

	private bool ShouldRefreshThirdPersonCandidateSets()
	{
		return false;
	}

	private void CommitThirdPersonCandidateRefreshSnapshot()
	{
	}

	private bool ShouldRefreshThirdPersonRangedFanCandidates()
	{
		return false;
	}

	private void CommitThirdPersonRangedFanCandidateSnapshot()
	{
	}

	private static long MakeThirdPersonSpatialChunkKey(int chunkX, int chunkZ)
	{
		return 0L;
	}

	private static void ClearThirdPersonSpatialIndex(Dictionary<long, List<GameObject>> index)
	{
	}

	private static void AddToThirdPersonSpatialIndex(Dictionary<long, List<GameObject>> index, GameObject obj)
	{
	}

	private void RebuildThirdPersonSpatialIndex()
	{
	}

	private void EnsureThirdPersonSpatialIndex()
	{
	}

	private void CollectThirdPersonSpatialCandidates(List<GameObject> dest, Dictionary<long, List<GameObject>> index, Vector3 playerPos, float radius)
	{
	}

	private static int CompareTpCandidate(TpCandidate a, TpCandidate b)
	{
		return 0;
	}

	private static void InsertTpCandidateSortedCapped(List<TpCandidate> buffer, TpCandidate candidate, int maxCount)
	{
	}

	private static int CompareTpTargetSelectCandidate(TpTargetSelectCandidate a, TpTargetSelectCandidate b)
	{
		return 0;
	}

	private static void InsertTpTargetSelectCandidateSortedCapped(List<TpTargetSelectCandidate> buffer, TpTargetSelectCandidate candidate, int maxCount)
	{
	}

	private void RebuildTopCandidates(List<GameObject> topList, IEnumerable<GameObject> source, Func<GameObject, GameObject> resolve, Func<GameObject, bool> accept, Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius, int maxCount, List<TpCandidate> buffer, HashSet<int> seenIds)
	{
	}

	private void RebuildTopThirdPersonCandidates(Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius, int maxCount)
	{
	}

	private void RebuildTopThirdPersonAttackCandidates(Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius, int maxCount)
	{
	}

	private void RebuildVisibleThirdPersonRangedFanAttackCandidates()
	{
	}

	private void RebuildVisibleThirdPersonTargetSelectCandidates()
	{
	}

	private void ClearThirdPersonHighlightState()
	{
	}

	private float ComputeCandidateScore(GameObject obj, Vector3 playerPos, Vector3 playerForwardFlatNorm, float radius)
	{
		return 0f;
	}

	private void RebuildThirdPersonVisibleCandidates()
	{
	}

	private void UpdateThirdPersonProximityHighlight()
	{
	}

	private void UpdateThirdPersonAttackProximityHighlight()
	{
	}
}
