using System.Collections.Generic;
using UnityEngine;

public class SlashEffect : MonoBehaviour
{
	public enum EffectState
	{
		Disabled = 0,
		Enabled = 1,
		Stopping = 2
	}

	private class Sample
	{
		public float time;

		public Vector3 a;

		public Vector3 b;

		public Sample(float t, Vector3 aPos, Vector3 bPos)
		{
			time = t;
			a = aPos;
			b = bPos;
		}
	}

	[Min(0.01f)]
	public float length_scale = 1f;

	public Transform point_a;

	public Transform point_b;

	[SerializeField]
	private EffectState _state;

	[SerializeField]
	private int _activeSliceCount;

	private const float MIN_MOVE_DIST_SQR = 0.001f;

	private Vector3 _lastPositionA;

	private Vector3 _lastPositionB;

	private bool _hasLastPositions;

	private readonly List<Sample> _history = new List<Sample>();

	private GameObject _meshObject;

	private Mesh _mesh;

	private MeshFilter _meshFilter;

	private MeshRenderer _meshRenderer;

	private Vector3[] _verts;

	private int[] _triangles;

	private Vector3[] _normals;

	private int _maxSliceCount;

	private float _sliceDeltaTime;

	private bool is_initialized;

	private void Init()
	{
		InitializeMeshObject();
		InitializeMeshGeometry();
		if (_state == EffectState.Disabled)
		{
			_meshRenderer.enabled = false;
		}
	}

	public void EnableSlashEffect(Color slash_col)
	{
		if ((uint)(GraphicsControl.Instance.GraphicsLevel_() - GraphicsControl.graphics_level.potato) < 3u)
		{
			return;
		}
		if (!is_initialized)
		{
			Init();
			is_initialized = true;
		}
		MaterialSetUtil.SetMaterialColor(_meshRenderer, slash_col, "slash");
		if (_state == EffectState.Stopping)
		{
			_activeSliceCount = _maxSliceCount;
		}
		else if (_state == EffectState.Disabled)
		{
			_history.Clear();
			_hasLastPositions = false;
			_activeSliceCount = _maxSliceCount;
		}
		_state = EffectState.Enabled;
		_meshRenderer.enabled = true;
	}

	public void DisableSlashEffect()
	{
		if (_state == EffectState.Enabled)
		{
			_state = EffectState.Stopping;
		}
	}

	private void InitializeMeshObject()
	{
		_meshObject = new GameObject("SlashEffectMesh");
		_meshObject.transform.position = Vector3.zero;
		_meshObject.transform.rotation = Quaternion.identity;
		_meshObject.transform.localScale = Vector3.one;
		_meshFilter = _meshObject.AddComponent<MeshFilter>();
		_meshRenderer = _meshObject.AddComponent<MeshRenderer>();
		MaterialSetUtil.SetMaterial(_meshRenderer, AttackAnimationControl.Instance.slash_effect_mat);
		_mesh = new Mesh();
		_mesh.name = "SlashEffectRuntimeMesh";
		_mesh.MarkDynamic();
		_meshFilter.sharedMesh = _mesh;
		_meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		_meshRenderer.receiveShadows = false;
	}

	private void InitializeMeshGeometry()
	{
		int baseSliceCount = GetBaseSliceCount();
		float baseSliceDeltaTime = GetBaseSliceDeltaTime();
		int num = Mathf.Max((int)(length_scale * (float)(baseSliceCount - 1)), 1);
		_maxSliceCount = num + 1;
		_sliceDeltaTime = length_scale * baseSliceDeltaTime * (float)(baseSliceCount - 1) / (float)num;
		_activeSliceCount = _maxSliceCount;
		_verts = new Vector3[_maxSliceCount * 2];
		_triangles = new int[num * 12];
		_normals = new Vector3[_maxSliceCount * 2];
		for (int i = 0; i < _normals.Length; i++)
		{
			_normals[i] = Vector3.up;
		}
		for (int j = 0; j < num; j++)
		{
			int num2 = j * 12;
			int num3 = j * 2;
			_triangles[num2] = num3;
			_triangles[num2 + 1] = num3 + 1;
			_triangles[num2 + 2] = num3 + 2;
			_triangles[num2 + 3] = num3 + 2;
			_triangles[num2 + 4] = num3 + 1;
			_triangles[num2 + 5] = num3 + 3;
			_triangles[num2 + 6] = num3 + 2;
			_triangles[num2 + 7] = num3 + 1;
			_triangles[num2 + 8] = num3;
			_triangles[num2 + 9] = num3 + 3;
			_triangles[num2 + 10] = num3 + 1;
			_triangles[num2 + 11] = num3 + 2;
		}
		_mesh.vertices = _verts;
		_mesh.triangles = _triangles;
		_mesh.normals = _normals;
		_mesh.RecalculateBounds();
	}

	private void LateUpdate()
	{
		if (_state == EffectState.Disabled || point_a == null || point_b == null || _mesh == null)
		{
			return;
		}
		if (_state == EffectState.Stopping)
		{
			_activeSliceCount--;
			if (_activeSliceCount < 2)
			{
				_state = EffectState.Disabled;
				_meshRenderer.enabled = false;
				_history.Clear();
				return;
			}
		}
		float time = Time.time;
		float num = _sliceDeltaTime;
		Vector3 position = point_a.position;
		Vector3 position2 = point_b.position;
		if (_history.Count == 0 || (_hasLastPositions && ((position - _lastPositionA).sqrMagnitude > 0.001f || (position2 - _lastPositionB).sqrMagnitude > 0.001f)))
		{
			_history.Add(new Sample(time, position, position2));
			_lastPositionA = position;
			_lastPositionB = position2;
			_hasLastPositions = true;
		}
		if (num <= 0.0001f)
		{
			num = 0.0001f;
		}
		while (_history.Count > 0 && !(time - num * (float)(_activeSliceCount - 1) - 0.1f <= _history[0].time))
		{
			_history.RemoveAt(0);
		}
		if (_history.Count > 1)
		{
			Vector3 vector = Vector3.zero;
			Vector3 vector2 = Vector3.zero;
			for (int i = 0; i < _maxSliceCount; i++)
			{
				if (i < _activeSliceCount)
				{
					GetPastPositions(time - num * (float)(_activeSliceCount - 1 - i), out var pastA, out var pastB);
					vector = pastA;
					vector2 = pastB;
					float age = ((_activeSliceCount - 1 != 0 && _activeSliceCount >= 1) ? (1f - (float)i / (float)(_activeSliceCount - 1)) : 0f);
					ApplyTaperFromCurve(age, ref pastA, ref pastB);
					_verts[i * 2] = pastA;
					_verts[i * 2 + 1] = pastB;
				}
				else
				{
					_verts[i * 2] = vector;
					_verts[i * 2 + 1] = vector2;
				}
			}
			_mesh.vertices = _verts;
			_mesh.RecalculateBounds();
		}
		else
		{
			for (int j = 0; j < _verts.Length; j++)
			{
				_verts[j] = position;
			}
			_mesh.vertices = _verts;
		}
	}

	private void ApplyTaperFromCurve(float age01, ref Vector3 a, ref Vector3 b)
	{
		if (age01 > 0f && !(AttackAnimationControl.Instance == null))
		{
			float num = AttackAnimationControl.Instance.slash_effect_taper_curve.Evaluate(age01);
			float slash_effect_taperBias = AttackAnimationControl.Instance.slash_effect_taperBias;
			if (num <= 0f)
			{
				num = 0f;
			}
			Vector3 vector = a + (b - a) * slash_effect_taperBias;
			a = vector + (a - vector) * num;
			b = vector + (b - vector) * num;
		}
	}

	private void GetPastPositions(float targetTime, out Vector3 pastA, out Vector3 pastB)
	{
		if (_history.Count == 0)
		{
			pastA = point_a.position;
			pastB = point_b.position;
			return;
		}
		int index = 0;
		if (!(targetTime <= _history[0].time))
		{
			index = _history.Count - 1;
			if (targetTime < _history[index].time)
			{
				for (int i = 0; i < _history.Count - 1; i++)
				{
					Sample sample = _history[i];
					Sample sample2 = _history[i + 1];
					if (sample.time <= targetTime && targetTime <= sample2.time)
					{
						float num = 0f;
						if (sample.time != sample2.time)
						{
							num = Mathf.Max((targetTime - sample.time) / (sample2.time - sample.time), 0f);
						}
						pastA = sample.a + (sample2.a - sample.a) * num;
						pastB = sample.b + (sample2.b - sample.b) * num;
						return;
					}
				}
			}
		}
		pastA = _history[index].a;
		pastB = _history[index].b;
	}

	private void OnDestroy()
	{
		if (_mesh != null)
		{
			Object.Destroy(_mesh);
			_mesh = null;
		}
		if (_meshObject != null)
		{
			Object.Destroy(_meshObject);
			_meshObject = null;
		}
		_history.Clear();
	}

	private int GetBaseSliceCount()
	{
		if (AttackAnimationControl.Instance == null)
		{
			return 12;
		}
		return Mathf.Max(AttackAnimationControl.Instance.slash_effect_sliceCount, 2);
	}

	private float GetBaseSliceDeltaTime()
	{
		if (AttackAnimationControl.Instance == null)
		{
			return 0.016f;
		}
		return Mathf.Max(AttackAnimationControl.Instance.slash_effect_sliceDeltaTime, 0.0001f);
	}
}
