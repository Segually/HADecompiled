using UnityEngine;

public class MovementInteractionControl : MonoBehaviour, OrderedStart
{
	public static MovementInteractionControl Instance;

	public MovementInteractionTopDown _topDown;

	public MovementInteractionThirdPerson _thirdPerson;

	private CameraAnglesControl.camera_mode _lastCamMode;

	public GameObject targeted_circle_graphic;

	public Texture2D target_circle_yellow;

	public Texture2D target_circle_blue;

	public Texture2D target_circle_red;

	public Sprite interact_take;

	public Sprite interact_open_Basket;

	public Sprite interact_sit;

	public Sprite interact_use;

	public Sprite interact_examine;

	public Sprite interact_speak;

	public Sprite interact_enter;

	public Sprite interact_attack;

	public Sprite interact_mine;

	public Sprite interact_target;

	private bool targetShowing;

	public bool skip_input_for_one_frame;

	public bool casting_projectile_at_enemy;

	public bool casting_projectile_at_ally;

	public bool picking_cast_custom_location;

	public bool is_picking_companion_target;

	public bool is_picking_companion_walk_location;

	public GameObject third_person_interact_button_prefab;

	public bool ThirdPersonOverheadsAllowed { get; private set; }

	public static float player_walk_speed_BASE => 0.05865f;

	public static float player_walk_speed_SPEED_HELM => 0.1f;

	public static float player_walk_speed_RAM => 0.15f;

	public static float creature_walk_speed_BASE => 0.05284365f;

	public static float creature_walk_speed_BIG_MOMMA => 0.04594755f;

	public void Start_0()
	{
		Instance = this;
		_topDown = GetComponent<MovementInteractionTopDown>();
		_thirdPerson = GetComponent<MovementInteractionThirdPerson>();
		_topDown.Initialize(this);
		_thirdPerson.Initialize(this);
		_thirdPerson.StartupReset();
		_thirdPerson.ApplyThirdPersonOverheadsAllowedState(ThirdPersonOverheadsAllowed);
	}

	public void Start_1()
	{
	}

	public void SetThirdPersonOverheadsAllowed(bool allowed)
	{
		ThirdPersonOverheadsAllowed = allowed;
		_thirdPerson.ApplyThirdPersonOverheadsAllowedState(allowed);
	}

	public void UpdatePlayerSpeed()
	{
		if (GameController.Instance.player != null)
		{
			int curr_zoom_type = (int)ChunkControl.Instance.curr_zoom_type;
			float walk_speed = ((curr_zoom_type == 2) ? 0.04692f : ((curr_zoom_type == 1) ? 0.0498525f : 0.05865f));
			GameController.Instance.player.GetComponent<SharedCreature>().walk_speed_ = walk_speed;
		}
	}

	public void NotifyGameplayGUIDestroyAllOverheads()
	{
		SetThirdPersonOverheadsAllowed(false);
	}

	public void NotifyGameplayGUIGiveAllOverheads()
	{
		SetThirdPersonOverheadsAllowed(true);
	}

	private void Update()
	{
		if (CameraAnglesControl.Instance != null)
		{
			CameraAnglesControl.camera_mode curr_camera_mode_ = CameraAnglesControl.Instance.curr_camera_mode_;
			if (curr_camera_mode_ != _lastCamMode)
			{
				_topDown.OnCameraModeChanged(_lastCamMode, curr_camera_mode_);
				_thirdPerson.OnCameraModeChanged(_lastCamMode, curr_camera_mode_);
				_lastCamMode = curr_camera_mode_;
			}
		}
		_topDown.FrameUpdate();
		_thirdPerson.FrameUpdate();
		_thirdPerson.FixedTick();
	}

	private void FixedUpdate()
	{
		_topDown.FixedTick();
		UpdateTargetCircleTracking();
	}

	public void HideTargetCircle()
	{
		if (targetShowing && !(targeted_circle_graphic == null))
		{
			Animation component = targeted_circle_graphic.GetComponent<Animation>();
			if (component != null)
			{
				component.PlayQueued("targetDisappear");
			}
			targetShowing = false;
		}
	}

	public void BlobbleTargetCircle()
	{
		if (!(targeted_circle_graphic == null))
		{
			Animation component = targeted_circle_graphic.GetComponent<Animation>();
			if (!(component == null))
			{
				component.Stop();
				component.PlayQueued("targetGraphic");
				targetShowing = true;
			}
		}
	}

	public void ShowYellowCircle(Vector3 V, float scale)
	{
		if (targeted_circle_graphic == null)
		{
			return;
		}
		Transform transform = targeted_circle_graphic.transform.Find("graphic");
		Renderer renderer = ((transform != null) ? transform.GetComponent<Renderer>() : null);
		if (renderer != null)
		{
			MaterialSetUtil.SetMaterialMainTexture(renderer, target_circle_yellow, "movement_circle");
		}
		targeted_circle_graphic.transform.position = new Vector3(V.x, 0f, V.z);
		Transform transform2 = targeted_circle_graphic.transform.Find("graphic");
		if (transform2 != null)
		{
			transform2.transform.localScale = Vector3.one * scale;
		}
	}

	public void SetTargetShowing(bool showing)
	{
		targetShowing = showing;
	}

	public bool GetTargetShowing()
	{
		return targetShowing;
	}

	private void UpdateTargetCircleTracking()
	{
		if (GameController.Instance.player == null || targeted_circle_graphic == null)
		{
			return;
		}
		CreatureBrain component = GameController.Instance.player.GetComponent<CreatureBrain>();
		GameObject gameObject = ((component == null) ? null : component.main_target);
		if (gameObject != null)
		{
			targeted_circle_graphic.transform.position = new Vector3(gameObject.transform.position.x, 0f, gameObject.transform.position.z);
		}
	}

	public void OnInteractionBegan()
	{
		HideTargetCircle();
		skip_input_for_one_frame = true;
		_thirdPerson.OnInteractionBegan();
	}

	public void OnTargetMobKilled()
	{
		HideTargetCircle();
		skip_input_for_one_frame = true;
		_thirdPerson.OnTargetMobKilled();
	}

	public void OnGameplayReset()
	{
		targetShowing = false;
		_thirdPerson.OnGameplayReset();
		_thirdPerson.ApplyThirdPersonOverheadsAllowedState(ThirdPersonOverheadsAllowed);
	}

	public void BeginPickCompanionTarget()
	{
		is_picking_companion_target = true;
	}

	public void EndPickCompanionTarget()
	{
		is_picking_companion_target = false;
	}

	public void BeginPickCompanionWalkLocation()
	{
		is_picking_companion_walk_location = true;
	}

	public void EndPickCompanionWalkLocation()
	{
		is_picking_companion_walk_location = false;
	}

	public void BeginCastProjectileAtEnemy()
	{
		casting_projectile_at_enemy = true;
	}

	public void EndCastProjectileAtEnemy()
	{
		casting_projectile_at_enemy = false;
	}

	public void BeginCastProjectileAtAlly()
	{
		casting_projectile_at_ally = true;
	}

	public void EndCastProjectileAtAlly()
	{
		casting_projectile_at_ally = false;
	}

	public void BeginPickCustomCastLocation()
	{
		picking_cast_custom_location = true;
	}

	public void EndPickCustomCastLocation()
	{
		picking_cast_custom_location = false;
	}

	public void OnUIButtonPressed()
	{
		skip_input_for_one_frame = true;
	}

	public bool OkayToShowLevelupAnimation()
	{
		return !casting_projectile_at_enemy && !is_picking_companion_target && !casting_projectile_at_ally && !picking_cast_custom_location;
	}

	public bool DontCloseWindowsOnHurt()
	{
		return casting_projectile_at_enemy || casting_projectile_at_ally || picking_cast_custom_location;
	}
}
