using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class LiteModel : MonoBehaviour
{
	private enum hat_style_t
	{
		unknown = 0,
		encompass_head = 1,
		top_of_head = 2
	}

	public enum context
	{
		menu_narwhal = 0,
		menu_save_slots = 1,
		breed_parent_animal = 2,
		creature_player = 3,
		shop_model = 4,
		reward_model = 5,
		companion_GUI_model = 6,
		NPC = 7,
		creature_other_player = 8,
		creature_companion = 9,
		creature_mob = 10,
		creature_summon = 11,
		mannequin = 12,
		unknown = 13
	}

	private sealed class TextureToken : ScriptableObject
	{
	}

	private struct InstanceRef
	{
		public int limbIndex;

		public bool isDummy;

		public bool isEyes;

		public bool isMouth;
	}

	private struct BatchKey
	{
		public Mesh mesh;

		public Material material;

		public string texturePath;

		public override int GetHashCode()
		{
			int num = 17;
			num = num * 31 + (mesh ? mesh.GetInstanceID() : 0);
			num = num * 31 + (material ? material.GetInstanceID() : 0);
			return num * 31 + ((texturePath != null) ? texturePath.GetHashCode() : 0);
		}

		public override bool Equals(object obj)
		{
			if (!(obj is BatchKey))
			{
				return false;
			}
			BatchKey batchKey = (BatchKey)obj;
			return mesh == batchKey.mesh && material == batchKey.material && texturePath == batchKey.texturePath;
		}
	}

	private sealed class RenderBatch
	{
		public BatchKey key;

		public readonly List<InstanceRef> instances = new List<InstanceRef>(64);

		public readonly List<Matrix4x4> localMatrices = new List<Matrix4x4>(64);

		public readonly List<Vector4> colors = new List<Vector4>(64);

		public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

		public Texture2D texture;

		public TextureToken token;

		public string desiredTexturePath;

		public string loadedTexturePath;

		public string inFlightTexturePath;
	}

	public enum render_styles
	{
		graphics_draw_mesh = 0,
		gameobject_for_each_limb = 1
	}

	private sealed class LimbGO
	{
		public int limbIndex;

		public bool isDummy;

		public bool isEyes;

		public bool isMouth;

		public GameObject go;

		public Transform tr;

		public MeshFilter mf;

		public MeshRenderer mr;

		public Material baseMaterial;

		public Material currentMaterial;

		public bool lastEnabled;

		public bool specialModeApplied;

		public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

		public bool mpbDirty;

		public Texture2D lastAppliedTexture;

		public Vector4 lastAppliedColor;

		public Texture2D texture;

		public TextureToken token;

		public string desiredTexturePath;

		public string loadedTexturePath;

		public string inFlightTexturePath;
	}

	public CreatureData original;

	public LimbLite[] limbs_;

	public bool visuals_ready = true;

	private bool _deferred_no_fog;

	private bool _hasDeferredAnimation;

	private int _deferredAnimationIndex;

	private float _deferredAnimationForcedSpeed = -1f;

	private bool _deferredStopAnimation;

	private bool _deferredRefreshEyesTexture;

	private bool _deferredDialogueMouthReservations;

	private bool _pendingBlinkStart;

	private string _deferredMouthFolder;

	private bool _hasDeferredLocalHeight;

	private Vector3 _deferredLocalHeightOrigin;

	private float _deferredLocalHeightExtra;

	private InventoryItem _deferredHatItem;

	private Material _deferredHatMat;

	private Action _deferredHatCallback;

	private bool _hasDeferredHat;

	private InventoryItem _deferredArmorItem;

	private Material _deferredArmorMat;

	private Action _deferredArmorCallback;

	private bool _hasDeferredArmor;

	private InventoryItem _deferredWeaponItem;

	private Material _deferredWeaponMat;

	private Action _deferredWeaponCallback;

	private bool _hasDeferredWeapon;

	private hat_style_t hat_style;

	private float hat_offset;

	public GameObject hat;

	public GameObject armor_body;

	public GameObject holding_obj_;

	public GameObject holding_obj2;

	public int head_limb_index;

	public int hand_limb_index;

	public int mouth_limb_index;

	public int eye_limb_index;

	public float started_anm_time;

	public bool animation_complete;

	public float spaghettiFactor_;

	public bool always_visible;

	public context model_context = context.unknown;

	private int resolved_animation_fps = -1;

	private float _accum;

	private float _lastAnimEvalTime;

	private const float kResumeDeltaThreshold = 0.25f;

	private float _animationPhase01;

	private bool _animationPhaseInitialized;

	private int _mainCameraVisibilityFrame = -1;

	private bool _isMoreOrLessVisibleToMainCamera = true;

	private static readonly Plane[] _sharedMainCameraFrustumPlanes = new Plane[6];

	private static int _sharedMainCameraFrustumFrame = -1;

	private static Camera _cachedMainCamera;

	private static int _cachedMainCameraFrame = -1;

	private Vector3 _cachedLocalBoundsCenter;

	private float _cachedLocalBoundsRadius = 0.75f;

	private bool _cachedBoundsValid;

	private const float CachedBoundsPaddingScale = 1.35f;

	private const float CachedBoundsPaddingWorld = 0.35f;

	private const float DistanceCullExtraWorld = 3f;

	private bool _renderDataDirty = true;

	private ShadowCastingMode _shadowCastingMode;

	private bool _receiveShadows;

	private bool _lastShadowsEnabled;

	private bool _shadowSettingsInitialized;

	private const int MaxInstancesPerDraw = 128;

	private static readonly int _MainTexID = Shader.PropertyToID("_MainTex");

	private static readonly int _ColorID = Shader.PropertyToID("_Color");

	private readonly Dictionary<BatchKey, RenderBatch> _batches = new Dictionary<BatchKey, RenderBatch>(64);

	private readonly List<RenderBatch> _batchList = new List<RenderBatch>(64);

	private bool[] _limbVisible;

	private bool _eyesVisible = true;

	private Material _specialMaterial;

	private RenderBatch _mouthBatch;

	private RenderBatch _eyesBatch;

	private int _mouthReserveRefCount;

	private readonly List<TextureToken> _mouthReserveTokens = new List<TextureToken>(4);

	public const float scale_corrector = 2f;

	private IEnumerator blink;

	private render_styles render_style;

	private Transform _limbRoot;

	private LimbGO[] _limbGOs;

	private LimbGO[] _dummyLimbGOs;

	private readonly List<int> _eyesIndices = new List<int>(4);

	private bool _lastSpecialActiveGO;

	private static Matrix4x4[] _tempMats;

	private static Vector4[] _tempCols;

	private bool animating_using_prefab;

	private Vector3 prev_local_position;

	private Quaternion prev_local_rotation;

	private bool enabled_slash_effect;

	private bool enabled_slash_effect2;

	private SlashEffect _slash1;

	private SlashEffect _slash2;

	public AttackAnimationPrefab attack_anm_prefab;

	private int animation_fps
	{
		get
		{
			if (resolved_animation_fps == -1)
			{
				if (GraphicsControl.Instance == null)
				{
					resolved_animation_fps = 30;
				}
				else
				{
					resolved_animation_fps = (((uint)model_context < 8u) ? GraphicsControl.Instance.SpecialAnimationFPS() : GraphicsControl.Instance.DefaultAnimationFPS());
				}
			}
			return resolved_animation_fps;
		}
	}

	private bool use_GPU_instancing => SystemInfo.supportsInstancing;

	private static Matrix4x4[] TempMatrixArray => _tempMats ?? (_tempMats = new Matrix4x4[128]);

	private static Vector4[] TempColorArray => _tempCols ?? (_tempCols = new Vector4[128]);

	public void InitializeDeferredShell(CreatureData placeholderData, context modelContext, bool no_fog, bool alwaysVisible)
	{
		original = placeholderData;
		model_context = modelContext;
		always_visible = alwaysVisible;
		_deferred_no_fog = no_fog;
		visuals_ready = false;
		limbs_ = new LimbLite[0];
		_renderDataDirty = false;
	}

	public void SetResolvedDataPendingVisuals(CreatureData resolvedData, bool no_fog)
	{
		_deferred_no_fog = no_fog;
		original = resolvedData;
		visuals_ready = false;
		ApplyStoredLocalHeight();
	}

	public void FinishDeferredVisualsReady()
	{
		visuals_ready = true;
		ApplyStoredLocalHeight();
		ReplayDeferredRequests();
	}

	public void ApplyOrStoreLocalHeight(Vector3 localOrigin, float extra = 0f)
	{
		_deferredLocalHeightOrigin = localOrigin;
		_hasDeferredLocalHeight = true;
		_deferredLocalHeightExtra = extra;
		ApplyStoredLocalHeight();
	}

	private void ApplyStoredLocalHeight()
	{
		if (_hasDeferredLocalHeight && original != null)
		{
			base.transform.localPosition = _deferredLocalHeightOrigin + Vector3.up * ((original.height + _deferredLocalHeightExtra) * base.transform.localScale.y);
		}
	}

	private void ReplayDeferredRequests()
	{
		if (_deferredDialogueMouthReservations)
		{
			_deferredDialogueMouthReservations = false;
			BeginDialogueMouthReservations();
		}
		if (_deferredRefreshEyesTexture)
		{
			_deferredRefreshEyesTexture = false;
			TryAssignEyeTexture();
		}
		if (!string.IsNullOrEmpty(_deferredMouthFolder))
		{
			string deferredMouthFolder = _deferredMouthFolder;
			_deferredMouthFolder = null;
			TryAssignMouthTexture(deferredMouthFolder);
		}
		if (_hasDeferredHat)
		{
			InventoryItem item = _deferredHatItem;
			Material mat = _deferredHatMat;
			Action callback = _deferredHatCallback;
			_hasDeferredHat = false;
			_deferredHatItem = null;
			_deferredHatMat = null;
			_deferredHatCallback = null;
			ApplyHat(item, mat, callback);
		}
		if (_hasDeferredArmor)
		{
			InventoryItem item = _deferredArmorItem;
			Material mat = _deferredArmorMat;
			Action callback = _deferredArmorCallback;
			_hasDeferredArmor = false;
			_deferredArmorItem = null;
			_deferredArmorMat = null;
			_deferredArmorCallback = null;
			ApplyArmor(item, mat, callback);
		}
		if (_hasDeferredWeapon)
		{
			InventoryItem item = _deferredWeaponItem;
			Material mat = _deferredWeaponMat;
			Action callback = _deferredWeaponCallback;
			_hasDeferredWeapon = false;
			_deferredWeaponItem = null;
			_deferredWeaponMat = null;
			_deferredWeaponCallback = null;
			ApplyWeapon(item, mat, callback);
		}
		if (_deferredStopAnimation)
		{
			_deferredStopAnimation = false;
			StopAnimation();
		}
		else if (_hasDeferredAnimation)
		{
			float deferredAnimationForcedSpeed = _deferredAnimationForcedSpeed;
			_hasDeferredAnimation = false;
			_deferredAnimationForcedSpeed = -1f;
			StartAnimation(_deferredAnimationIndex, deferredAnimationForcedSpeed);
		}
	}

	private bool GetShadowsEnabledSafe()
	{
		if (GraphicsControl.Instance == null)
		{
			return false;
		}
		return GraphicsControl.Instance.shadows_are_enabled;
	}

	private void ApplyShadowSettings(bool shadowsOn)
	{
		_shadowCastingMode = (shadowsOn ? ShadowCastingMode.On : ShadowCastingMode.Off);
		_receiveShadows = shadowsOn;
		if (render_style == render_styles.gameobject_for_each_limb)
		{
			ApplyShadowSettingsToLimbRenderers();
		}
	}

	private void RefreshShadowSettingsIfNeeded(bool force = false)
	{
		bool shadowsEnabledSafe = GetShadowsEnabledSafe();
		if (force || !_shadowSettingsInitialized || _lastShadowsEnabled != shadowsEnabledSafe)
		{
			_shadowSettingsInitialized = true;
			_lastShadowsEnabled = shadowsEnabledSafe;
			ApplyShadowSettings(shadowsEnabledSafe);
		}
	}

	private void Awake()
	{
		_animationPhaseInitialized = false;
		_accum = 0f;
		_lastAnimEvalTime = Time.time;
		bool shadowsEnabledSafe = GetShadowsEnabledSafe();
		_shadowSettingsInitialized = true;
		_lastShadowsEnabled = shadowsEnabledSafe;
		ApplyShadowSettings(shadowsEnabledSafe);
	}

	private void OnEnable()
	{
		_animationPhaseInitialized = false;
		_accum = 0f;
		_lastAnimEvalTime = Time.time;
		bool shadowsEnabledSafe = GetShadowsEnabledSafe();
		_shadowSettingsInitialized = true;
		_lastShadowsEnabled = shadowsEnabledSafe;
		ApplyShadowSettings(shadowsEnabledSafe);
		if (_pendingBlinkStart && visuals_ready)
		{
			_pendingBlinkStart = false;
			StartBlinking();
		}
	}

	private void OnApplicationPause(bool paused)
	{
		if (!paused)
		{
			_animationPhaseInitialized = false;
			_accum = 0f;
			_lastAnimEvalTime = Time.time;
		}
	}

	private void OnApplicationFocus(bool hasFocus)
	{
		if (hasFocus)
		{
			_animationPhaseInitialized = false;
			_accum = 0f;
			_lastAnimEvalTime = Time.time;
		}
	}

	private void ResetAnimationCadence()
	{
		_animationPhaseInitialized = false;
		_accum = 0f;
		_lastAnimEvalTime = Time.time;
	}

	private void EnsureAnimationPhaseInitialized(float interval)
	{
		if (!_animationPhaseInitialized)
		{
			int instanceID = ((base.gameObject != null) ? base.gameObject.GetInstanceID() : GetInstanceID());
			_animationPhase01 = (float)((instanceID * 20077 + 57) & 0x3FF) / 1024f;
			_accum = _animationPhase01 * interval;
			_animationPhaseInitialized = true;
		}
	}

	private bool IsValidLimbIndex(int idx)
	{
		return idx >= 0 && limbs_ != null && idx < limbs_.Length && limbs_[idx] != null && limbs_[idx].original != null;
	}

	public bool IsMoreOrLessInMainCameraView()
	{
		if (always_visible)
		{
			return true;
		}
		RefreshMainCameraVisibilityCache();
		return _isMoreOrLessVisibleToMainCamera;
	}

	private void RefreshMainCameraVisibilityCache()
	{
		if (_mainCameraVisibilityFrame >= 0 && Time.frameCount - _mainCameraVisibilityFrame < 2)
		{
			return;
		}
		_mainCameraVisibilityFrame = Time.frameCount;
		Camera mainCameraCached = GetMainCameraCached();
		bool isMoreOrLessVisibleToMainCamera = true;
		if (mainCameraCached != null)
		{
			Bounds worldBounds;
			if (FailsCheapDistanceCull(mainCameraCached))
			{
				isMoreOrLessVisibleToMainCamera = false;
			}
			else if (TryBuildApproxWorldBounds(out worldBounds))
			{
				isMoreOrLessVisibleToMainCamera = GeometryUtility.TestPlanesAABB(GetSharedMainCameraFrustumPlanes(mainCameraCached), worldBounds);
			}
		}
		_isMoreOrLessVisibleToMainCamera = isMoreOrLessVisibleToMainCamera;
	}

	private bool FailsCheapDistanceCull(Camera cam)
	{
		if (cam == null)
		{
			return false;
		}
		EnsureCachedBounds();
		float cachedWorldBoundsRadius = GetCachedWorldBoundsRadius();
		Vector3 vector = base.transform.TransformPoint(_cachedLocalBoundsCenter) - cam.transform.position;
		float num = cachedWorldBoundsRadius + cam.farClipPlane + 3f;
		return vector.sqrMagnitude > num * num;
	}

	private static Camera GetMainCameraCached()
	{
		if (_cachedMainCameraFrame == Time.frameCount)
		{
			return _cachedMainCamera;
		}
		_cachedMainCameraFrame = Time.frameCount;
		if (_cachedMainCamera != null && _cachedMainCamera.isActiveAndEnabled && _cachedMainCamera.CompareTag("MainCamera"))
		{
			return _cachedMainCamera;
		}
		_cachedMainCamera = Camera.main;
		return _cachedMainCamera;
	}

	private static Plane[] GetSharedMainCameraFrustumPlanes(Camera cam)
	{
		if (_sharedMainCameraFrustumFrame != Time.frameCount)
		{
			GeometryUtility.CalculateFrustumPlanes(cam, _sharedMainCameraFrustumPlanes);
			_sharedMainCameraFrustumFrame = Time.frameCount;
		}
		return _sharedMainCameraFrustumPlanes;
	}

	private bool TryBuildApproxWorldBounds(out Bounds worldBounds)
	{
		worldBounds = default(Bounds);
		if (limbs_ == null || limbs_.Length == 0)
		{
			return false;
		}
		EnsureCachedBounds();
		float cachedWorldBoundsRadius = GetCachedWorldBoundsRadius();
		worldBounds = new Bounds(base.transform.TransformPoint(_cachedLocalBoundsCenter), Vector3.one * (cachedWorldBoundsRadius * 2f));
		return true;
	}

	private void EnsureCachedBounds()
	{
		if (!_cachedBoundsValid)
		{
			RecalculateCachedBounds();
		}
	}

	private void RecalculateCachedBounds()
	{
		_cachedBoundsValid = false;
		_cachedLocalBoundsCenter = Vector3.zero;
		_cachedLocalBoundsRadius = 0.75f;
		if (limbs_ == null || limbs_.Length == 0)
		{
			return;
		}
		bool flag = false;
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		float num = 0.15f;
		for (int i = 0; i < limbs_.Length; i++)
		{
			LimbLite limbLite = limbs_[i];
			if (limbLite == null || limbLite.original == null)
			{
				continue;
			}
			Vector3 vector3 = limbLite.transform_position + limbLite.transform_rotation * limbLite.visual_transform_localPosition;
			if (flag)
			{
				vector = Vector3.Min(vector, vector3);
				vector2 = Vector3.Max(vector2, vector3);
			}
			else
			{
				vector = vector3;
				vector2 = vector3;
			}
			Vector3 visual_transform_localScale = limbLite.visual_transform_localScale;
			float num2 = Mathf.Max(Mathf.Abs(visual_transform_localScale.x), Mathf.Abs(visual_transform_localScale.y), Mathf.Abs(visual_transform_localScale.z));
			num = Mathf.Max(num2 * 0.65f, num);
			if (limbLite.original.has_dummy)
			{
				Vector3 vector4 = limbLite.dummy_transform_position + limbLite.dummy_transform_rotation * limbLite.dummy_visual_transform_localPosition;
				vector = Vector3.Min(vector, vector4);
				vector2 = Vector3.Max(vector2, vector4);
			}
			flag = true;
		}
		if (flag)
		{
			Vector3 vector5 = (vector2 - vector) * 0.5f;
			_cachedLocalBoundsCenter = vector + vector5;
			_cachedBoundsValid = true;
			_cachedLocalBoundsRadius = num + vector5.magnitude * 1.35f + 0.35f;
		}
	}

	private float GetCachedWorldBoundsRadius()
	{
		Vector3 lossyScale = base.transform.lossyScale;
		float num = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Max(Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
		if (!LiteModelUtils.IsFinite(num) || num <= 0f)
		{
			num = 1f;
		}
		return Mathf.Max(_cachedLocalBoundsRadius * num, 0.1f);
	}

	private void MarkRenderDataDirty()
	{
		_renderDataDirty = true;
	}

	private void EnsureRenderDataUpToDate()
	{
		if (_renderDataDirty)
		{
			RebuildRenderData();
			_renderDataDirty = false;
		}
	}

	private void EnsureVisibilityArray()
	{
		if (limbs_ == null || (_limbVisible != null && _limbVisible.Length == limbs_.Length))
		{
			return;
		}
		_limbVisible = new bool[limbs_.Length];
		for (int i = 0; i < _limbVisible.Length; i++)
		{
			_limbVisible[i] = true;
		}
	}

	public void OnDestroy()
	{
		if (original != null && original.n_LITE_instances > 0)
		{
			original.n_LITE_instances--;
		}
		if (blink != null)
		{
			StopCoroutine(blink);
		}
		DisableAllSlashEffects();
		EndDialogueMouthReservations();
		for (int i = 0; i < _batchList.Count; i++)
		{
			if (_batchList[i].token != null)
			{
				Object.Destroy(_batchList[i].token);
			}
		}
		ReleaseLimbGOTokens();
		if (limbs_ != null)
		{
			for (int j = 0; j < limbs_.Length; j++)
			{
				LimbLite.Return(limbs_[j]);
			}
		}
	}

	private static bool IsNoneTex(string t)
	{
		return string.IsNullOrEmpty(t) || t == "None";
	}

	private string GetTexturePathForLimb(LimbLite limb)
	{
		string textureName = limb.original.textureName;
		if (IsNoneTex(textureName))
		{
			return null;
		}
		return ((limb.original.compName == "eyes") ? "Assets/Models/CreatureTextures/Eyes/" : ((limb.original.compName == "mouth") ? "Assets/Models/CreatureTextures/Mouths/" : "Assets/Models/CreatureTextures/Skins/")) + textureName + ".png";
	}

	private void EnsureBatchTextureRequested(RenderBatch batch)
	{
		if (batch == null || ResourceControl.Instance == null)
		{
			return;
		}
		string capturedPath = batch.desiredTexturePath;
		if (string.IsNullOrEmpty(capturedPath) || (batch.texture != null && batch.loadedTexturePath == capturedPath) || batch.inFlightTexturePath == capturedPath)
		{
			return;
		}
		if (batch.token == null)
		{
			batch.token = ScriptableObject.CreateInstance<TextureToken>();
		}
		batch.inFlightTexturePath = capturedPath;
		ResourceControl.Instance.LoadTextureAsset(capturedPath, batch.token, delegate(Texture2D loaded)
		{
			if (batch == null || batch.desiredTexturePath != capturedPath)
			{
				return;
			}
			batch.inFlightTexturePath = null;
			if (loaded != null)
			{
				batch.texture = loaded;
				batch.loadedTexturePath = capturedPath;
			}
			else if (batch.texture == null)
			{
				batch.texture = ResourceControl.Instance.white_tex;
			}
		}, delegate
		{
			if (batch == null || batch.desiredTexturePath != capturedPath)
			{
				return;
			}
			batch.inFlightTexturePath = null;
			if (batch.texture == null)
			{
				batch.texture = ResourceControl.Instance.white_tex;
			}
		});
	}

	private void CacheDecorativeBatches()
	{
		_mouthBatch = null;
		_eyesBatch = null;
		for (int i = 0; i < _batchList.Count; i++)
		{
			RenderBatch renderBatch = _batchList[i];
			if (renderBatch == null || renderBatch.instances == null || renderBatch.instances.Count == 0)
			{
				continue;
			}
			bool flag = false;
			bool flag2 = false;
			for (int j = 0; j < renderBatch.instances.Count; j++)
			{
				flag |= renderBatch.instances[j].isEyes;
				flag2 |= renderBatch.instances[j].isMouth;
			}
			if (flag2 && _mouthBatch == null)
			{
				_mouthBatch = renderBatch;
			}
			if (flag && _eyesBatch == null)
			{
				_eyesBatch = renderBatch;
			}
			if (_mouthBatch != null && _eyesBatch != null)
			{
				break;
			}
		}
	}

	private int FindMouthLimbIndex()
	{
		if (IsValidLimbIndex(mouth_limb_index) && limbs_[mouth_limb_index].original.compName == "mouth")
		{
			return mouth_limb_index;
		}
		return LiteModelUtils.FindMouthLimbIndex(limbs_);
	}

	private string BuildMouthPath(string mouth_folder)
	{
		if (string.IsNullOrEmpty(mouth_folder))
		{
			return null;
		}
		int num = FindMouthLimbIndex();
		if (num < 0)
		{
			return null;
		}
		string textureName = limbs_[num].original.textureName;
		if (IsNoneTex(textureName))
		{
			return null;
		}
		return "Assets/Models/CreatureTextures/" + mouth_folder + "/" + textureName + ".png";
	}

	public void BeginDialogueMouthReservations()
	{
		if (!visuals_ready)
		{
			_deferredDialogueMouthReservations = true;
			return;
		}
		_mouthReserveRefCount++;
		if (_mouthReserveRefCount >= 2)
		{
			return;
		}
		_mouthReserveTokens.Clear();
		if (ResourceControl.Instance == null)
		{
			return;
		}
		string[] array = new string[3] { "Mouths", "Mouths2", "Mouths-closed" };
		for (int i = 0; i < array.Length; i++)
		{
			string text = BuildMouthPath(array[i]);
			if (!string.IsNullOrEmpty(text))
			{
				TextureToken textureToken = ScriptableObject.CreateInstance<TextureToken>();
				_mouthReserveTokens.Add(textureToken);
				ResourceControl.Instance.LoadTextureAsset(text, textureToken, delegate
				{
				}, delegate
				{
				});
			}
		}
	}

	public void EndDialogueMouthReservations()
	{
		if (_mouthReserveRefCount < 1)
		{
			return;
		}
		_mouthReserveRefCount--;
		if (_mouthReserveRefCount != 0)
		{
			return;
		}
		for (int i = 0; i < _mouthReserveTokens.Count; i++)
		{
			if (_mouthReserveTokens[i] != null)
			{
				Object.Destroy(_mouthReserveTokens[i]);
			}
		}
		_mouthReserveTokens.Clear();
	}

	private void EnsureLimbRoot()
	{
		if (_limbRoot != null)
		{
			return;
		}
		Transform transform = base.transform.Find("__LiteModel_Limbs");
		if (transform != null)
		{
			_limbRoot = transform;
			return;
		}
		GameObject gameObject = new GameObject("__LiteModel_Limbs");
		gameObject.transform.SetParent(base.transform, false);
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = Vector3.one;
		_limbRoot = gameObject.transform;
	}

	private void DestroyLimbGOsIfAny()
	{
		ReleaseLimbGOTokens();
		if (_limbRoot != null)
		{
			Object.Destroy(_limbRoot.gameObject);
			_limbRoot = null;
		}
		else
		{
			if (_limbGOs != null)
			{
				for (int i = 0; i < _limbGOs.Length; i++)
				{
					if (_limbGOs[i] != null && _limbGOs[i].go != null)
					{
						Object.Destroy(_limbGOs[i].go);
					}
				}
			}
			if (_dummyLimbGOs != null)
			{
				for (int j = 0; j < _dummyLimbGOs.Length; j++)
				{
					if (_dummyLimbGOs[j] != null && _dummyLimbGOs[j].go != null)
					{
						Object.Destroy(_dummyLimbGOs[j].go);
					}
				}
			}
		}
		_limbGOs = null;
		_dummyLimbGOs = null;
		_eyesIndices.Clear();
		_lastSpecialActiveGO = false;
	}

	private void ReleaseLimbGOTokens()
	{
		if (_limbGOs != null)
		{
			for (int i = 0; i < _limbGOs.Length; i++)
			{
				if (_limbGOs[i] != null && _limbGOs[i].token != null)
				{
					Object.Destroy(_limbGOs[i].token);
				}
			}
		}
		if (_dummyLimbGOs != null)
		{
			for (int j = 0; j < _dummyLimbGOs.Length; j++)
			{
				if (_dummyLimbGOs[j] != null && _dummyLimbGOs[j].token != null)
				{
					Object.Destroy(_dummyLimbGOs[j].token);
				}
			}
		}
	}

	private LimbGO EnsureLimbGO(ref LimbGO slot, int limbIndex, bool isDummy, bool isEyes, bool isMouth, Mesh mesh, Material mat, string texPath, string nameSuffix)
	{
		if (slot == null)
		{
			slot = new LimbGO();
		}
		slot.limbIndex = limbIndex;
		slot.isDummy = isDummy;
		slot.isEyes = isEyes;
		slot.isMouth = isMouth;
		if (slot.baseMaterial != mat)
		{
			slot.baseMaterial = mat;
		}
		if (slot.desiredTexturePath != texPath)
		{
			slot.desiredTexturePath = texPath;
			slot.mpbDirty = true;
		}
		if (slot.go == null)
		{
			EnsureLimbRoot();
			slot.go = new GameObject("limb_" + limbIndex.ToString() + nameSuffix);
			slot.tr = slot.go.transform;
			slot.tr.SetParent(_limbRoot, false);
			slot.tr.localPosition = Vector3.zero;
			slot.tr.localRotation = Quaternion.identity;
			slot.tr.localScale = Vector3.one;
			slot.mf = slot.go.AddComponent<MeshFilter>();
			slot.mr = slot.go.AddComponent<MeshRenderer>();
			slot.mr.shadowCastingMode = _shadowCastingMode;
			slot.mr.receiveShadows = _receiveShadows;
			slot.mr.enabled = true;
			slot.lastEnabled = true;
			slot.specialModeApplied = false;
			slot.mpbDirty = true;
		}
		if (slot.mf != null && slot.mf.sharedMesh != mesh)
		{
			slot.mf.sharedMesh = mesh;
		}
		if (slot.mr != null)
		{
			if (slot.mr.sharedMaterial != mat)
			{
				slot.mr.sharedMaterial = mat;
			}
			slot.currentMaterial = mat;
			if (!slot.mr.enabled)
			{
				slot.mr.enabled = true;
				slot.lastEnabled = true;
			}
		}
		EnsureLimbTextureRequested(slot);
		return slot;
	}

	private void EnsureLimbTextureRequested(LimbGO limbGO)
	{
		if (limbGO == null || ResourceControl.Instance == null)
		{
			return;
		}
		string capturedPath = limbGO.desiredTexturePath;
		if (string.IsNullOrEmpty(capturedPath) || (limbGO.texture != null && limbGO.loadedTexturePath == capturedPath) || limbGO.inFlightTexturePath == capturedPath)
		{
			return;
		}
		if (limbGO.token == null)
		{
			limbGO.token = ScriptableObject.CreateInstance<TextureToken>();
		}
		limbGO.inFlightTexturePath = capturedPath;
		ResourceControl.Instance.LoadTextureAsset(capturedPath, limbGO.token, delegate(Texture2D loaded)
		{
			if (limbGO == null || limbGO.desiredTexturePath != capturedPath)
			{
				return;
			}
			limbGO.inFlightTexturePath = null;
			if (loaded != null)
			{
				limbGO.texture = loaded;
				limbGO.loadedTexturePath = capturedPath;
			}
			else if (limbGO.texture == null)
			{
				limbGO.texture = ResourceControl.Instance.white_tex;
			}
			limbGO.mpbDirty = true;
			if (render_style == render_styles.gameobject_for_each_limb && _specialMaterial == null)
			{
				ApplyLimbGOPropertyBlockIfNeeded(limbGO);
			}
		}, delegate
		{
			if (limbGO == null || limbGO.desiredTexturePath != capturedPath)
			{
				return;
			}
			limbGO.inFlightTexturePath = null;
			if (limbGO.texture == null)
			{
				limbGO.texture = ResourceControl.Instance.white_tex;
			}
			limbGO.mpbDirty = true;
			if (render_style == render_styles.gameobject_for_each_limb && _specialMaterial == null)
			{
				ApplyLimbGOPropertyBlockIfNeeded(limbGO);
			}
		});
	}

	private Texture2D GetFallbackWhite()
	{
		if (ResourceControl.Instance != null && ResourceControl.Instance.white_tex != null)
		{
			return ResourceControl.Instance.white_tex;
		}
		return Texture2D.whiteTexture;
	}

	private void ApplyLimbGOPropertyBlockIfNeeded(LimbGO limbGO)
	{
		if (limbGO == null || limbGO.mr == null || _specialMaterial != null || limbs_ == null || limbGO.limbIndex < 0 || limbGO.limbIndex >= limbs_.Length)
		{
			return;
		}
		LimbLite limbLite = limbs_[limbGO.limbIndex];
		if (limbLite == null || limbLite.original == null)
		{
			return;
		}
		Texture2D texture2D = GetFallbackWhite();
		if (limbGO.texture != null)
		{
			texture2D = limbGO.texture;
		}
		Vector4 vector = ((limbGO.isEyes || limbGO.isMouth) ? Color.white : limbLite.original.cube_color);
		if (!limbGO.mpbDirty && limbGO.lastAppliedTexture == texture2D && limbGO.lastAppliedColor == vector)
		{
			return;
		}
		limbGO.mpb.Clear();
		limbGO.mpb.SetTexture(_MainTexID, texture2D);
		limbGO.mpb.SetVector(_ColorID, vector);
		limbGO.mr.SetPropertyBlock(limbGO.mpb);
		limbGO.lastAppliedTexture = texture2D;
		limbGO.lastAppliedColor = vector;
		limbGO.mpbDirty = false;
		limbGO.specialModeApplied = false;
	}

	private void ApplyShadowSettingsToLimbRenderers()
	{
		if (_limbGOs != null)
		{
			for (int i = 0; i < _limbGOs.Length; i++)
			{
				if (_limbGOs[i] != null && _limbGOs[i].mr != null)
				{
					_limbGOs[i].mr.shadowCastingMode = _shadowCastingMode;
					_limbGOs[i].mr.receiveShadows = _receiveShadows;
				}
			}
		}
		if (_dummyLimbGOs != null)
		{
			for (int j = 0; j < _dummyLimbGOs.Length; j++)
			{
				if (_dummyLimbGOs[j] != null && _dummyLimbGOs[j].mr != null)
				{
					_dummyLimbGOs[j].mr.shadowCastingMode = _shadowCastingMode;
					_dummyLimbGOs[j].mr.receiveShadows = _receiveShadows;
				}
			}
		}
	}

	public void CreateMeshClones(bool no_fog)
	{
		_batches.Clear();
		_batchList.Clear();
		_mouthBatch = null;
		_eyesBatch = null;
		if (limbs_ == null || limbs_.Length == 0)
		{
			return;
		}
		_limbVisible = new bool[limbs_.Length];
		for (int j = 0; j < _limbVisible.Length; j++)
		{
			_limbVisible[j] = true;
		}
		Material limbMat;
		Material decorMat;
		ResolveCloneMaterials(no_fog, out limbMat, out decorMat);
		if (render_style != render_styles.gameobject_for_each_limb)
		{
			DestroyLimbGOsIfAny();
			for (int i = 0; i < limbs_.Length; i++)
			{
				LimbLite limbLite = limbs_[i];
				if (limbLite != null && limbLite.original != null)
				{
					bool isEyes = limbLite.original.compName == "eyes";
					bool isMouth = limbLite.original.compName == "mouth";
					Mesh mesh = ((isEyes || isMouth) ? CreatureMorpher.Instance.decorative_mesh : CreatureMorpher.Instance.limb_mesh);
					Material mat = ((isEyes || isMouth) ? decorMat : limbMat);
					string texturePathForLimb = GetTexturePathForLimb(limbLite);
					AddInstanceToBatch(i, false, isEyes, isMouth, mesh, mat, texturePathForLimb);
					if (limbLite.original.has_dummy)
					{
						if (isEyes)
						{
							mesh = CreatureMorpher.Instance.decorative_mesh_dummy;
						}
						AddInstanceToBatch(i, true, isEyes, isMouth, mesh, mat, texturePathForLimb);
					}
				}
			}
			CacheDecorativeBatches();
			for (int k = 0; k < _batchList.Count; k++)
			{
				EnsureBatchTextureRequested(_batchList[k]);
			}
		}
		else
		{
			if (_limbGOs == null || _limbGOs.Length != limbs_.Length)
			{
				DestroyLimbGOsIfAny();
				_limbGOs = new LimbGO[limbs_.Length];
				_dummyLimbGOs = new LimbGO[limbs_.Length];
			}
			else
			{
				EnsureLimbRoot();
			}
			_eyesIndices.Clear();
			for (int i = 0; i < limbs_.Length; i++)
			{
				LimbLite limbLite = limbs_[i];
				if (limbLite != null && limbLite.original != null)
				{
					bool isEyes = limbLite.original.compName == "eyes";
					bool isMouth = limbLite.original.compName == "mouth";
					if (isEyes)
					{
						_eyesIndices.Add(i);
					}
					Mesh mesh = ((isEyes || isMouth) ? CreatureMorpher.Instance.decorative_mesh : CreatureMorpher.Instance.limb_mesh);
					Material mat = ((isEyes || isMouth) ? decorMat : limbMat);
					string texturePathForLimb = GetTexturePathForLimb(limbLite);
					EnsureLimbGO(ref _limbGOs[i], i, false, isEyes, isMouth, mesh, mat, texturePathForLimb, "");
					if (limbLite.original.has_dummy)
					{
						if (isEyes)
						{
							mesh = CreatureMorpher.Instance.decorative_mesh_dummy;
						}
						EnsureLimbGO(ref _dummyLimbGOs[i], i, true, isEyes, isMouth, mesh, mat, texturePathForLimb, "_dummy");
					}
					else if (_dummyLimbGOs[i] != null && _dummyLimbGOs[i].go != null)
					{
						if (_dummyLimbGOs[i].token != null)
						{
							Object.Destroy(_dummyLimbGOs[i].token);
						}
						Object.Destroy(_dummyLimbGOs[i].go);
						_dummyLimbGOs[i] = null;
					}
				}
			}
		}
		EnsureRenderDataUpToDate();
	}

	private void ResetMeshCloneBuildState()
	{
		_batches.Clear();
		_batchList.Clear();
		_mouthBatch = null;
		_eyesBatch = null;
		if (limbs_ != null && limbs_.Length != 0)
		{
			_limbVisible = new bool[limbs_.Length];
			for (int i = 0; i < _limbVisible.Length; i++)
			{
				_limbVisible[i] = true;
			}
		}
	}

	private void ResolveCloneMaterials(bool no_fog, out Material limbMat, out Material decorMat)
	{
		if (SystemInfo.supportsInstancing)
		{
			if (no_fog)
			{
				limbMat = CreatureMorpher.Instance.limb_material_NOFOG_INSTANCING;
				decorMat = CreatureMorpher.Instance.decorative_material_NOFOG_INSTANCING;
			}
			else
			{
				limbMat = CreatureMorpher.Instance.limb_material_INSTANCING;
				decorMat = CreatureMorpher.Instance.decorative_material_INSTANCING;
			}
		}
		else if (no_fog)
		{
			limbMat = CreatureMorpher.Instance.limb_material_NOFOG;
			decorMat = CreatureMorpher.Instance.decorative_material_NOFOG;
		}
		else
		{
			limbMat = CreatureMorpher.Instance.limb_material;
			decorMat = CreatureMorpher.Instance.decorative_material;
		}
	}

	public IEnumerator CreateMeshClonesTimeSliced(bool no_fog, Func<bool> overBudget, Func<bool> isCancelled, Action onYielded)
	{
		ResetMeshCloneBuildState();
		if (limbs_ == null || limbs_.Length == 0)
		{
			yield break;
		}
		Material limbMat;
		Material decorMat;
		ResolveCloneMaterials(no_fog, out limbMat, out decorMat);
		if (render_style != render_styles.gameobject_for_each_limb)
		{
			DestroyLimbGOsIfAny();
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (isCancelled != null && isCancelled())
				{
					yield break;
				}
				LimbLite limbLite = limbs_[i];
				if (limbLite != null && limbLite.original != null)
				{
					bool isEyes = limbLite.original.compName == "eyes";
					bool isMouth = limbLite.original.compName == "mouth";
					Mesh mesh = ((isEyes || isMouth) ? CreatureMorpher.Instance.decorative_mesh : CreatureMorpher.Instance.limb_mesh);
					Material mat = ((isEyes || isMouth) ? decorMat : limbMat);
					string texturePathForLimb = GetTexturePathForLimb(limbLite);
					AddInstanceToBatch(i, false, isEyes, isMouth, mesh, mat, texturePathForLimb);
					if (limbLite.original.has_dummy)
					{
						if (isEyes)
						{
							mesh = CreatureMorpher.Instance.decorative_mesh_dummy;
						}
						AddInstanceToBatch(i, true, isEyes, isMouth, mesh, mat, texturePathForLimb);
					}
					if (overBudget != null && overBudget())
					{
						yield return null;
						if (isCancelled != null && isCancelled())
						{
							yield break;
						}
						if (onYielded != null)
						{
							onYielded();
						}
					}
				}
			}
			CacheDecorativeBatches();
			for (int k = 0; k < _batchList.Count; k++)
			{
				if (isCancelled != null && isCancelled())
				{
					yield break;
				}
				EnsureBatchTextureRequested(_batchList[k]);
				if (overBudget != null && overBudget())
				{
					yield return null;
					if (isCancelled != null && isCancelled())
					{
						yield break;
					}
					if (onYielded != null)
					{
						onYielded();
					}
				}
			}
			yield return RebuildDrawMeshRenderDataTimeSliced(overBudget, isCancelled, onYielded);
		}
		else
		{
			if (_limbGOs == null || _limbGOs.Length != limbs_.Length)
			{
				DestroyLimbGOsIfAny();
				_limbGOs = new LimbGO[limbs_.Length];
				_dummyLimbGOs = new LimbGO[limbs_.Length];
			}
			else
			{
				EnsureLimbRoot();
			}
			_eyesIndices.Clear();
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (isCancelled != null && isCancelled())
				{
					yield break;
				}
				LimbLite limbLite = limbs_[i];
				if (limbLite != null && limbLite.original != null)
				{
					bool isEyes = limbLite.original.compName == "eyes";
					bool isMouth = limbLite.original.compName == "mouth";
					if (isEyes)
					{
						_eyesIndices.Add(i);
					}
					Mesh mesh = ((isEyes || isMouth) ? CreatureMorpher.Instance.decorative_mesh : CreatureMorpher.Instance.limb_mesh);
					Material mat = ((isEyes || isMouth) ? decorMat : limbMat);
					string texturePathForLimb = GetTexturePathForLimb(limbLite);
					EnsureLimbGO(ref _limbGOs[i], i, false, isEyes, isMouth, mesh, mat, texturePathForLimb, "");
					if (limbLite.original.has_dummy)
					{
						if (isEyes)
						{
							mesh = CreatureMorpher.Instance.decorative_mesh_dummy;
						}
						EnsureLimbGO(ref _dummyLimbGOs[i], i, true, isEyes, isMouth, mesh, mat, texturePathForLimb, "_dummy");
					}
					else if (_dummyLimbGOs[i] != null && _dummyLimbGOs[i].go != null)
					{
						if (_dummyLimbGOs[i].token != null)
						{
							Object.Destroy(_dummyLimbGOs[i].token);
						}
						Object.Destroy(_dummyLimbGOs[i].go);
						_dummyLimbGOs[i] = null;
					}
					if (overBudget != null && overBudget())
					{
						yield return null;
						if (isCancelled != null && isCancelled())
						{
							yield break;
						}
						if (onYielded != null)
						{
							onYielded();
						}
					}
				}
			}
			yield return RebuildLimbGameObjectsTimeSliced(overBudget, isCancelled, onYielded);
		}
		_renderDataDirty = false;
	}

	private IEnumerator RebuildDrawMeshRenderDataTimeSliced(Func<bool> overBudget, Func<bool> isCancelled, Action onYielded)
	{
		if (limbs_ == null)
		{
			yield break;
		}
		EnsureVisibilityArray();
		for (int i = 0; i < _batchList.Count; i++)
		{
			if (isCancelled != null && isCancelled())
			{
				yield break;
			}
			RenderBatch batch = _batchList[i];
			batch.localMatrices.Clear();
			batch.colors.Clear();
			for (int k = 0; k < batch.instances.Count; k++)
			{
				InstanceRef instanceRef = batch.instances[k];
				if (instanceRef.limbIndex >= 0 && instanceRef.limbIndex < limbs_.Length && _limbVisible[instanceRef.limbIndex] && !((instanceRef.isEyes || instanceRef.isMouth) && _specialMaterial != null) && !(instanceRef.isEyes && !_eyesVisible))
				{
					LimbLite limbLite = limbs_[instanceRef.limbIndex];
					if (limbLite != null && limbLite.original != null && (!instanceRef.isDummy || limbLite.original.has_dummy))
					{
						Vector3 s = limbLite.visual_transform_localScale;
						Quaternion quaternion = (instanceRef.isDummy ? limbLite.dummy_transform_rotation : limbLite.transform_rotation);
						Vector3 vector = (instanceRef.isDummy ? limbLite.dummy_transform_position : limbLite.transform_position);
						Vector3 vector2 = (instanceRef.isDummy ? limbLite.dummy_visual_transform_localPosition : limbLite.visual_transform_localPosition);
						batch.localMatrices.Add(Matrix4x4.TRS(vector + quaternion * vector2, LiteModelUtils.SafeQuaternion(quaternion), s));
						batch.colors.Add((instanceRef.isEyes || instanceRef.isMouth) ? Color.white : limbLite.original.cube_color);
						if (overBudget != null && overBudget())
						{
							yield return null;
							if (isCancelled != null && isCancelled())
							{
								yield break;
							}
							if (onYielded != null)
							{
								onYielded();
							}
						}
					}
				}
			}
		}
	}

	private IEnumerator RebuildLimbGameObjectsTimeSliced(Func<bool> overBudget, Func<bool> isCancelled, Action onYielded)
	{
		if (limbs_ == null || limbs_.Length == 0 || _limbGOs == null || _limbGOs.Length != limbs_.Length)
		{
			yield break;
		}
		EnsureVisibilityArray();
		bool specialActive = _specialMaterial != null;
		if (!specialActive && _lastSpecialActiveGO)
		{
			if (_limbGOs != null)
			{
				for (int j = 0; j < _limbGOs.Length; j++)
				{
					if (_limbGOs[j] != null)
					{
						_limbGOs[j].mpbDirty = true;
					}
				}
			}
			if (_dummyLimbGOs != null)
			{
				for (int k = 0; k < _dummyLimbGOs.Length; k++)
				{
					if (_dummyLimbGOs[k] != null)
					{
						_dummyLimbGOs[k].mpbDirty = true;
					}
				}
			}
		}
		_lastSpecialActiveGO = specialActive;
		for (int i = 0; i < limbs_.Length; i++)
		{
			if (isCancelled != null && isCancelled())
			{
				yield break;
			}
			LimbLite limbLite = limbs_[i];
			if (limbLite != null && limbLite.original != null)
			{
				UpdateLimbGO(_limbGOs[i], i, specialActive, limbLite.transform_position, limbLite.transform_rotation, limbLite.visual_transform_localPosition, limbLite.visual_transform_localScale);
				if (limbLite.original.has_dummy && _dummyLimbGOs != null)
				{
					UpdateLimbGO(_dummyLimbGOs[i], i, specialActive, limbLite.dummy_transform_position, limbLite.dummy_transform_rotation, limbLite.dummy_visual_transform_localPosition, limbLite.visual_transform_localScale);
				}
				if (overBudget != null && overBudget())
				{
					yield return null;
					if (isCancelled != null && isCancelled())
					{
						yield break;
					}
					if (onYielded != null)
					{
						onYielded();
					}
				}
			}
		}
	}

	private void AddInstanceToBatch(int limbIndex, bool isDummy, bool isEyes, bool isMouth, Mesh mesh, Material mat, string texPath)
	{
		BatchKey key = new BatchKey
		{
			mesh = mesh,
			material = mat,
			texturePath = texPath
		};
		RenderBatch value;
		if (!_batches.TryGetValue(key, out value))
		{
			value = new RenderBatch();
			value.key = key;
			value.desiredTexturePath = texPath;
			value.loadedTexturePath = null;
			value.inFlightTexturePath = null;
			value.texture = null;
			_batches.Add(key, value);
			_batchList.Add(value);
		}
		value.instances.Add(new InstanceRef
		{
			limbIndex = limbIndex,
			isDummy = isDummy,
			isEyes = isEyes,
			isMouth = isMouth
		});
	}

	public void SetTorsoActive(bool state)
	{
		if (limbs_ == null)
		{
			return;
		}
		EnsureVisibilityArray();
		for (int i = 0; i < limbs_.Length; i++)
		{
			if (limbs_[i] != null && limbs_[i].original != null && limbs_[i].original.compName == "torso")
			{
				_limbVisible[i] = state;
			}
		}
		_renderDataDirty = true;
	}

	public void SetEarsActive(bool state)
	{
		if (limbs_ == null)
		{
			return;
		}
		EnsureVisibilityArray();
		for (int i = 0; i < limbs_.Length; i++)
		{
			if (limbs_[i] != null && limbs_[i].original != null && limbs_[i].original.hide_on_wear_hat)
			{
				_limbVisible[i] = state;
			}
		}
		_renderDataDirty = true;
	}

	public void StartBlinking()
	{
		if (base.isActiveAndEnabled && base.gameObject.activeInHierarchy)
		{
			if (limbs_ == null)
			{
				return;
			}
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (limbs_[i] != null && limbs_[i].original != null && limbs_[i].original.compName == "eyes")
				{
					_pendingBlinkStart = false;
					if (blink != null)
					{
						StopCoroutine(blink);
					}
					blink = CreatureBlinkCoroutine();
					StartCoroutine(blink);
					break;
				}
			}
			return;
		}
		_pendingBlinkStart = true;
	}

	private void SetEyesVisibleFast(bool visible)
	{
		_eyesVisible = visible;
		if (render_style != render_styles.gameobject_for_each_limb)
		{
			return;
		}
		EnsureVisibilityArray();
		bool flag = _specialMaterial != null;
		if (_eyesIndices.Count == 0 && limbs_ != null)
		{
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (limbs_[i] != null && limbs_[i].original != null && limbs_[i].original.compName == "eyes")
				{
					_eyesIndices.Add(i);
				}
			}
		}
		for (int j = 0; j < _eyesIndices.Count; j++)
		{
			int num = _eyesIndices[j];
			if (num >= 0 && _limbVisible != null && num < _limbVisible.Length && !_limbVisible[num])
			{
				continue;
			}
			bool flag2 = !flag && visible;
			if (flag2 && _limbVisible != null)
			{
				flag2 = _limbVisible[num];
			}
			if (num >= 0 && _limbGOs != null && num < _limbGOs.Length)
			{
				LimbGO limbGO = _limbGOs[num];
				if (limbGO != null && limbGO.mr != null && flag2 != limbGO.mr.enabled)
				{
					limbGO.mr.enabled = flag2;
					limbGO.lastEnabled = flag2;
				}
			}
			if (num >= 0 && _dummyLimbGOs != null && num < _dummyLimbGOs.Length)
			{
				LimbGO limbGO2 = _dummyLimbGOs[num];
				if (limbGO2 != null && limbGO2.mr != null && flag2 != limbGO2.mr.enabled)
				{
					limbGO2.mr.enabled = flag2;
					limbGO2.lastEnabled = flag2;
				}
			}
		}
	}

	private IEnumerator CreatureBlinkCoroutine()
	{
		while (true)
		{
			SetEyesVisibleFast(true);
			yield return new WaitForSeconds(1.5f);
			SetEyesVisibleFast(false);
			yield return new WaitForSeconds(0.1f);
			SetEyesVisibleFast(true);
			yield return new WaitForSeconds(0.5f);
			SetEyesVisibleFast(false);
			yield return new WaitForSeconds(0.07f);
			SetEyesVisibleFast(true);
			yield return new WaitForSeconds(Random.Range(-0.2f, 0.2f) + 2.2f);
			SetEyesVisibleFast(false);
			yield return new WaitForSeconds(0.1f);
			SetEyesVisibleFast(true);
			yield return new WaitForSeconds(0.1f);
			SetEyesVisibleFast(false);
			yield return new WaitForSeconds(0.1f);
		}
	}

	public void TryAssignEyeTexture()
	{
		if (!visuals_ready)
		{
			_deferredRefreshEyesTexture = true;
			return;
		}
		if (render_style == render_styles.gameobject_for_each_limb)
		{
			if (_limbGOs == null)
			{
				return;
			}
			for (int i = 0; i < _eyesIndices.Count; i++)
			{
				int num = _eyesIndices[i];
				if (num >= 0)
				{
					if (num < _limbGOs.Length)
					{
						EnsureLimbTextureRequested(_limbGOs[num]);
					}
					if (_dummyLimbGOs != null && num < _dummyLimbGOs.Length)
					{
						EnsureLimbTextureRequested(_dummyLimbGOs[num]);
					}
				}
			}
		}
		else
		{
			for (int j = 0; j < _batchList.Count; j++)
			{
				EnsureBatchTextureRequested(_batchList[j]);
			}
		}
	}

	public void TryAssignMouthTexture(string mouth_folder)
	{
		if (string.IsNullOrEmpty(mouth_folder))
		{
			return;
		}
		if (!visuals_ready)
		{
			_deferredMouthFolder = mouth_folder;
			return;
		}
		if (limbs_ == null || limbs_.Length == 0)
		{
			return;
		}
		if (render_style != render_styles.gameobject_for_each_limb)
		{
			if (_batchList == null || _batchList.Count == 0)
			{
				return;
			}
			if (_mouthBatch == null)
			{
				CacheDecorativeBatches();
				if (_mouthBatch == null)
				{
					return;
				}
			}
		}
		int num = FindMouthLimbIndex();
		if (num < 0)
		{
			return;
		}
		string textureName = limbs_[num].original.textureName;
		if (IsNoneTex(textureName))
		{
			return;
		}
		string text = "Assets/Models/CreatureTextures/" + mouth_folder + "/" + textureName + ".png";
		if (render_style == render_styles.gameobject_for_each_limb)
		{
			if (_limbGOs == null || num >= _limbGOs.Length)
			{
				return;
			}
			LimbGO limbGO = _limbGOs[num];
			if (limbGO == null || (limbGO.texture != null && limbGO.loadedTexturePath == text && limbGO.desiredTexturePath == text))
			{
				return;
			}
			limbGO.desiredTexturePath = text;
			limbGO.mpbDirty = true;
			EnsureLimbTextureRequested(limbGO);
			if (_dummyLimbGOs != null && num < _dummyLimbGOs.Length && _dummyLimbGOs[num] != null)
			{
				_dummyLimbGOs[num].desiredTexturePath = text;
				_dummyLimbGOs[num].mpbDirty = true;
				EnsureLimbTextureRequested(_dummyLimbGOs[num]);
			}
		}
		else if (!(_mouthBatch.texture != null) || !(_mouthBatch.loadedTexturePath == text) || !(_mouthBatch.desiredTexturePath == text))
		{
			_mouthBatch.desiredTexturePath = text;
			EnsureBatchTextureRequested(_mouthBatch);
		}
	}

	public void ApplySpecialMaterial(Material mat)
	{
		_specialMaterial = mat;
		if (render_style == render_styles.gameobject_for_each_limb && _specialMaterial == null)
		{
			if (_limbGOs != null)
			{
				for (int i = 0; i < _limbGOs.Length; i++)
				{
					if (_limbGOs[i] != null)
					{
						_limbGOs[i].mpbDirty = true;
					}
				}
			}
			if (_dummyLimbGOs != null)
			{
				for (int j = 0; j < _dummyLimbGOs.Length; j++)
				{
					if (_dummyLimbGOs[j] != null)
					{
						_dummyLimbGOs[j].mpbDirty = true;
					}
				}
			}
		}
		_renderDataDirty = true;
	}

	public void ClearSpecialMaterial()
	{
		ApplySpecialMaterial(null);
	}

	private void RebuildRenderData()
	{
		if (limbs_ == null)
		{
			return;
		}
		EnsureVisibilityArray();
		if (render_style == render_styles.gameobject_for_each_limb)
		{
			RebuildLimbGameObjects();
			return;
		}
		for (int i = 0; i < _batchList.Count; i++)
		{
			RenderBatch batch = _batchList[i];
			batch.localMatrices.Clear();
			batch.colors.Clear();
			for (int j = 0; j < batch.instances.Count; j++)
			{
				InstanceRef instanceRef = batch.instances[j];
				if (instanceRef.limbIndex >= 0 && instanceRef.limbIndex < limbs_.Length && _limbVisible[instanceRef.limbIndex] && !((instanceRef.isEyes || instanceRef.isMouth) && _specialMaterial != null) && !(instanceRef.isEyes && !_eyesVisible))
				{
					LimbLite limbLite = limbs_[instanceRef.limbIndex];
					if (limbLite != null && limbLite.original != null && (!instanceRef.isDummy || limbLite.original.has_dummy))
					{
						Vector3 s = limbLite.visual_transform_localScale;
						Quaternion quaternion = (instanceRef.isDummy ? limbLite.dummy_transform_rotation : limbLite.transform_rotation);
						Vector3 vector = (instanceRef.isDummy ? limbLite.dummy_transform_position : limbLite.transform_position);
						Vector3 vector2 = (instanceRef.isDummy ? limbLite.dummy_visual_transform_localPosition : limbLite.visual_transform_localPosition);
						batch.localMatrices.Add(Matrix4x4.TRS(vector + quaternion * vector2, LiteModelUtils.SafeQuaternion(quaternion), s));
						batch.colors.Add((instanceRef.isEyes || instanceRef.isMouth) ? Color.white : limbLite.original.cube_color);
					}
				}
			}
		}
	}

	private void RebuildLimbGameObjects()
	{
		if (limbs_ == null || limbs_.Length == 0 || _limbGOs == null || _limbGOs.Length != limbs_.Length)
		{
			return;
		}
		bool specialActive = _specialMaterial != null;
		if (!specialActive && _lastSpecialActiveGO)
		{
			if (_limbGOs != null)
			{
				for (int j = 0; j < _limbGOs.Length; j++)
				{
					if (_limbGOs[j] != null)
					{
						_limbGOs[j].mpbDirty = true;
					}
				}
			}
			if (_dummyLimbGOs != null)
			{
				for (int k = 0; k < _dummyLimbGOs.Length; k++)
				{
					if (_dummyLimbGOs[k] != null)
					{
						_dummyLimbGOs[k].mpbDirty = true;
					}
				}
			}
		}
		_lastSpecialActiveGO = specialActive;
		for (int i = 0; i < limbs_.Length; i++)
		{
			LimbLite limbLite = limbs_[i];
			if (limbLite != null && limbLite.original != null)
			{
				UpdateLimbGO(_limbGOs[i], i, specialActive, limbLite.transform_position, limbLite.transform_rotation, limbLite.visual_transform_localPosition, limbLite.visual_transform_localScale);
				if (limbLite.original.has_dummy && _dummyLimbGOs != null)
				{
					UpdateLimbGO(_dummyLimbGOs[i], i, specialActive, limbLite.dummy_transform_position, limbLite.dummy_transform_rotation, limbLite.dummy_visual_transform_localPosition, limbLite.visual_transform_localScale);
				}
			}
		}
	}

	private void LateUpdate()
	{
		RefreshShadowSettingsIfNeeded();
		EnsureRenderDataUpToDate();
		if (render_style == render_styles.graphics_draw_mesh)
		{
			DrawBatches();
		}
	}

	private void DrawBatches()
	{
		if (render_style != render_styles.graphics_draw_mesh || !base.isActiveAndEnabled || limbs_ == null || limbs_.Length == 0)
		{
			return;
		}
		if (!always_visible)
		{
			RefreshMainCameraVisibilityCache();
			if (!_isMoreOrLessVisibleToMainCamera)
			{
				return;
			}
		}
		bool flag = _specialMaterial != null;
		bool supportsInstancing = SystemInfo.supportsInstancing;
		Matrix4x4 localToWorldMatrix = base.transform.localToWorldMatrix;
		Texture2D fallbackWhite = GetFallbackWhite();
		for (int i = 0; i < _batchList.Count; i++)
		{
			RenderBatch renderBatch = _batchList[i];
			if (renderBatch == null)
			{
				continue;
			}
			Mesh mesh = renderBatch.key.mesh;
			if (mesh == null || (renderBatch.instances.Count >= 1 && renderBatch.instances[0].isEyes && !_eyesVisible))
			{
				continue;
			}
			int count = renderBatch.localMatrices.Count;
			if (count <= 0)
			{
				continue;
			}
			bool flag2 = renderBatch.instances.Count >= 1 && (renderBatch.instances[0].isEyes || renderBatch.instances[0].isMouth);
			if (flag2 && flag)
			{
				continue;
			}
			Material material = (flag ? _specialMaterial : renderBatch.key.material);
			if (material == null)
			{
				continue;
			}
			if (!flag)
			{
				EnsureBatchTextureRequested(renderBatch);
				renderBatch.mpb.Clear();
				renderBatch.mpb.SetTexture(_MainTexID, (renderBatch.texture != null) ? renderBatch.texture : fallbackWhite);
				if (supportsInstancing)
				{
					for (int j = 0; j < count; )
					{
						int num = Mathf.Min(count - j, 128);
						Matrix4x4[] tempMatrixArray = TempMatrixArray;
						Vector4[] tempColorArray = TempColorArray;
						for (int k = 0; k < num; k++)
						{
							tempMatrixArray[k] = localToWorldMatrix * renderBatch.localMatrices[j + k];
							tempColorArray[k] = renderBatch.colors[j + k];
						}
						renderBatch.mpb.SetVectorArray(_ColorID, tempColorArray);
						Graphics.DrawMeshInstanced(mesh, 0, material, tempMatrixArray, num, renderBatch.mpb, _shadowCastingMode, _receiveShadows, base.gameObject.layer);
						j += num;
					}
					continue;
				}
			}
			for (int l = 0; l < count; l++)
			{
				if (!flag)
				{
					Texture2D value = ((renderBatch.texture != null) ? renderBatch.texture : fallbackWhite);
					renderBatch.mpb.Clear();
					renderBatch.mpb.SetTexture(_MainTexID, value);
					renderBatch.mpb.SetVector(_ColorID, renderBatch.colors[l]);
					Graphics.DrawMesh(mesh, localToWorldMatrix * renderBatch.localMatrices[l], material, base.gameObject.layer, null, 0, renderBatch.mpb, _shadowCastingMode, _receiveShadows);
				}
				else
				{
					Graphics.DrawMesh(mesh, localToWorldMatrix * renderBatch.localMatrices[l], material, base.gameObject.layer, null, 0, null, _shadowCastingMode, _receiveShadows);
				}
			}
		}
	}

	public void ApplyWeapon(InventoryItem weapon_item, Material mat, Action on_weapon_applied = null)
	{
		if (!visuals_ready)
		{
			_hasDeferredWeapon = true;
			_deferredWeaponItem = weapon_item;
			_deferredWeaponMat = mat;
			_deferredWeaponCallback = on_weapon_applied;
			return;
		}
		DisableAllSlashEffects();
		if (holding_obj_ != null)
		{
			Object.Destroy(holding_obj_);
		}
		if (holding_obj2 != null)
		{
			Object.Destroy(holding_obj2);
		}
		holding_obj_ = null;
		holding_obj2 = null;
		_slash1 = null;
		_slash2 = null;
		if (!(weapon_item.item_name == ""))
		{
			GameObject check_not_null = base.gameObject;
			ResourceControl.Instance.AsyncInstantiateEquipment(inventory_ctr.Instance.GetItemWorldObjPath(weapon_item.item_name), delegate(GameObject weapon_instance)
			{
				if (check_not_null == null)
				{
					Object.Destroy(weapon_instance);
					return;
				}
				OnWeaponReady(weapon_instance, mat, weapon_item);
				if (on_weapon_applied != null)
				{
					on_weapon_applied();
				}
			});
		}
	}

	private void OnWeaponReady(GameObject weapon_instance, Material mat, InventoryItem weapon_item)
	{
		weapon_instance.transform.SetParent(base.transform);
		weapon_instance.transform.localScale = Vector3.one;
		holding_obj_ = weapon_instance;
		PaintableObject component = weapon_instance.GetComponent<PaintableObject>();
		if (component != null)
		{
			component.Colorize(inventory_ctr.Instance.GetPaintFromItemOrUseDefault(weapon_item), inventory_ctr.Instance.GetStampFromItem(weapon_item), inventory_ctr.Instance.GetLayoutItemFromItem(weapon_item.item_name), weapon_item.item_name, true);
		}
		if (mat != null)
		{
			inventory_ctr.Instance.NestedApplyMaterial(weapon_instance, mat);
		}
		AnimateEquipment();
		if (ResourceControl.Instance.GetStringFromItemFile(weapon_item.item_name, "dual_wield") == "true" || weapon_item.GetShort("dual_wield") == 1)
		{
			GameObject gameObject = Object.Instantiate(weapon_instance);
			gameObject.transform.SetParent(base.transform);
			gameObject.transform.localScale = Vector3.one;
			PaintableObject component2 = gameObject.GetComponent<PaintableObject>();
			if (component2 != null && component != null)
			{
				component2.CopyLastRendererColorizationFrom(component);
			}
			holding_obj2 = gameObject;
		}
		RefreshSlashEffectCaches(true);
	}

	public void ApplyHat(InventoryItem hat_item, Material mat, Action on_hat_applied = null)
	{
		if (!visuals_ready)
		{
			_hasDeferredHat = true;
			_deferredHatItem = hat_item;
			_deferredHatMat = mat;
			_deferredHatCallback = on_hat_applied;
			return;
		}
		if (hat != null)
		{
			Object.Destroy(hat);
			SetEarsActive(true);
		}
		if (!(hat_item.item_name == ""))
		{
			string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(hat_item.item_name, "Helmet Style");
			if (stringFromItemFile == "encompass_head")
			{
				hat_style = hat_style_t.encompass_head;
			}
			else if (stringFromItemFile == "top_of_head")
			{
				hat_style = hat_style_t.top_of_head;
			}
			else
			{
				hat_style = hat_style_t.unknown;
			}
			GameObject check_not_null = base.gameObject;
			ResourceControl.Instance.AsyncInstantiateEquipment(inventory_ctr.Instance.GetItemWorldObjPath(hat_item.item_name), delegate(GameObject hat_instance)
			{
				if (check_not_null == null)
				{
					Object.Destroy(hat_instance);
					return;
				}
				OnHatReady(hat_instance, mat, hat_item);
				if (on_hat_applied != null)
				{
					on_hat_applied();
				}
			});
		}
	}

	private void OnHatReady(GameObject hat_instance, Material mat, InventoryItem hat_item)
	{
		SetEarsActive(false);
		if (!IsValidLimbIndex(head_limb_index))
		{
			return;
		}
		Vector3 visual_transform_localScale = limbs_[head_limb_index].visual_transform_localScale;
		float num = Mathf.Min(Mathf.Max(visual_transform_localScale.x, Mathf.Max(visual_transform_localScale.y, visual_transform_localScale.z)), 0.215f);
		hat_offset = (num - visual_transform_localScale.y) * -0.5f * 2f;
		hat_instance.transform.SetParent(base.transform);
		hat_instance.transform.localScale = Vector3.one * num * 2f;
		hat = hat_instance;
		PaintableObject component = hat_instance.GetComponent<PaintableObject>();
		if (component != null)
		{
			component.Colorize(inventory_ctr.Instance.GetPaintFromItemOrUseDefault(hat_item), inventory_ctr.Instance.GetStampFromItem(hat_item), inventory_ctr.Instance.GetLayoutItemFromItem(hat_item.item_name), hat_item.item_name, 3f, true);
		}
		if (mat != null)
		{
			inventory_ctr.Instance.NestedApplyMaterial(hat_instance, mat);
		}
		AnimateEquipment();
	}

	public void ApplyArmor(InventoryItem armor_item, Material mat, Action on_armor_applied = null)
	{
		if (!visuals_ready)
		{
			_hasDeferredArmor = true;
			_deferredArmorItem = armor_item;
			_deferredArmorMat = mat;
			_deferredArmorCallback = on_armor_applied;
			return;
		}
		if (armor_body != null)
		{
			Object.Destroy(armor_body);
			SetTorsoActive(true);
		}
		if (!(armor_item.item_name == ""))
		{
			GameObject check_not_null = base.gameObject;
			ResourceControl.Instance.AsyncInstantiateEquipment(inventory_ctr.Instance.GetItemWorldObjPath(armor_item.item_name), delegate(GameObject armor_instance)
			{
				if (check_not_null == null)
				{
					Object.Destroy(armor_instance);
					return;
				}
				OnArmorReady(armor_instance, mat, armor_item);
				if (on_armor_applied != null)
				{
					on_armor_applied();
				}
			});
		}
	}

	private void OnArmorReady(GameObject armor_instance, Material mat, InventoryItem armor_item)
	{
		SetTorsoActive(false);
		armor_instance.transform.SetParent(base.transform);
		PaintableObject component = armor_instance.GetComponent<PaintableObject>();
		if (component != null)
		{
			component.Colorize(inventory_ctr.Instance.GetPaintFromItemOrUseDefault(armor_item), inventory_ctr.Instance.GetStampFromItem(armor_item), inventory_ctr.Instance.GetLayoutItemFromItem(armor_item.item_name), armor_item.item_name, 3f, true);
		}
		if (mat != null)
		{
			inventory_ctr.Instance.NestedApplyMaterial(armor_instance, mat);
		}
		ResizeArmor(armor_instance);
		armor_body = armor_instance;
		AnimateEquipment();
	}

	private void ResizeArmor(GameObject armor_instance)
	{
		Transform transform = armor_instance.transform.Find("model");
		Transform transform2 = armor_instance.transform.Find("debug-torso");
		if (transform != null && transform2 != null)
		{
			int childCount = armor_instance.transform.childCount;
			List<Transform> list = new List<Transform>(childCount);
			for (int i = 0; i < childCount; i++)
			{
				list.Add(armor_instance.transform.GetChild(i));
			}
			GameObject gameObject = new GameObject("temp_rotator");
			gameObject.transform.SetParent(armor_instance.transform);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			foreach (Transform item in list)
			{
				item.SetParent(gameObject.transform);
			}
			gameObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			foreach (Transform item2 in list)
			{
				item2.SetParent(armor_instance.transform);
			}
			Object.Destroy(gameObject);
			Vector3 vector = LiteModelUtils.SafeQuaternion(transform2.localRotation) * transform2.localScale;
			transform2.localRotation = Quaternion.identity;
			transform2.localScale = new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));
			if (limbs_ != null && limbs_.Length != 0 && limbs_[0] != null)
			{
				Vector3 visual_transform_localScale = limbs_[0].visual_transform_localScale;
				Vector3 localScale = transform2.transform.localScale;
				armor_instance.transform.localScale = new Vector3((visual_transform_localScale.x + visual_transform_localScale.x) / localScale.x, (visual_transform_localScale.y + visual_transform_localScale.y) / localScale.y, (visual_transform_localScale.z + visual_transform_localScale.z) / localScale.z);
			}
		}
		else if (limbs_ != null && limbs_.Length != 0 && limbs_[0] != null)
		{
			armor_instance.transform.localScale = limbs_[0].visual_transform_localScale;
		}
	}

	public Vector3 GetLimbLocalPosition(int limb_index)
	{
		if (!IsValidLimbIndex(limb_index))
		{
			return Vector3.zero;
		}
		return LiteModelUtils.GetLimbLocalPosition(limb_index, limbs_);
	}

	public Vector3 GetDummyLocalPosition(int limb_index)
	{
		if (!IsValidLimbIndex(limb_index))
		{
			return Vector3.zero;
		}
		return LiteModelUtils.GetDummyLocalPosition(limb_index, limbs_);
	}

	public Quaternion GetLimbLocalRotation(int limb_index)
	{
		if (!IsValidLimbIndex(limb_index))
		{
			return Quaternion.identity;
		}
		return limbs_[limb_index].transform_rotation;
	}

	private void RefreshSlashEffectCaches(bool force = false)
	{
		if (holding_obj_ == null)
		{
			_slash1 = null;
		}
		else if (force || _slash1 == null || _slash1.gameObject != holding_obj_)
		{
			_slash1 = holding_obj_.GetComponent<SlashEffect>();
		}
		if (holding_obj2 == null)
		{
			_slash2 = null;
		}
		else if (force || _slash2 == null || _slash2.gameObject != holding_obj2)
		{
			_slash2 = holding_obj2.GetComponent<SlashEffect>();
		}
	}

	private void DisableAllSlashEffects()
	{
		RefreshSlashEffectCaches();
		if (enabled_slash_effect)
		{
			enabled_slash_effect = false;
			if (_slash1 != null)
			{
				_slash1.DisableSlashEffect();
			}
		}
		if (enabled_slash_effect2)
		{
			enabled_slash_effect2 = false;
			if (_slash2 != null)
			{
				_slash2.DisableSlashEffect();
			}
		}
	}

	private void UpdateSlashEffectsFromPrefab()
	{
		if (attack_anm_prefab == null)
		{
			DisableAllSlashEffects();
			return;
		}
		RefreshSlashEffectCaches();
		if (!attack_anm_prefab.slash_effect_enabled)
		{
			if (enabled_slash_effect)
			{
				enabled_slash_effect = false;
				if (_slash1 != null)
				{
					_slash1.DisableSlashEffect();
				}
			}
		}
		else if (!enabled_slash_effect)
		{
			enabled_slash_effect = true;
			if (_slash1 == null && holding_obj_ != null)
			{
				_slash1 = holding_obj_.GetComponent<SlashEffect>();
			}
			if (_slash1 != null)
			{
				_slash1.EnableSlashEffect(attack_anm_prefab.slash_col);
			}
		}
		if (!attack_anm_prefab.slash_effect2_enabled)
		{
			if (enabled_slash_effect2)
			{
				enabled_slash_effect2 = false;
				if (_slash2 != null)
				{
					_slash2.DisableSlashEffect();
				}
			}
		}
		else if (!enabled_slash_effect2)
		{
			enabled_slash_effect2 = true;
			if (_slash2 == null && holding_obj2 != null)
			{
				_slash2 = holding_obj2.GetComponent<SlashEffect>();
			}
			if (_slash2 != null)
			{
				_slash2.EnableSlashEffect(attack_anm_prefab.slash_col);
			}
		}
	}

	private void AnimateEquipment()
	{
		if (hat != null && IsValidLimbIndex(head_limb_index))
		{
			Quaternion limbLocalRotation = GetLimbLocalRotation(head_limb_index);
			if (hat_style == hat_style_t.unknown || hat_style == hat_style_t.encompass_head)
			{
				hat.transform.localPosition = GetLimbLocalPosition(head_limb_index);
			}
			else if (hat_style == hat_style_t.top_of_head)
			{
				hat.transform.localPosition = GetLimbLocalPosition(head_limb_index) + limbLocalRotation * Vector3.up * hat_offset;
			}
			hat.transform.localRotation = limbLocalRotation;
		}
		if (armor_body != null && IsValidLimbIndex(0))
		{
			armor_body.transform.localPosition = GetLimbLocalPosition(0);
			armor_body.transform.localRotation = GetLimbLocalRotation(0);
		}
		if (!IsValidLimbIndex(hand_limb_index))
		{
			return;
		}
		Vector3 limbLocalPosition = GetLimbLocalPosition(hand_limb_index);
		Quaternion quaternion = LiteModelUtils.SafeQuaternion(base.transform.rotation);
		Vector3 dummyLocalPosition = GetDummyLocalPosition(hand_limb_index);
		Quaternion quaternion2 = LiteModelUtils.SafeQuaternion(base.transform.rotation);
		if (attack_anm_prefab == null)
		{
			DisableAllSlashEffects();
			if (animating_using_prefab)
			{
				animating_using_prefab = false;
				base.transform.localPosition = prev_local_position;
				base.transform.localRotation = prev_local_rotation;
			}
			if (holding_obj_ != null)
			{
				holding_obj_.transform.localPosition = limbLocalPosition;
				holding_obj_.transform.rotation = quaternion;
			}
			if (holding_obj2 != null)
			{
				holding_obj2.transform.localPosition = dummyLocalPosition;
				holding_obj2.transform.rotation = quaternion2;
			}
			return;
		}
		if (!animating_using_prefab)
		{
			animating_using_prefab = true;
			prev_local_position = base.transform.localPosition;
			prev_local_rotation = base.transform.localRotation;
		}
		UpdateSlashEffectsFromPrefab();
		float blendAmount = attack_anm_prefab.GetBlendAmount();
		if (attack_anm_prefab.the_weapon != null && holding_obj_ != null)
		{
			holding_obj_.transform.localPosition = Vector3.Lerp(limbLocalPosition, attack_anm_prefab.the_weapon.transform.localPosition, blendAmount);
			holding_obj_.transform.rotation = LiteModelUtils.SafeQuaternion(Quaternion.Lerp(quaternion, attack_anm_prefab.the_weapon.transform.rotation, blendAmount));
		}
		if (attack_anm_prefab.the_weapon2 != null && holding_obj2 != null)
		{
			holding_obj2.transform.localPosition = Vector3.Lerp(dummyLocalPosition, attack_anm_prefab.the_weapon2.transform.localPosition, blendAmount);
			holding_obj2.transform.rotation = LiteModelUtils.SafeQuaternion(Quaternion.Lerp(quaternion2, attack_anm_prefab.the_weapon2.transform.rotation, blendAmount));
		}
		base.transform.localPosition = attack_anm_prefab.entire_creature.transform.localPosition + prev_local_position;
		base.transform.localRotation = LiteModelUtils.SafeQuaternion(attack_anm_prefab.entire_creature.transform.localRotation);
	}

	public void AnimateAll(float dtSinceLastEval, bool forceInstant)
	{
		if (limbs_ == null)
		{
			return;
		}
		float elapsedSeconds = Time.time - started_anm_time;
		for (int i = 0; i < limbs_.Length; i++)
		{
			if (limbs_[i] != null)
			{
				limbs_[i].EvalAnimationCurves(elapsedSeconds, dtSinceLastEval, spaghettiFactor_, forceInstant);
			}
		}
		AnimateEquipment();
		if (limbs_.Length != 0 && limbs_[0] != null && limbs_[0].curr_animation != null && limbs_[0].curr_animation.speed * (float)limbs_[0].curr_animation.animLength < Time.time - started_anm_time)
		{
			animation_complete = true;
		}
		_renderDataDirty = true;
	}

	private void Update()
	{
		if (!always_visible)
		{
			RefreshMainCameraVisibilityCache();
			if (!_isMoreOrLessVisibleToMainCamera)
			{
				return;
			}
		}
		float num = 1f / (float)Mathf.Max(animation_fps, 1);
		EnsureAnimationPhaseInitialized(num);
		if (Time.deltaTime >= 0.25f)
		{
			_accum = 0f;
			_lastAnimEvalTime = Time.time;
			AnimateAll(0f, true);
			return;
		}
		_accum += Time.deltaTime;
		if (_accum >= num)
		{
			float time = Time.time;
			float lastAnimEvalTime = _lastAnimEvalTime;
			_lastAnimEvalTime = time;
			AnimateAll(time - lastAnimEvalTime, false);
			_accum = Mathf.Min(_accum - num, num);
		}
	}

	public void StartAnimation(int animationIndex, float forced_speed = -1f)
	{
		started_anm_time = Time.time;
		spaghettiFactor_ = ((animationIndex == 3) ? 90f : 18f);
		if (!visuals_ready)
		{
			_deferredAnimationIndex = animationIndex;
			_deferredAnimationForcedSpeed = forced_speed;
			_hasDeferredAnimation = true;
			_deferredStopAnimation = false;
		}
		else
		{
			if (limbs_ == null)
			{
				return;
			}
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (limbs_[i] != null)
				{
					limbs_[i].CreateAndPlayAnimation(animationIndex, started_anm_time, spaghettiFactor_, forced_speed);
				}
			}
			animation_complete = false;
			ResetAnimationCadence();
			EnsureAnimationPhaseInitialized(1f / (float)Mathf.Max(animation_fps, 1));
			_renderDataDirty = true;
		}
	}

	public void StopAnimation()
	{
		if (!visuals_ready)
		{
			_hasDeferredAnimation = false;
			_deferredStopAnimation = true;
			_deferredAnimationForcedSpeed = -1f;
			return;
		}
		if (limbs_ != null)
		{
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (limbs_[i] != null)
				{
					limbs_[i].StopAnimation();
				}
			}
		}
		spaghettiFactor_ = 90f;
		if (attack_anm_prefab == null)
		{
			DisableAllSlashEffects();
		}
	}

	public Vector3 GetLimbWorldPosition(int limb_index)
	{
		if (!IsValidLimbIndex(limb_index))
		{
			return base.transform.position;
		}
		return LiteModelUtils.GetLimbWorldPosition(limb_index, limbs_, base.transform.position, base.transform.rotation, base.transform.lossyScale);
	}

	private void UpdateLimbGO(LimbGO limbGO, int index, bool specialActive, Vector3 position, Quaternion rotation, Vector3 visualPosition, Vector3 scale)
	{
		if (limbGO == null || limbGO.tr == null || limbGO.mr == null)
		{
			return;
		}
		bool flag = _limbVisible[index];
		if (specialActive)
		{
			flag = !limbGO.isEyes && !limbGO.isMouth && flag;
		}
		else if (limbGO.isEyes)
		{
			flag &= _eyesVisible;
		}
		limbGO.tr.localPosition = position + rotation * visualPosition;
		limbGO.tr.localRotation = rotation;
		limbGO.tr.localScale = scale;
		if (flag != limbGO.mr.enabled)
		{
			limbGO.mr.enabled = flag;
			limbGO.lastEnabled = flag;
		}
		Material material = (specialActive ? _specialMaterial : limbGO.baseMaterial);
		if (limbGO.currentMaterial != material)
		{
			limbGO.currentMaterial = material;
			limbGO.mr.sharedMaterial = material;
		}
		if (specialActive)
		{
			if (!limbGO.specialModeApplied)
			{
				limbGO.mr.SetPropertyBlock(null);
				limbGO.specialModeApplied = true;
			}
			return;
		}
		if (limbGO.texture == null && limbGO.inFlightTexturePath == null && !string.IsNullOrEmpty(limbGO.desiredTexturePath))
		{
			EnsureLimbTextureRequested(limbGO);
		}
		if (flag)
		{
			ApplyLimbGOPropertyBlockIfNeeded(limbGO);
		}
	}
}
