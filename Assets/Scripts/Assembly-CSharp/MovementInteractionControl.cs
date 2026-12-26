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

	public static float player_walk_speed_BASE => 0f;

	public static float player_walk_speed_SPEED_HELM => 0f;

	public static float player_walk_speed_RAM => 0f;

	public static float creature_walk_speed_BASE => 0f;

	public static float creature_walk_speed_BIG_MOMMA => 0f;

	public void Start_0()
	{
	}

	public void Start_1()
	{
	}

	public void SetThirdPersonOverheadsAllowed(bool allowed)
	{
	}

	public void UpdatePlayerSpeed()
	{
	}

	public void NotifyGameplayGUIDestroyAllOverheads()
	{
	}

	public void NotifyGameplayGUIGiveAllOverheads()
	{
	}

	private void Update()
	{
	}

	private void FixedUpdate()
	{
	}

	public void HideTargetCircle()
	{
	}

	public void BlobbleTargetCircle()
	{
	}

	public void ShowYellowCircle(Vector3 V, float scale)
	{
	}

	public void SetTargetShowing(bool showing)
	{
	}

	public bool GetTargetShowing()
	{
		return false;
	}

	private void UpdateTargetCircleTracking()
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

	public void BeginPickCompanionTarget()
	{
	}

	public void EndPickCompanionTarget()
	{
	}

	public void BeginPickCompanionWalkLocation()
	{
	}

	public void EndPickCompanionWalkLocation()
	{
	}

	public void BeginCastProjectileAtEnemy()
	{
	}

	public void EndCastProjectileAtEnemy()
	{
	}

	public void BeginCastProjectileAtAlly()
	{
	}

	public void EndCastProjectileAtAlly()
	{
	}

	public void BeginPickCustomCastLocation()
	{
	}

	public void EndPickCustomCastLocation()
	{
	}

	public void OnUIButtonPressed()
	{
	}

	public bool OkayToShowLevelupAnimation()
	{
		return false;
	}

	public bool DontCloseWindowsOnHurt()
	{
		return false;
	}
}
