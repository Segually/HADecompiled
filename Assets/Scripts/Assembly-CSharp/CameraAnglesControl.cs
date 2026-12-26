using System;
using System.Collections;
using System.Collections.Generic;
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

	private float thirdPersonFanHalfAngleDeg;

	private float thirdPersonTrackInterval;

	private float thirdPersonYawUpdateDeg;

	private float thirdPersonFanLengthStepWorld;

	private float thirdPersonFanBaseBehindCameraWorldUnits;

	private int last_tp_center_X_;

	private int last_tp_center_Z_;

	private float last_tp_yaw_deg_;

	private bool last_tp_base_world_set_;

	private Vector3 last_tp_base_world_;

	private float topDownTrackInterval;

	private float topDown_cam_offset;

	private int last_player_chunk_X_;

	private int last_player_chunk_z_;

	private int last_camera_chunk_X_;

	private int last_camera_chunk_z_;

	public Vector3 cam_angle;

	private float last_applied_aspect_ratio_;

	[SerializeField]
	private ResponsiveCameraKeyframe tabletKeyframe;

	[SerializeField]
	private ResponsiveCameraKeyframe phoneKeyframe;

	public camera_mode curr_camera_mode_;

	public GameObject mainCamera;

	private float eagle_view_mod;

	private float prev_eagle_view_mod;

	public float creature_scale_view_mod;

	public static float lowest_player_y;

	private GraphicsControl.graphics_level last_graphics_level_;

	public Vector3 thirdPerson_cam_offset;

	private Vector3 top_down_cam_extra_offset;

	public Vector3 follow_position => default;

	public void Start_0()
	{
	}

	public void Start_1()
	{
	}

	private float GetScreenAspectRatio()
	{
		return 0f;
	}

	private void ApplyResponsiveCameraKeyframesIfNeeded(bool force)
	{
	}

	private void RebuildThirdPersonCamOffsetIfPossible()
	{
	}

	private void ApplyThirdPersonFanBaseDistanceForGraphics(GraphicsControl.graphics_level gl, bool force)
	{
	}

	private float ThirdPersonFanBaseBehindCameraForGraphics(GraphicsControl.graphics_level gl)
	{
		return 0f;
	}

	public void PressTogglePlayStyle()
	{
	}

	public void SelectTopDown()
	{
	}

	public void SelectThirdPerson()
	{
	}

	public float ZoomAmount()
	{
		return 0f;
	}

	public float GetCamOffsetAmount()
	{
		return 0f;
	}

	public void SnapCam(float dist = 0.65f)
	{
	}

	public void ReCalcVisionMod()
	{
	}

	private void InitialSetThirdPersonLookVec()
	{
	}

	private Vector3 third_person_pos()
	{
		return default;
	}

	private void FixedUpdate()
	{
	}

	public void giant_shake_screen()
	{
	}

	private Vector3Int CalcChunkWithOffset(Vector3 focal_point, Vector3 offset)
	{
		return default;
	}

	private Vector3Int CalcChunkAtWorldPos(Vector3 worldPos)
	{
		return default;
	}

	private Vector3 GetThirdPersonFanBaseWorldPos(Vector3 fallbackPlayerWorldPos)
	{
		return default;
	}

	private IEnumerator TrackPlayerAndCamera()
	{
		return null;
	}

	private float GetCameraYawDeg()
	{
		return 0f;
	}

	public void PreloadChunksBeforeGameBegin()
	{
	}

	public void OnTeleport()
	{
	}

	public void OnVisionChanged()
	{
	}

	private void ForceTerrainRefresh()
	{
	}

	private void UpdateTerrain(int center_chunk_X, int center_chunk_Z)
	{
	}

	private void UpdateTerrainThirdPerson(Vector3 fanBaseWorldPos, float cameraYawDeg)
	{
	}

	private int ThirdPersonTargetChunkCount(GraphicsControl.graphics_level gl)
	{
		return 0;
	}

	private void BuildThirdPersonFanWorld(string zone, Vector3 fanBaseWorldPos, Vector3 cameraWorldPosForSeed, float yawDeg, int targetCount, ref Dictionary<string, ChunkCoordinates> outSet)
	{
	}

	private void BuildCenteredAnglesDeg_NoAlloc(List<float> outAnglesDeg, int rayCount, float halfAngleDeg)
	{
	}

	private bool TryAddChunk(string zone, int chunkX, int chunkZ, HashSet<Vector2Int> selectedChunks, ref Dictionary<string, ChunkCoordinates> outSet)
	{
		return false;
	}

	private void TryAddToSurroundingList(string zone, int X, int Z, ref Dictionary<string, ChunkCoordinates> chunks_surrounding_me_now)
	{
	}

	private bool ShowExtendedRange()
	{
		return false;
	}
}
