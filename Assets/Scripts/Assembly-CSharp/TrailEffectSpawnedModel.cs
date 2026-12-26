using UnityEngine;

public class TrailEffectSpawnedModel : MonoBehaviour
{
	private static readonly int COLOR_ID = Shader.PropertyToID("_Color");

	private static readonly int BASE_COLOR_ID = Shader.PropertyToID("_BaseColor");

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
		_lifespan = lifespan;
		_scaleOverLifetime = scaleOverLifetime;
		_colorOverLifetime = colorOverLifetime;
		_spawnTime = Time.time;
		_initialScale = base.transform.localScale;
		_propertyBlock = new MaterialPropertyBlock();
		if (meshRenderer != null)
		{
			_renderers = new Renderer[1] { meshRenderer };
		}
		else
		{
			_renderers = GetComponentsInChildren<Renderer>(true);
		}
		if (overrideMaterial != null)
		{
			ApplyOverrideMaterial(overrideMaterial);
		}
		ApplyLifetimeState(0f);
		_initialized = true;
	}

	private void Update()
	{
		if (_initialized)
		{
			float num = Mathf.Clamp01((Time.time - _spawnTime) / _lifespan);
			ApplyLifetimeState(num);
			if (num >= 1f)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void ApplyLifetimeState(float age01)
	{
		float num = ((_scaleOverLifetime != null) ? _scaleOverLifetime.Evaluate(age01) : 1f);
		base.transform.localScale = num * _initialScale;
		Color value = ((_colorOverLifetime != null) ? _colorOverLifetime.Evaluate(age01) : Color.white);
		if (_renderers == null)
		{
			return;
		}
		Renderer[] renderers = _renderers;
		foreach (Renderer renderer in renderers)
		{
			if (!(renderer == null))
			{
				_propertyBlock.Clear();
				_propertyBlock.SetColor(COLOR_ID, value);
				_propertyBlock.SetColor(BASE_COLOR_ID, value);
				renderer.SetPropertyBlock(_propertyBlock);
			}
		}
	}

	private void ApplyOverrideMaterial(Material overrideMaterial)
	{
		if (_renderers == null)
		{
			return;
		}
		Renderer[] renderers = _renderers;
		foreach (Renderer renderer in renderers)
		{
			if (renderer == null)
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials;
			if (sharedMaterials == null || sharedMaterials.Length == 0)
			{
				renderer.sharedMaterial = overrideMaterial;
				continue;
			}
			Material[] array = new Material[sharedMaterials.Length];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = overrideMaterial;
			}
			renderer.sharedMaterials = array;
		}
	}
}
