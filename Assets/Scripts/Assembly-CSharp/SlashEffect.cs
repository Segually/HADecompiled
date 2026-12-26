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
		}
	}

	[Min(0.01f)]
	public float length_scale;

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

	private readonly List<Sample> _history;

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
	}

	public void EnableSlashEffect(Color slash_col)
	{
	}

	public void DisableSlashEffect()
	{
	}

	private void InitializeMeshObject()
	{
	}

	private void InitializeMeshGeometry()
	{
	}

	private void LateUpdate()
	{
	}

	private void ApplyTaperFromCurve(float age01, ref Vector3 a, ref Vector3 b)
	{
	}

	private void GetPastPositions(float targetTime, out Vector3 pastA, out Vector3 pastB)
	{
		pastA = default;
		pastB = default;
	}

	private void OnDestroy()
	{
	}

	private int GetBaseSliceCount()
	{
		return 0;
	}

	private float GetBaseSliceDeltaTime()
	{
		return 0f;
	}
}
