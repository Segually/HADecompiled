using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CameraAnglesControl : MonoBehaviour, OrderedStart
{
	[Serializable]
	public class ResponsiveCameraKeyframe
	{
		public float tpFanHalfAngleDeg;

		public float topDown_cam_offset_scale;

		public float thirdPerson_offset_scale;
	}

	public enum camera_mode
	{
		top_down = 0,
		third_person = 1
	}

	public static CameraAnglesControl Instance;

	public Vector3 third_person_offset;

	private float thirdPerson_offset_scale;

	private float thirdPersonFanHalfAngleDeg = 70f;

	private float thirdPersonTrackInterval = 0.5f;

	private float thirdPersonYawUpdateDeg = 4f;

	private float thirdPersonFanLengthStepWorld = 5f;

	private float thirdPersonFanBaseBehindCameraWorldUnits;

	private int last_tp_center_X_ = int.MinValue;

	private int last_tp_center_Z_ = int.MinValue;

	private float last_tp_yaw_deg_ = 999999f;

	private bool last_tp_base_world_set_;

	private Vector3 last_tp_base_world_;

	private float topDownTrackInterval = 0.5f;

	private float topDown_cam_offset;

	private int last_player_chunk_X_;

	private int last_player_chunk_z_;

	private int last_camera_chunk_X_;

	private int last_camera_chunk_z_;

	public Vector3 cam_angle = new Vector3(5f, 15f, -5f);

	private float last_applied_aspect_ratio_ = -1f;

	[SerializeField]
	private ResponsiveCameraKeyframe tabletKeyframe = new ResponsiveCameraKeyframe
	{
		tpFanHalfAngleDeg = 50f,
		topDown_cam_offset_scale = 0.59f,
		thirdPerson_offset_scale = 2.5f
	};

	[SerializeField]
	private ResponsiveCameraKeyframe phoneKeyframe = new ResponsiveCameraKeyframe
	{
		tpFanHalfAngleDeg = 50f,
		topDown_cam_offset_scale = 0.44f,
		thirdPerson_offset_scale = 1.75f
	};

	public camera_mode curr_camera_mode_;

	public GameObject mainCamera;

	private float eagle_view_mod = 1f;

	private float prev_eagle_view_mod = 1f;

	public float creature_scale_view_mod = 1f;

	public static float lowest_player_y = -3f;

	private GraphicsControl.graphics_level last_graphics_level_ = (GraphicsControl.graphics_level)(-1);

	public Vector3 thirdPerson_cam_offset;

	private Vector3 top_down_cam_extra_offset = new Vector3(-2.8f, 0f, 2.8f);

	public Vector3 follow_position
	{
		get
		{
			if (GameController.Instance.player != null)
			{
				return GameController.Instance.player.transform.position;
			}
			return GameController.Instance.prev_player_pos;
		}
	}

	public void Start_0()
	{
		Instance = this;
		int num = PlayerPrefs.GetInt("camera_type");
		if ((uint)num < 2u)
		{
			curr_camera_mode_ = (camera_mode)num;
		}
	}

	public void Start_1()
	{
		ApplyResponsiveCameraKeyframesIfNeeded(true);
		float num = 2.5f;
		if (GraphicsControl.Instance != null)
		{
			num = ThirdPersonFanBaseBehindCameraForGraphics(GraphicsControl.Instance.GraphicsLevel_());
		}
		thirdPersonFanBaseBehindCameraWorldUnits = num;
		StartCoroutine(TrackPlayerAndCamera());
	}

	private float GetScreenAspectRatio()
	{
		int num = Mathf.Max(Screen.height, 1);
		return (float)Screen.width / (float)num;
	}

	private void ApplyResponsiveCameraKeyframesIfNeeded(bool force)
	{
		float screenAspectRatio = GetScreenAspectRatio();
		if (force || !(last_applied_aspect_ratio_ > 0f) || !(Mathf.Abs(screenAspectRatio - last_applied_aspect_ratio_) < 0.0025f))
		{
			float t = Mathf.Clamp01((screenAspectRatio - 1.33f) / 0.89f);
			thirdPersonFanHalfAngleDeg = Mathf.Lerp(tabletKeyframe.tpFanHalfAngleDeg, phoneKeyframe.tpFanHalfAngleDeg, t);
			topDown_cam_offset = Mathf.Lerp(tabletKeyframe.topDown_cam_offset_scale, phoneKeyframe.topDown_cam_offset_scale, t);
			thirdPerson_offset_scale = Mathf.Lerp(tabletKeyframe.thirdPerson_offset_scale, phoneKeyframe.thirdPerson_offset_scale, t);
			last_applied_aspect_ratio_ = screenAspectRatio;
			RebuildThirdPersonCamOffsetIfPossible();
		}
	}

	private void RebuildThirdPersonCamOffsetIfPossible()
	{
		if (GameController.Instance == null || GameController.Instance.player == null)
		{
			return;
		}
		SharedCreature component = GameController.Instance.player.GetComponent<SharedCreature>();
		if (!(component == null))
		{
			thirdPerson_cam_offset = component.gameObject.transform.rotation * third_person_offset * thirdPerson_offset_scale;
		}
	}

	private void ApplyThirdPersonFanBaseDistanceForGraphics(GraphicsControl.graphics_level gl, bool force)
	{
		float num = ThirdPersonFanBaseBehindCameraForGraphics(gl);
		if (force || !Mathf.Approximately(thirdPersonFanBaseBehindCameraWorldUnits, num))
		{
			thirdPersonFanBaseBehindCameraWorldUnits = num;
		}
	}

	private float ThirdPersonFanBaseBehindCameraForGraphics(GraphicsControl.graphics_level gl)
	{
		switch (gl)
		{
		case GraphicsControl.graphics_level.potato:
		case GraphicsControl.graphics_level.very_low:
		case GraphicsControl.graphics_level.low:
		case GraphicsControl.graphics_level.normal:
			return 2.5f;
		case GraphicsControl.graphics_level.high:
		case GraphicsControl.graphics_level.very_high:
			return 10f;
		default:
			return 0f;
		}
	}

	public void PressTogglePlayStyle()
	{
		PopupControl.Instance.SetButtonWasPressed();
		if (WindowControl.Instance.OpenMiniwindow(WindowControl.miniwindow_type_t.play_styles))
		{
			GameObject gameObject = WindowPrefabsControl.Instance.CreateScreen("PlayStyles", WindowPrefabsControl.build_into_t.mini_window);
			TextMeshProUGUI component = gameObject.transform.Find("button-TopDown").Find("header").gameObject.GetComponent<TextMeshProUGUI>();
			TextMeshProUGUI component2 = gameObject.transform.Find("button-TopDown").Find("body").gameObject.GetComponent<TextMeshProUGUI>();
			TextMeshProUGUI component3 = gameObject.transform.Find("button-ThirdPerson").Find("header").gameObject.GetComponent<TextMeshProUGUI>();
			TextMeshProUGUI component4 = gameObject.transform.Find("button-ThirdPerson").Find("body").gameObject.GetComponent<TextMeshProUGUI>();
			component.text = TranslationControl.Instance.TranslateGeneral("Top-Down View", "PlayStyles");
			component2.text = TranslationControl.Instance.TranslateGeneral("Camera is above your character. Tap the screen to move your character", "PlayStyles");
			component3.text = TranslationControl.Instance.TranslateGeneral("Third-Person View", "PlayStyles");
			component4.text = TranslationControl.Instance.TranslateGeneral("Camera is behind your character. Use on-screen joystick to move your character.", "PlayStyles");
		}
	}

	public void SelectTopDown()
	{
		WindowControl.Instance.CloseMiniwindow(true, true);
		if (curr_camera_mode_ == camera_mode.third_person)
		{
			if (GameController.Instance.player != null)
			{
				GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().StopEverything();
			}
			curr_camera_mode_ = camera_mode.top_down;
			GameplayGUIControl.Instance.curr_GUI = GameplayGUIControl.GUI_layout_t.classic_play_styles_button_visible;
			GraphicsControl.Instance.TryDisableFog();
			PlayerPrefs.SetInt("camera_type", 0);
			GameplayGUIControl.Instance.ShowGameplayGui();
			ForceTerrainRefresh();
		}
	}

	public void SelectThirdPerson()
	{
		WindowControl.Instance.CloseMiniwindow(true, true);
		if (curr_camera_mode_ == camera_mode.top_down)
		{
			if (GameController.Instance.player != null)
			{
				GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>().StopEverything();
			}
			MovementInteractionControl.Instance.HideTargetCircle();
			InitialSetThirdPersonLookVec();
			GameplayGUIControl.Instance.has_shown_example_joystick_this_session = false;
			curr_camera_mode_ = camera_mode.third_person;
			GameplayGUIControl.Instance.curr_GUI = GameplayGUIControl.GUI_layout_t.third_person;
			GraphicsControl.Instance.TryEnableFog();
			PlayerPrefs.SetInt("camera_type", 1);
			GameplayGUIControl.Instance.ShowGameplayGui();
			ForceTerrainRefresh();
		}
	}

	public float ZoomAmount()
	{
		int num = (int)ChunkControl.Instance.curr_zoom_type;
		if (num == 2)
		{
			return 0.67f;
		}
		if (num == 1)
		{
			return 0.73f;
		}
		return 1f;
	}

	public float GetCamOffsetAmount()
	{
		float num = eagle_view_mod;
		if (num == 1f)
		{
			num = creature_scale_view_mod;
		}
		return num * ZoomAmount();
	}

	public void SnapCam(float dist = 0.65f)
	{
		Vector3 vector = cam_angle * topDown_cam_offset * GetCamOffsetAmount() * dist;
		mainCamera.transform.position = follow_position + vector;
		mainCamera.transform.LookAt(follow_position);
	}

	public void ReCalcVisionMod()
	{
		float num = 1f;
		if (GameController.Instance.player != null)
		{
			float num2 = -1f;
			foreach (DurationEffect duration_effect in GameController.Instance.player.GetComponent<PerkReceiver>().duration_effects)
			{
				if (duration_effect.time_remaining > 0f)
				{
					float @float = duration_effect.GetFloat("Player Vision", "%");
					if (@float > num2 && @float != -1f)
					{
						num2 = @float;
					}
				}
			}
			if (num2 != -1f)
			{
				num = num2 * 0.01f;
			}
		}
		eagle_view_mod = num;
		if (prev_eagle_view_mod != num && GraphicsControl.Instance.GraphicsLevel_() == GraphicsControl.graphics_level.normal)
		{
			OnVisionChanged();
		}
		prev_eagle_view_mod = eagle_view_mod;
	}

	private void InitialSetThirdPersonLookVec()
	{
		ApplyResponsiveCameraKeyframesIfNeeded(false);
		GraphicsControl.graphics_level gl = GraphicsControl.graphics_level.normal;
		if (GraphicsControl.Instance != null)
		{
			gl = GraphicsControl.Instance.GraphicsLevel_();
		}
		ApplyThirdPersonFanBaseDistanceForGraphics(gl, false);
		if (GameController.Instance.player != null)
		{
			SharedCreature component = GameController.Instance.player.GetComponent<SharedCreature>();
			Vector3 vector = third_person_pos();
			thirdPerson_cam_offset = component.gameObject.transform.rotation * third_person_offset * thirdPerson_offset_scale;
			mainCamera.transform.position = vector + thirdPerson_cam_offset;
			mainCamera.transform.rotation = Quaternion.LookRotation((vector - mainCamera.transform.position).normalized);
		}
		else
		{
			thirdPerson_cam_offset = Quaternion.identity * third_person_offset * thirdPerson_offset_scale;
			mainCamera.transform.position = GameController.Instance.prev_player_pos + thirdPerson_cam_offset;
			mainCamera.transform.rotation = Quaternion.LookRotation((GameController.Instance.prev_player_pos - mainCamera.transform.position).normalized);
		}
	}

	private Vector3 third_person_pos()
	{
		SharedCreature component = GameController.Instance.player.GetComponent<SharedCreature>();
		int head_limb_index = component.myCreatureModel.head_limb_index;
		Vector3 limbWorldPosition = component.myCreatureModel.GetLimbWorldPosition(0);
		limbWorldPosition.y = component.myCreatureModel.GetLimbWorldPosition(head_limb_index).y;
		limbWorldPosition.z = component.myCreatureModel.GetLimbWorldPosition(0).z;
		return limbWorldPosition;
	}

	private void FixedUpdate()
	{
		if (BreedControl.Instance.state_t != 0)
		{
			return;
		}
		Vector3 vector = Vector3.zero;
		Quaternion b = Quaternion.identity;
		DialogueControl.focus_type_t focus_type = DialogueControl.Instance.focus_type;
		if (focus_type == DialogueControl.focus_type_t.none || MapEditorControl.Instance.editing_map)
		{
			if (curr_camera_mode_ == camera_mode.third_person)
			{
				Vector3 vector2 = ((!(GameController.Instance.player != null)) ? GameController.Instance.prev_player_pos : third_person_pos());
				mainCamera.transform.position = vector2 + thirdPerson_cam_offset * GetCamOffsetAmount();
				mainCamera.transform.rotation = Quaternion.LookRotation((vector2 - mainCamera.transform.position).normalized);
				return;
			}
			if (curr_camera_mode_ == camera_mode.top_down)
			{
				Vector3 vector3 = new Vector3(follow_position.x, (follow_position.y < lowest_player_y) ? lowest_player_y : follow_position.y, follow_position.z);
				vector = vector3 + cam_angle * (topDown_cam_offset * GetCamOffsetAmount());
				b = Quaternion.LookRotation((vector3 - vector).normalized);
			}
		}
		else if (focus_type == DialogueControl.focus_type_t.stationary_npc || focus_type == DialogueControl.focus_type_t.moving_npc)
		{
			Vector3 vector4;
			if (DialogueControl.Instance.curr_NPC_obj != null)
			{
				LiteModel component = DialogueControl.Instance.curr_NPC_obj.GetComponent<LiteModel>();
				vector4 = ((!(component != null)) ? DialogueControl.Instance.curr_NPC_obj.transform.position : component.GetLimbWorldPosition(component.head_limb_index));
			}
			else
			{
				vector4 = Vector3.zero;
				Debug.Log("ERROR: stationary_npc/moving_npc curr_NPC_obj == null");
			}
			float num;
			float num2;
			switch (GameController.Instance.interacting_element_rot)
			{
			case 1:
				num = -1.25f;
				num2 = -1.25f;
				break;
			case 2:
				num = 1.25f;
				num2 = 1.25f;
				break;
			default:
				num = 1.48f;
				num2 = -0.962f;
				break;
			}
			vector = new Vector3(vector4.x + num, 0.7f, vector4.z + num2);
			b = Quaternion.LookRotation((vector4 + Vector3.down * 0.12f - vector).normalized);
		}
		else if (focus_type == DialogueControl.focus_type_t.painting)
		{
			if (DialogueControl.Instance.curr_NPC_obj != null)
			{
				Transform transform = DialogueControl.Instance.curr_NPC_obj.transform;
				vector = transform.position + transform.forward * 1.5f + transform.right * 0.25f;
			}
			else
			{
				Debug.Log("ERROR: painting curr_NPC_obj == null");
			}
			b = Quaternion.LookRotation((DialogueControl.Instance.curr_NPC_obj.transform.position - vector).normalized);
		}
		else if (focus_type == DialogueControl.focus_type_t.trophy)
		{
			Vector3 vector5;
			if (DialogueControl.Instance.curr_NPC_obj != null)
			{
				vector5 = DialogueControl.Instance.curr_NPC_obj.transform.position + Vector3.up * 0.5f;
			}
			else
			{
				vector5 = Vector3.zero;
				Debug.Log("ERROR: trophy curr_NPC_obj == null");
			}
			float num3;
			float num4;
			switch (GameController.Instance.interacting_element_rot)
			{
			case 0:
			case 1:
				num3 = 1.48f;
				num4 = -0.962f;
				break;
			case 2:
				num3 = -1.25f;
				num4 = -1.25f;
				break;
			default:
				num3 = 1.25f;
				num4 = 1.25f;
				break;
			}
			vector = new Vector3(vector5.x + num3, 0.7f, vector5.z + num4);
			b = Quaternion.LookRotation((vector5 + Vector3.down * 0.12f - vector).normalized);
		}
		mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, vector, Time.deltaTime * 4f);
		mainCamera.transform.rotation = Quaternion.Lerp(mainCamera.transform.rotation, b, Time.deltaTime * 4f);
	}

	public void giant_shake_screen()
	{
		mainCamera.GetComponent<Animation>().Stop();
		mainCamera.GetComponent<Animation>().Play();
	}

	private Vector3Int CalcChunkWithOffset(Vector3 focal_point, Vector3 offset)
	{
		Vector3Int chunkCoords = ChunkControl.Instance.GetChunkCoords(focal_point + offset);
		return new Vector3Int(chunkCoords.x, 0, chunkCoords.z);
	}

	private Vector3Int CalcChunkAtWorldPos(Vector3 worldPos)
	{
		Vector3Int chunkCoords = ChunkControl.Instance.GetChunkCoords(worldPos);
		return new Vector3Int(chunkCoords.x, 0, chunkCoords.z);
	}

	private Vector3 GetThirdPersonFanBaseWorldPos(Vector3 fallbackPlayerWorldPos)
	{
		if (mainCamera == null)
		{
			return fallbackPlayerWorldPos;
		}
		Vector3 position = mainCamera.transform.position;
		if (thirdPersonFanBaseBehindCameraWorldUnits > 0f)
		{
			Vector3 forward = mainCamera.transform.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude >= 1E-06f)
			{
				position -= forward.normalized * thirdPersonFanBaseBehindCameraWorldUnits;
			}
		}
		return position;
	}

	private IEnumerator TrackPlayerAndCamera()
	{
		while (true)
		{
			ApplyResponsiveCameraKeyframesIfNeeded(false);
			yield return new WaitForSeconds((curr_camera_mode_ == camera_mode.top_down) ? topDownTrackInterval : thirdPersonTrackInterval);
			Vector3Int vector3Int = CalcChunkWithOffset(follow_position, Vector3.zero);
			if (last_player_chunk_X_ != vector3Int.x || last_player_chunk_z_ != vector3Int.z)
			{
				GameplayGUIControl.Instance.UpdateCoordinateDisplay(vector3Int.x, vector3Int.z);
				last_player_chunk_X_ = vector3Int.x;
				last_player_chunk_z_ = vector3Int.z;
			}
			if (curr_camera_mode_ == camera_mode.third_person)
			{
				if (!(GameController.Instance.player == null))
				{
					GraphicsControl.graphics_level graphics_level = GraphicsControl.Instance.GraphicsLevel_();
					ApplyThirdPersonFanBaseDistanceForGraphics(graphics_level, false);
					Vector3 thirdPersonFanBaseWorldPos = GetThirdPersonFanBaseWorldPos(follow_position);
					Vector3Int vector3Int2 = CalcChunkAtWorldPos(thirdPersonFanBaseWorldPos);
					bool flag = last_tp_center_X_ != vector3Int2.x || last_tp_center_Z_ != vector3Int2.z;
					bool flag2 = graphics_level != last_graphics_level_;
					float cameraYawDeg = GetCameraYawDeg();
					bool flag3 = !(last_tp_yaw_deg_ <= 900000f) || thirdPersonYawUpdateDeg <= Mathf.Abs(Mathf.DeltaAngle(last_tp_yaw_deg_, cameraYawDeg));
					float num = Mathf.Max(thirdPersonFanLengthStepWorld * 0.25f, 0.25f);
					bool flag4 = !last_tp_base_world_set_ || num * num <= (thirdPersonFanBaseWorldPos - last_tp_base_world_).sqrMagnitude;
					if (flag || flag2 || flag3 || flag4)
					{
						UpdateTerrainThirdPerson(thirdPersonFanBaseWorldPos, cameraYawDeg);
						last_tp_center_X_ = vector3Int2.x;
						last_tp_center_Z_ = vector3Int2.z;
						last_tp_yaw_deg_ = cameraYawDeg;
						last_graphics_level_ = graphics_level;
						last_tp_base_world_ = thirdPersonFanBaseWorldPos;
						last_tp_base_world_set_ = true;
					}
				}
			}
			else if (curr_camera_mode_ == camera_mode.top_down)
			{
				Vector3Int vector3Int3 = CalcChunkWithOffset(follow_position, top_down_cam_extra_offset);
				if (last_camera_chunk_X_ != vector3Int3.x || last_camera_chunk_z_ != vector3Int3.z)
				{
					UpdateTerrain(vector3Int3.x, vector3Int3.z);
					last_camera_chunk_X_ = vector3Int3.x;
					last_camera_chunk_z_ = vector3Int3.z;
				}
			}
		}
	}

	private float GetCameraYawDeg()
	{
		if (mainCamera == null)
		{
			return 0f;
		}
		Vector3 forward = mainCamera.transform.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude >= 1E-06f)
		{
			forward.Normalize();
			return Mathf.Atan2(forward.x, forward.z) * 57.29578f;
		}
		return (last_tp_yaw_deg_ > 900000f) ? 0f : last_tp_yaw_deg_;
	}

	public void PreloadChunksBeforeGameBegin()
	{
		UpdateTerrain(-2, 0);
		last_camera_chunk_X_ = -2;
		last_camera_chunk_z_ = 0;
		GameplayGUIControl.Instance.UpdateCoordinateDisplay(-1, 0);
		last_player_chunk_X_ = -1;
		last_player_chunk_z_ = 0;
	}

	public void OnTeleport()
	{
		ForceTerrainRefresh();
	}

	public void OnVisionChanged()
	{
		if (curr_camera_mode_ == camera_mode.top_down)
		{
			Vector3Int vector3Int = CalcChunkWithOffset(follow_position, top_down_cam_extra_offset);
			UpdateTerrain(vector3Int.x, vector3Int.z);
			last_camera_chunk_X_ = vector3Int.x;
			last_camera_chunk_z_ = vector3Int.z;
		}
	}

	private void ForceTerrainRefresh()
	{
		ApplyResponsiveCameraKeyframesIfNeeded(true);
		Vector3Int vector3Int = CalcChunkWithOffset(follow_position, Vector3.zero);
		GameplayGUIControl.Instance.UpdateCoordinateDisplay(vector3Int.x, vector3Int.z);
		last_player_chunk_X_ = vector3Int.x;
		last_player_chunk_z_ = vector3Int.z;
		if (curr_camera_mode_ == camera_mode.top_down)
		{
			OnVisionChanged();
		}
		else if (GameController.Instance.player != null)
		{
			GraphicsControl.graphics_level graphics_level = GraphicsControl.graphics_level.normal;
			if (GraphicsControl.Instance != null)
			{
				graphics_level = GraphicsControl.Instance.GraphicsLevel_();
			}
			ApplyThirdPersonFanBaseDistanceForGraphics(graphics_level, false);
			float cameraYawDeg = GetCameraYawDeg();
			Vector3 thirdPersonFanBaseWorldPos = GetThirdPersonFanBaseWorldPos(follow_position);
			UpdateTerrainThirdPerson(thirdPersonFanBaseWorldPos, cameraYawDeg);
			Vector3Int vector3Int2 = CalcChunkAtWorldPos(thirdPersonFanBaseWorldPos);
			last_tp_center_X_ = vector3Int2.x;
			last_tp_center_Z_ = vector3Int2.z;
			last_tp_yaw_deg_ = cameraYawDeg;
			last_graphics_level_ = graphics_level;
			last_tp_base_world_ = thirdPersonFanBaseWorldPos;
			last_tp_base_world_set_ = true;
		}
	}

	private void UpdateTerrain(int center_chunk_X, int center_chunk_Z)
	{
		Dictionary<string, ChunkCoordinates> chunks = new Dictionary<string, ChunkCoordinates>();
		Dictionary<string, ChunkCoordinates> dictionary = new Dictionary<string, ChunkCoordinates>();
		string player_zone_cache = ChunkControl.Instance.player_zone;
		int num = center_chunk_X;
		int num2 = center_chunk_Z;
		TryAddToSurroundingList(player_zone_cache, num, num2, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num + 1, num2, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num - 1, num2, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num, num2 + 1, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num, num2 - 1, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num + 1, num2 + 1, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num + 1, num2 - 1, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num - 1, num2 + 1, ref chunks);
		TryAddToSurroundingList(player_zone_cache, num - 1, num2 - 1, ref chunks);
		if (BreedControl.Instance.state_t == 0)
		{
			GraphicsControl.graphics_level graphics_level = GraphicsControl.Instance.GraphicsLevel_();
			if (graphics_level == GraphicsControl.graphics_level.high || graphics_level == GraphicsControl.graphics_level.very_high || (graphics_level == GraphicsControl.graphics_level.normal && ShowExtendedRange()))
			{
				TryAddToSurroundingList(player_zone_cache, num - 2, num2 + 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num - 1, num2 + 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num, num2 + 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 1, num2 + 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 2, num2 + 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num - 2, num2 + 1, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 2, num2 + 1, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num - 2, num2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 2, num2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num - 2, num2 - 1, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 2, num2 - 1, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num - 2, num2 - 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num - 1, num2 - 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num, num2 - 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 1, num2 - 2, ref chunks);
				TryAddToSurroundingList(player_zone_cache, num + 2, num2 - 2, ref chunks);
			}
		}
		foreach (KeyValuePair<string, ChunkCoordinates> item in chunks)
		{
			dictionary[item.Key] = item.Value;
		}
		ChunkControl.Instance.FinalizeUpdateTerrain(chunks, dictionary);
	}

	private void UpdateTerrainThirdPerson(Vector3 fanBaseWorldPos, float cameraYawDeg)
	{
		Dictionary<string, ChunkCoordinates> outSet = new Dictionary<string, ChunkCoordinates>();
		Dictionary<string, ChunkCoordinates> dictionary = new Dictionary<string, ChunkCoordinates>();
		string player_zone_cache = ChunkControl.Instance.player_zone;
		int targetCount = ThirdPersonTargetChunkCount(GraphicsControl.Instance.GraphicsLevel_());
		if (BreedControl.Instance.state_t != 0)
		{
			targetCount = 9;
		}
		Vector3 cameraWorldPosForSeed = fanBaseWorldPos;
		if (mainCamera != null)
		{
			cameraWorldPosForSeed = mainCamera.transform.position;
		}
		BuildThirdPersonFanWorld(player_zone_cache, fanBaseWorldPos, cameraWorldPosForSeed, cameraYawDeg, targetCount, ref outSet);
		foreach (KeyValuePair<string, ChunkCoordinates> item in outSet)
		{
			dictionary[item.Key] = item.Value;
		}
		ChunkControl.Instance.FinalizeUpdateTerrain(outSet, dictionary);
	}

	private int ThirdPersonTargetChunkCount(GraphicsControl.graphics_level gl)
	{
		switch (gl)
		{
		case GraphicsControl.graphics_level.potato:
		case GraphicsControl.graphics_level.very_low:
		case GraphicsControl.graphics_level.low:
			return 9;
		case GraphicsControl.graphics_level.high:
		case GraphicsControl.graphics_level.very_high:
			return 25;
		default:
			return 12;
		}
	}

	private void BuildThirdPersonFanWorld(string zone, Vector3 fanBaseWorldPos, Vector3 cameraWorldPosForSeed, float yawDeg, int targetCount, ref Dictionary<string, ChunkCoordinates> outSet)
	{
		float num = Mathf.Max(thirdPersonFanLengthStepWorld, 0.5f);
		float num2 = Mathf.Max(Mathf.Min(num * 0.5f, num), 0.5f);
		HashSet<Vector2Int> selectedChunks = new HashSet<Vector2Int>(targetCount * 2);
		Vector3Int chunkCoords = ChunkControl.Instance.GetChunkCoords(fanBaseWorldPos);
		TryAddChunk(zone, chunkCoords.x, chunkCoords.z, selectedChunks, ref outSet);
		if (outSet.Count < targetCount)
		{
			chunkCoords = ChunkControl.Instance.GetChunkCoords(cameraWorldPosForSeed);
			TryAddChunk(zone, chunkCoords.x, chunkCoords.z, selectedChunks, ref outSet);
		}
		if (outSet.Count >= targetCount)
		{
			return;
		}
		float halfAngleDeg = thirdPersonFanHalfAngleDeg;
		float num3 = halfAngleDeg * ((float)Math.PI / 180f);
		List<float> list = new List<float>(129);
		int num4 = 0;
		float num5 = 0f;
		for (int i = 0; i < 48; i++)
		{
			if (outSet.Count >= targetCount)
			{
				return;
			}
			int count = outSet.Count;
			float num6 = num + num5;
			int rayCount = Mathf.Clamp(Mathf.CeilToInt((num3 + num3) / (num2 / num6)) + 1, 5, 129);
			BuildCenteredAnglesDeg_NoAlloc(list, rayCount, halfAngleDeg);
			for (; num5 <= num6 + 0.0001f; num5 = num2 + num5)
			{
				if (outSet.Count >= targetCount)
				{
					break;
				}
				for (int j = 0; j < list.Count; j++)
				{
					if (outSet.Count >= targetCount)
					{
						break;
					}
					Vector3 vector = Quaternion.Euler(0f, list[j] + yawDeg, 0f) * Vector3.forward;
					chunkCoords = ChunkControl.Instance.GetChunkCoords(fanBaseWorldPos + num5 * vector);
					TryAddChunk(zone, chunkCoords.x, chunkCoords.z, selectedChunks, ref outSet);
				}
			}
			if (outSet.Count == count)
			{
				num4++;
				if (num4 >= 2)
				{
					return;
				}
			}
			else
			{
				num4 = 0;
			}
			num5 = num6;
		}
	}

	private void BuildCenteredAnglesDeg_NoAlloc(List<float> outAnglesDeg, int rayCount, float halfAngleDeg)
	{
		outAnglesDeg.Clear();
		if (rayCount <= 1)
		{
			outAnglesDeg.Add(0f);
			return;
		}
		int num = (rayCount - 1) / 2;
		int num2 = num;
		outAnglesDeg.Add(AngleAt(num));
		while (outAnglesDeg.Count < rayCount)
		{
			num2--;
			num++;
			if (num < rayCount)
			{
				outAnglesDeg.Add(AngleAt(num));
			}
			if (num2 >= 0 && outAnglesDeg.Count < rayCount)
			{
				outAnglesDeg.Add(AngleAt(num2));
			}
		}
		float AngleAt(int idx)
		{
			float t = ((rayCount - 1 == 0) ? 0.5f : ((float)idx / (float)(rayCount - 1)));
			return Mathf.Lerp(0f - halfAngleDeg, halfAngleDeg, t);
		}
	}

	private bool TryAddChunk(string zone, int chunkX, int chunkZ, HashSet<Vector2Int> selectedChunks, ref Dictionary<string, ChunkCoordinates> outSet)
	{
		if (!selectedChunks.Add(new Vector2Int(chunkX, chunkZ)))
		{
			return false;
		}
		int count = outSet.Count;
		TryAddToSurroundingList(zone, chunkX, chunkZ, ref outSet);
		return outSet.Count > count;
	}

	private void TryAddToSurroundingList(string zone, int X, int Z, ref Dictionary<string, ChunkCoordinates> chunks_surrounding_me_now)
	{
		string chunkString = ChunkControl.Instance.GetChunkString(zone, X, Z);
		if (!chunks_surrounding_me_now.ContainsKey(chunkString) && (DevBuildControl.Instance.debug_bandit_camp_data == null || (X >= 0 && Z >= 0 && DevBuildControl.Instance.debug_bandit_camp_W > X && DevBuildControl.Instance.debug_bandit_camp_H > Z) || zone != "overworld"))
		{
			chunks_surrounding_me_now.Add(chunkString, new ChunkCoordinates(zone, X, Z));
		}
	}

	private bool ShowExtendedRange()
	{
		if (GameController.Instance.player == null)
		{
			return false;
		}
		if (GameController.Instance.player.GetComponent<PerkReceiver>().HasPerkRemaining("perk_eagle_eye"))
		{
			return true;
		}
		return GameController.Instance.player.GetComponent<PerkReceiver>().HasPerkRemaining("perk_giant");
	}
}
