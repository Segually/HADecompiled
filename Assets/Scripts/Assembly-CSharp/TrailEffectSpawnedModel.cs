using UnityEngine;

public class TrailEffectSpawnedModel : MonoBehaviour
{
	private static readonly int COLOR_ID;

	private static readonly int BASE_COLOR_ID;

	private Renderer[] _renderers;

	private MaterialPropertyBlock _propertyBlock;

	private AnimationCurve _scaleOverLifetime;

	private Gradient _colorOverLifetime;

	private Vector3 _initialScale;

	private float _spawnTime;

	private float _lifespan;

	private bool _initialized;

	public void Init(MeshRenderer meshRenderer, float lifespan, AnimationCurve scaleOverLifetime, Gradient colorOverLifetime, Material overrideMaterial)
	{
	}

	private void Update()
	{
	}

	private void ApplyLifetimeState(float age01)
	{
	}

	private void ApplyOverrideMaterial(Material overrideMaterial)
	{
	}
}
