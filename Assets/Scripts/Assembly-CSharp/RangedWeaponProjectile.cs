using UnityEngine;

public class RangedWeaponProjectile : MonoBehaviour
{
	private const float PROJECTILE_HEIGHT_Y = 0.3f;

	public GameObject hide_on_collide;

	public ParticleSystem stop_on_collide;

	private Renderer[] cached_renderers;

	private SlashEffect cached_slash_effect;

	private TrailEffect cached_trail_effect;

	private float speed;

	private Vector3 target_pos;

	private GameObject target;

	private GameObject attacker;

	private bool exploded;

	private bool return_to_attacker;

	private bool returning_to_attacker;

	private bool damage_applied;

	private bool bonus_hit_only;

	private bool track_target_position;

	private Quaternion launch_rotation_offset;

	private float yaw_spin_speed_degrees;

	private bool spawn_explosion_on_hit;

	private float explosion_size_on_hit;

	private bool use_explosion_color_override;

	private Color explosion_color_override;

	public void ShootAt(float speed, Vector3 target_pos, GameObject target_obj, GameObject attacker)
	{
	}

	public void EnableSlashEffect(Color slash_color)
	{
	}

	public void SetYawSpinSpeed(float degrees_per_second)
	{
	}

	public void SetReturnToAttacker(bool should_return_to_attacker)
	{
	}

	public void SetBonusHitOnly(bool should_bonus_hit_only)
	{
	}

	public void SetTrackTargetPosition(bool should_track_target_position)
	{
	}

	public void SetSpawnExplosionOnHit(bool should_spawn_explosion_on_hit)
	{
	}

	public void SetExplosionSizeOnHit(float size)
	{
	}

	public void SetExplosionColorOverride(Color color)
	{
	}

	private void FixedUpdate()
	{
	}

	private void BeginReturnToAttacker()
	{
	}

	private void Explode()
	{
	}

	private void TrySpawnExplosion()
	{
	}

	private void ApplyDamageToTarget()
	{
	}

	private void OnDestroy()
	{
	}

	private void DisableSlashEffect()
	{
	}

	private void CacheTrailEffects()
	{
	}

	private Vector3 ClampProjectileHeight(Vector3 pos)
	{
		return default;
	}

	private Quaternion GetShooterFacingRotation()
	{
		return default;
	}

	private void HideVisibleModel()
	{
	}
}
