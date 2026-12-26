using UnityEngine;

public class Explosion : MonoBehaviour
{
	public float size;

	public float blast_pushback;

	public int blast_damage;

	public int line_spike_count;

	public float line_spike_base_width;

	public float line_spike_duration;

	public Color explosion_color;

	public GameObject ignored_damage_combatant;

	public GameObject knockback_only_combatant;

	public bool use_explosion_color_override;

	public Color explosion_color_override;

	private Material line_spike_material;

	private void Start()
	{
	}

	private void PlaySpawnAudio()
	{
	}

	private void ApplyBlastEffects()
	{
	}

	private void ApplyBlastPushback(GameObject combatant_obj, float pushback_amount)
	{
	}

	private void CreateLineSpikes()
	{
	}

	private void EnsureLineSpikeMaterial()
	{
	}

	private void SetupLineSpikeRenderer(LineRenderer line, float base_width, Color spike_color)
	{
	}

	private Vector3 RandomUpperHemisphereDirection()
	{
		return default;
	}

	private void ApplyParticleColor()
	{
	}

	private Color GetResolvedExplosionColor()
	{
		return default;
	}

	private Color GetResolvedLineSpikeColor()
	{
		return default;
	}

	private void OnDestroy()
	{
	}
}
