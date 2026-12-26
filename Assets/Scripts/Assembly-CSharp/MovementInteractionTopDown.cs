using UnityEngine;

public class MovementInteractionTopDown : MonoBehaviour
{
	private MovementInteractionControl _ctrl;

	private bool _topDownClickBeingHeld;

	private bool _processedClickStart;

	private bool _processedClickRelease = true;

	private Vector3 _previousStepClickedAt;

	private int _rapidClickCount;

	private bool _shownRapidClickDisplay;

	public void Initialize(MovementInteractionControl control)
	{
		_ctrl = control;
	}

	public void OnCameraModeChanged(CameraAnglesControl.camera_mode from, CameraAnglesControl.camera_mode to)
	{
	}

	public void FrameUpdate()
	{
		if (CameraAnglesControl.Instance == null)
		{
			return;
		}
		if (CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.top_down || (GamepadInput.Instance != null && GamepadInput.Instance.IsPlayerInputLockedByPerk()))
		{
			_topDownClickBeingHeld = false;
			_processedClickStart = false;
			_processedClickRelease = true;
			return;
		}
		if (!GamepadInput.Instance.GetLMB())
		{
			_topDownClickBeingHeld = false;
			_processedClickStart = false;
			return;
		}
		_topDownClickBeingHeld = true;
		_processedClickRelease = false;
		Ray ray = Camera.main.ScreenPointToRay(GamepadInput.Instance.GetMousePosition());
		float enter;
		if (GameController.Instance.plane.Raycast(ray, out enter))
		{
			_previousStepClickedAt = ray.GetPoint(enter) + Vector3.up * SharedCreature.H;
		}
	}

	public void FixedTick()
	{
		if (CameraAnglesControl.Instance == null || CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.top_down)
		{
			_processedClickRelease = true;
			return;
		}
		bool topDownClickBeingHeld = _topDownClickBeingHeld;
		bool flag = ShouldProcessTopDownClickLogic();
		if (!topDownClickBeingHeld)
		{
			if (flag && !_processedClickRelease && GameController.Instance.player != null && GameController.Instance.player.GetComponent<CreatureBrain>().main_target == null && GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().interaction_target == null)
			{
				_ctrl.BlobbleTargetCircle();
			}
			_processedClickRelease = true;
			if (_ctrl.skip_input_for_one_frame)
			{
				_ctrl.skip_input_for_one_frame = false;
			}
			return;
		}
		if (flag && !_processedClickStart)
		{
			if (_ctrl.casting_projectile_at_enemy)
			{
				ManuallySelectedTarget(true, false, false);
			}
			else if (_ctrl.casting_projectile_at_ally)
			{
				ManuallySelectedTarget(false, true, false);
			}
			else if (_ctrl.picking_cast_custom_location)
			{
				PerkControl.Instance.PlayerCastPerkAtTarget(PerkControl.Instance.about_to_cast_data, PerkControl.Instance.about_to_cast_lvl, null, _previousStepClickedAt);
				PerkControl.Instance.SpendMana(PerkControl.Instance.about_to_cast_data.GetManaCost(PerkControl.Instance.about_to_cast_lvl));
				ConstructionControl.Instance.DonePlacing(true, true);
			}
			else if (_ctrl.is_picking_companion_target)
			{
				ManuallySelectedTarget(false, false, true);
			}
			else if (_ctrl.is_picking_companion_walk_location)
			{
				ActiveCompanion currSelectedCompanion = CompanionController.Instance.GetCurrSelectedCompanion();
				if (currSelectedCompanion != null && currSelectedCompanion.obj != null)
				{
					currSelectedCompanion.obj.GetComponent<CreatureBrainCompanion>().ManuallySelectOverwriteWalkTo(_previousStepClickedAt);
				}
				ConstructionControl.Instance.DonePlacing(true, true);
			}
		}
		_processedClickStart = true;
		if (ShouldProcessTopDownClickLogic())
		{
			OnClickFloorTopDown(true);
		}
	}

	private bool ShouldProcessTopDownClickLogic()
	{
		if (GamepadInput.Instance != null && GamepadInput.Instance.IsPlayerInputLockedByPerk())
		{
			return false;
		}
		if (_ctrl.skip_input_for_one_frame)
		{
			return false;
		}
		if (!GamepadInput.Instance.ShouldProcessTopDownInput())
		{
			return false;
		}
		if (GameController.Instance.pause && !_ctrl.is_picking_companion_target && !_ctrl.casting_projectile_at_enemy && !_ctrl.casting_projectile_at_ally && !_ctrl.picking_cast_custom_location && !_ctrl.is_picking_companion_walk_location)
		{
			return false;
		}
		return true;
	}

	private void ManuallySelectedTarget(bool on_cast_projectile_at_enemies, bool on_cast_projectile_at_allies, bool on_pick_companion_target)
	{
		GameObject gameObject = null;
		if (on_cast_projectile_at_enemies || on_pick_companion_target)
		{
			gameObject = MobControl.Instance.GetClosestCombatant(_previousStepClickedAt, false, false, true, false);
		}
		else if (on_cast_projectile_at_allies)
		{
			gameObject = MobControl.Instance.GetClosestCombatant(_previousStepClickedAt, false, true, false, true);
		}
		if (GameController.Instance.player == null)
		{
			ConstructionControl.Instance.DonePlacing(true, true);
		}
		else
		{
			if (!(gameObject != null))
			{
				return;
			}
			if (on_cast_projectile_at_enemies || on_cast_projectile_at_allies)
			{
				if (on_cast_projectile_at_enemies && inventory_ctr.Instance.HasPendingThrowable())
				{
					inventory_ctr.Instance.PlayerThrowItemAtTarget(gameObject);
				}
				else
				{
					PerkControl.Instance.PlayerCastPerkAtTarget(PerkControl.Instance.about_to_cast_data, PerkControl.Instance.about_to_cast_lvl, gameObject, Vector3.zero);
					PerkControl.Instance.SpendMana(PerkControl.Instance.about_to_cast_data.GetManaCost(PerkControl.Instance.about_to_cast_lvl));
				}
			}
			else if (on_pick_companion_target)
			{
				ActiveCompanion currSelectedCompanion = CompanionController.Instance.GetCurrSelectedCompanion();
				if (currSelectedCompanion != null)
				{
					currSelectedCompanion.obj.GetComponent<CreatureBrainCompanion>().ManuallySelectedTarget(gameObject);
				}
			}
			ConstructionControl.Instance.DonePlacing(true, true);
		}
	}

	private void OnClickFloorTopDown(bool allow_combat)
	{
		if (GameController.Instance.player == null)
		{
			return;
		}
		GameObject main_target = GameController.Instance.player.GetComponent<CreatureBrain>().main_target;
		GameController.Instance.player.GetComponent<CreatureBrain>().ClearAllTargets();
		bool flag = true;
		if (allow_combat)
		{
			GameObject closestCombatant = MobControl.Instance.GetClosestCombatant(_previousStepClickedAt, true, true, false, false);
			if (closestCombatant != null)
			{
				GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().SelectTarget(closestCombatant);
				Renderer component = _ctrl.targeted_circle_graphic.transform.Find("graphic").GetComponent<Renderer>();
				Combatant component2 = closestCombatant.GetComponent<Combatant>();
				Texture2D tex;
				if (component2.mob_type == Combatant.TYPE_T.mineral)
				{
					tex = _ctrl.target_circle_yellow;
				}
				else if (component2.mob_type == Combatant.TYPE_T.creature)
				{
					SharedCreature component3 = closestCombatant.GetComponent<SharedCreature>();
					int brain_type = (int)component3.brain_type;
					if (component3.is_local_mob && brain_type == 6)
					{
						tex = _ctrl.target_circle_yellow;
					}
					else if (brain_type == 7)
					{
						tex = (component3.IsTargettingPlayerOrMyCompanions(true, true) ? _ctrl.target_circle_red : _ctrl.target_circle_yellow);
					}
					else
					{
						tex = ((brain_type == 10) ? _ctrl.target_circle_yellow : _ctrl.target_circle_red);
					}
				}
				else
				{
					tex = _ctrl.target_circle_red;
				}
				MaterialSetUtil.SetMaterialMainTexture(component, tex, "movement_circle");
				float num = Mathf.Max(Combatant.min_target_scale, closestCombatant.GetComponent<Combatant>().scale);
				_ctrl.targeted_circle_graphic.transform.Find("graphic").transform.localScale = Vector3.one * num;
				if (closestCombatant == main_target)
				{
					_rapidClickCount++;
					if (_rapidClickCount == 6 && !_shownRapidClickDisplay)
					{
						GameController.Instance.PAUSE_GAME();
						PopupControl.Instance.ShowMessage("Note:\n\nYou only need to click an enemy\n<color=#00ff00>once</color> to target it.\n\nYour creature will attack it\nrepeatedly on it's own.", PopupControl.context.message_unpause_on_okay);
						_shownRapidClickDisplay = true;
					}
					flag = false;
				}
				else
				{
					_rapidClickCount = 0;
				}
				_ctrl.skip_input_for_one_frame = true;
			}
		}
		if (GameController.Instance.player.GetComponent<CreatureBrain>().main_target == null)
		{
			GameObject closestInteractable = ChunkControl.Instance.GetClosestInteractable(_previousStepClickedAt, 0f);
			if (!(closestInteractable != null))
			{
				_ctrl.targeted_circle_graphic.transform.Find("graphic").GetComponent<Renderer>().enabled = true;
				MaterialSetUtil.SetMaterialMainTexture(_ctrl.targeted_circle_graphic.transform.Find("graphic").GetComponent<Renderer>(), _ctrl.target_circle_blue, "movement_circle");
				_ctrl.targeted_circle_graphic.transform.Find("graphic").transform.localScale = Vector3.one * GameController.Instance.player.GetComponent<Combatant>().scale;
				_ctrl.targeted_circle_graphic.GetComponent<Animation>().Stop();
				_ctrl.targeted_circle_graphic.transform.localScale = Vector3.one * 0.168f;
				_ctrl.targeted_circle_graphic.transform.position = new Vector3(_previousStepClickedAt.x, 0f, _previousStepClickedAt.z);
				GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().SelectMovePosition(_previousStepClickedAt);
				_ctrl.SetTargetShowing(true);
				return;
			}
			if (GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().interaction_target == closestInteractable)
			{
				_ctrl.skip_input_for_one_frame = true;
				return;
			}
			Interactable component4 = closestInteractable.GetComponent<Interactable>();
			if (component4 != null)
			{
				GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().PursueInteractable(closestInteractable);
				_ctrl.ShowYellowCircle(closestInteractable.transform.position, component4.circle_size);
			}
			else
			{
				GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().PursueCollectible(closestInteractable);
				_ctrl.ShowYellowCircle(closestInteractable.transform.position, 1.1f);
				_ctrl.targeted_circle_graphic.transform.Find("graphic").transform.localScale = Vector3.one * closestInteractable.GetComponent<Collectible>().circle_size;
			}
			_ctrl.skip_input_for_one_frame = true;
		}
		if (flag)
		{
			_ctrl.BlobbleTargetCircle();
			if (GameController.Instance.player.GetComponent<SharedCreature>().snapped_to_chair_obj)
			{
				_ctrl.HideTargetCircle();
			}
		}
	}
}
