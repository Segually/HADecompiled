using UnityEngine;

public class TrailEffect : MonoBehaviour
{
	private const float MIN_DISTANCE_BETWEEN_MODELS = 0.01f;

	private const float MIN_MODEL_LIFESPAN = 0.01f;

	public Mesh trail_model;

	[Min(0.01f)]
	public float distance_between_models;

	public Material trail_material;

	[Min(0.01f)]
	public float model_lifespan;

	public AnimationCurve scale_over_lifetime;

	public Gradient color_over_lifetime;

	[SerializeField]
	private bool trail_enabled;

	private MeshFilter _meshFilter;

	private MeshRenderer _meshRenderer;

	private Vector3 _lastPosition;

	private Quaternion _lastRotation;

	private float _distanceSinceLastSpawn;

	private bool _hasLastSample;

	private Vector3 _pendingSpawnPosition;

	private Quaternion _pendingSpawnRotation;

	private bool _hasPendingSpawn;

	public void EnableSlashEffect(Color slash_color)
	{
	}

	public void DisableSlashEffect()
	{
	}

	public void EnableTrailEffect()
	{
	}

	public void DisableTrailEffect()
	{
	}

	private void Reset()
	{
	}

	private void LateUpdate()
	{
	}

	private Mesh GetTrailMesh()
	{
		return null;
	}

	private Material GetTrailMaterial()
	{
		return null;
	}

	private Transform GetTrailOriginTransform()
	{
		return null;
	}

	private void SpawnTrailModel(Mesh sourceMesh, Vector3 spawnPosition, Quaternion spawnRotation)
	{
	}

	private void CacheComponents()
	{
	}

	private static AnimationCurve CreateDefaultScaleCurve()
	{
		return null;
	}

	private static Gradient CreateDefaultColorGradient()
	{
		return null;
	}
}
