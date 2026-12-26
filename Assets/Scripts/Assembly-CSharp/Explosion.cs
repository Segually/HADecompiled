using System.Collections.Generic;
using UnityEngine;

public class Explosion : MonoBehaviour
{
	public float size = 1f;

	public float blast_pushback = 100f;

	public int blast_damage = 1;

	public int line_spike_count = 6;

	public float line_spike_base_width = 1f;

	public float line_spike_duration = 0.2f;

	public Color explosion_color = Color.yellow;

	public GameObject ignored_damage_combatant;

	public GameObject knockback_only_combatant;

	public bool use_explosion_color_override;

	public Color explosion_color_override = Color.yellow;

	private Material line_spike_material;

	private void Start()
	{
		size = Mathf.Max(size, 0f);
		base.transform.localScale = size * Vector3.one;
		ApplyParticleColor();
		PlaySpawnAudio();
		CreateLineSpikes();
		ApplyBlastEffects();
	}

	private void PlaySpawnAudio()
	{
		AudioSource component = GetComponent<AudioSource>();
		if (!(component == null) && !(component.clip == null))
		{
			component.pitch = Random.Range(0.85f, 1.15f);
			float num = ((AudioControl.Instance != null) ? AudioControl.Instance.general_sfx_volume : 1f);
			component.PlayOneShot(component.clip, num * component.volume);
		}
	}

	private void ApplyBlastEffects()
	{
		if (MobControl.Instance == null)
		{
			return;
		}
		float num = size;
		foreach (KeyValuePair<string, GameObject> active_combatant in MobControl.Instance.active_combatants)
		{
			GameObject value = active_combatant.Value;
			if (value == null)
			{
				continue;
			}
			Combatant component = value.GetComponent<Combatant>();
			if (component == null || component.is_dead || !(Vector3.Distance(base.transform.position, value.transform.position) <= num))
			{
				continue;
			}
			if (!(value == ignored_damage_combatant) && !(value == knockback_only_combatant))
			{
				bool flag = component.mob_type == Combatant.TYPE_T.mineral;
				component.WasHit(null, flag ? 0 : blast_damage, false, false, flag ? Combatant.hit_col.color_yellow : Combatant.hit_col.color_red, true);
			}
			if (component.mob_type == Combatant.TYPE_T.creature && value != knockback_only_combatant)
			{
				ApplyBlastPushback(value, blast_pushback);
			}
		}
	}

	private void ApplyBlastPushback(GameObject combatant_obj, float pushback_amount)
	{
		if (combatant_obj == null)
		{
			return;
		}
		Rigidbody component = combatant_obj.GetComponent<Rigidbody>();
		if (!(component == null))
		{
			Vector3 normalized = (base.transform.position - combatant_obj.transform.position).normalized;
			float num = Mathf.Clamp01(pushback_amount / 100f);
			float num2 = (num * 0.75f + 1f) * 9f * 0.6f;
			component.velocity -= num2 * normalized;
			component.velocity += (num * 5f + 3f) * Vector3.up;
		}
	}

	private void CreateLineSpikes()
	{
		if (line_spike_count <= 0 || !(line_spike_duration > 0f) || !(size > 0f))
		{
			return;
		}
		EnsureLineSpikeMaterial();
		Color resolvedLineSpikeColor = GetResolvedLineSpikeColor();
		float num = size;
		float num2 = line_spike_base_width;
		for (int i = 0; i < line_spike_count; i++)
		{
			Vector3 vector = RandomUpperHemisphereDirection();
			Vector3 position = base.transform.position;
			GameObject gameObject = new GameObject("ExplosionLineSpike");
			gameObject.transform.SetParent(base.transform, true);
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			SetupLineSpikeRenderer(lineRenderer, num * num2, resolvedLineSpikeColor);
			lineRenderer.SetPosition(0, base.transform.position);
			lineRenderer.SetPosition(1, position + num * vector);
			Object.Destroy(gameObject, line_spike_duration);
		}
	}

	private void EnsureLineSpikeMaterial()
	{
		if (!(line_spike_material != null))
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Color");
			}
			if (shader != null)
			{
				line_spike_material = new Material(shader);
			}
		}
	}

	private void SetupLineSpikeRenderer(LineRenderer line, float base_width, Color spike_color)
	{
		if (!(line == null))
		{
			line.positionCount = 2;
			line.useWorldSpace = true;
			line.startWidth = base_width;
			line.endWidth = 0f;
			line.startColor = spike_color;
			line.endColor = spike_color;
			line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			line.receiveShadows = false;
			line.textureMode = LineTextureMode.Stretch;
			line.sortingOrder = 10;
			if (line_spike_material != null)
			{
				line.material = line_spike_material;
			}
		}
	}

	private Vector3 RandomUpperHemisphereDirection()
	{
		Vector3 onUnitSphere = Random.onUnitSphere;
		onUnitSphere.y = Mathf.Abs(onUnitSphere.y);
		if (onUnitSphere.sqrMagnitude <= 0.0001f)
		{
			return Vector3.up;
		}
		return onUnitSphere.normalized;
	}

	private void ApplyParticleColor()
	{
		Color resolvedExplosionColor = GetResolvedExplosionColor();
		resolvedExplosionColor.a = 0.33f;
		ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>(true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if (!(particleSystem == null))
			{
				ParticleSystem.MainModule main = particleSystem.main;
				main.startColor = resolvedExplosionColor;
				ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
				if (component != null)
				{
					component.sortingOrder = 0;
				}
			}
		}
	}

	private Color GetResolvedExplosionColor()
	{
		return use_explosion_color_override ? explosion_color_override : explosion_color;
	}

	private Color GetResolvedLineSpikeColor()
	{
		Color color = (use_explosion_color_override ? explosion_color_override : explosion_color);
		color.r += (1f - color.r) * 0.66f;
		color.g += (1f - color.g) * 0.66f;
		color.b += (1f - color.b) * 0.66f;
		color.a += (1f - color.a) * 0.66f;
		return color;
	}

	private void OnDestroy()
	{
		if (line_spike_material != null)
		{
			Object.Destroy(line_spike_material);
		}
	}
}
