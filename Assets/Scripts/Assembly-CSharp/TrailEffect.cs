using UnityEngine;

public class TrailEffect : MonoBehaviour
{
	private const float MIN_DISTANCE_BETWEEN_MODELS = 0.01f;

	private const float MIN_MODEL_LIFESPAN = 0.01f;

	public Mesh trail_model;

	[Min(0.01f)]
	public float distance_between_models = 0.35f;

	public Material trail_material;

	[Min(0.01f)]
	public float model_lifespan = 0.35f;

	public AnimationCurve scale_over_lifetime = CreateDefaultScaleCurve();

	public Gradient color_over_lifetime = CreateDefaultColorGradient();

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
		EnableTrailEffect();
	}

	public void DisableSlashEffect()
	{
		DisableTrailEffect();
	}

	public void EnableTrailEffect()
	{
		trail_enabled = true;
		Transform trailOriginTransform = GetTrailOriginTransform();
		_lastPosition = trailOriginTransform.position;
		_lastRotation = trailOriginTransform.rotation;
		_distanceSinceLastSpawn = 0f;
		_hasLastSample = true;
		_hasPendingSpawn = false;
	}

	public void DisableTrailEffect()
	{
		trail_enabled = false;
		_hasLastSample = false;
		_distanceSinceLastSpawn = 0f;
		_hasPendingSpawn = false;
	}

	private void Reset()
	{
		CacheComponents();
		if (_meshFilter != null)
		{
			trail_model = _meshFilter.sharedMesh;
		}
		if (_meshRenderer != null && trail_material == null)
		{
			trail_material = _meshRenderer.sharedMaterial;
		}
	}

	private void LateUpdate()
	{
		if (!trail_enabled)
		{
			return;
		}
		Mesh trailMesh = GetTrailMesh();
		if (trailMesh == null)
		{
			return;
		}
		Transform trailOriginTransform = GetTrailOriginTransform();
		if (!_hasLastSample)
		{
			_lastPosition = trailOriginTransform.position;
			_lastRotation = trailOriginTransform.rotation;
			_hasLastSample = true;
			return;
		}
		float num = Mathf.Max(distance_between_models, MIN_DISTANCE_BETWEEN_MODELS);
		Vector3 position = trailOriginTransform.position;
		Quaternion rotation = trailOriginTransform.rotation;
		float num2 = Vector3.Distance(position, _lastPosition);
		if (num2 > 0.0001f)
		{
			_distanceSinceLastSpawn += num2;
			while (num <= _distanceSinceLastSpawn)
			{
				float num3 = 1f - (_distanceSinceLastSpawn - num) / num2;
				Vector3 pendingSpawnPosition = _lastPosition + (position - _lastPosition) * num3;
				Quaternion pendingSpawnRotation = Quaternion.SlerpUnclamped(_lastRotation, rotation, num3);
				if (_hasPendingSpawn)
				{
					SpawnTrailModel(trailMesh, _pendingSpawnPosition, _pendingSpawnRotation);
				}
				_pendingSpawnPosition = pendingSpawnPosition;
				_pendingSpawnRotation = pendingSpawnRotation;
				_hasPendingSpawn = true;
				_distanceSinceLastSpawn -= num;
			}
		}
		_lastPosition = position;
		_lastRotation = rotation;
	}

	private Mesh GetTrailMesh()
	{
		if (trail_model != null)
		{
			return trail_model;
		}
		CacheComponents();
		return (_meshFilter != null) ? _meshFilter.sharedMesh : null;
	}

	private Material GetTrailMaterial()
	{
		if (trail_material != null)
		{
			return trail_material;
		}
		CacheComponents();
		return (_meshRenderer != null) ? _meshRenderer.sharedMaterial : null;
	}

	private Transform GetTrailOriginTransform()
	{
		return (base.transform.parent != null) ? base.transform.parent : base.transform;
	}

	private void SpawnTrailModel(Mesh sourceMesh, Vector3 spawnPosition, Quaternion spawnRotation)
	{
		if (!(sourceMesh == null))
		{
			GameObject gameObject = new GameObject("TrailEffectModel");
			gameObject.transform.position = spawnPosition;
			gameObject.transform.rotation = spawnRotation;
			gameObject.transform.localScale = base.transform.lossyScale;
			gameObject.AddComponent<MeshFilter>().sharedMesh = sourceMesh;
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			TrailEffectSpawnedModel trailEffectSpawnedModel = gameObject.GetComponent<TrailEffectSpawnedModel>();
			if (trailEffectSpawnedModel == null)
			{
				trailEffectSpawnedModel = gameObject.AddComponent<TrailEffectSpawnedModel>();
			}
			trailEffectSpawnedModel.Init(meshRenderer, model_lifespan, scale_over_lifetime, color_over_lifetime, GetTrailMaterial());
		}
	}

	private void CacheComponents()
	{
		if (_meshFilter == null)
		{
			_meshFilter = GetComponent<MeshFilter>();
		}
		if (_meshRenderer == null)
		{
			_meshRenderer = GetComponent<MeshRenderer>();
		}
	}

	private static AnimationCurve CreateDefaultScaleCurve()
	{
		return new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
	}

	private static Gradient CreateDefaultColorGradient()
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[2]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(0f, 1f)
		});
		return gradient;
	}
}
