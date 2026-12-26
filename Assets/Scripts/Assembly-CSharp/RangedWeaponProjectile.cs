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

	private bool track_target_position = true;

	private Quaternion launch_rotation_offset = Quaternion.identity;

	private float yaw_spin_speed_degrees;

	private bool spawn_explosion_on_hit;

	private float explosion_size_on_hit = 1f;

	private bool use_explosion_color_override;

	private Color explosion_color_override = Color.yellow;

	public void ShootAt(float speed, Vector3 target_pos, GameObject target_obj, GameObject attacker)
	{
		this.speed = speed;
		this.target_pos = target_pos;
		this.target_pos.y = PROJECTILE_HEIGHT_Y;
		target = target_obj;
		this.attacker = attacker;
		launch_rotation_offset = Quaternion.Inverse(GetShooterFacingRotation()) * base.transform.rotation;
	}

	public void EnableSlashEffect(Color slash_color)
	{
		CacheTrailEffects();
		if (cached_slash_effect != null)
		{
			cached_slash_effect.EnableSlashEffect(slash_color);
		}
		if (cached_trail_effect != null)
		{
			cached_trail_effect.EnableSlashEffect(slash_color);
		}
	}

	public void SetYawSpinSpeed(float degrees_per_second)
	{
		yaw_spin_speed_degrees = degrees_per_second;
	}

	public void SetReturnToAttacker(bool should_return_to_attacker)
	{
		return_to_attacker = should_return_to_attacker;
	}

	public void SetBonusHitOnly(bool should_bonus_hit_only)
	{
		bonus_hit_only = should_bonus_hit_only;
	}

	public void SetTrackTargetPosition(bool should_track_target_position)
	{
		track_target_position = should_track_target_position;
	}

	public void SetSpawnExplosionOnHit(bool should_spawn_explosion_on_hit)
	{
		spawn_explosion_on_hit = should_spawn_explosion_on_hit;
	}

	public void SetExplosionSizeOnHit(float size)
	{
		explosion_size_on_hit = size;
	}

	public void SetExplosionColorOverride(Color color)
	{
		use_explosion_color_override = true;
		explosion_color_override = color;
	}

	private void FixedUpdate()
	{
		if (exploded)
		{
			return;
		}
		if (!returning_to_attacker)
		{
			if (target != null && track_target_position)
			{
				target_pos = ClampProjectileHeight(target.transform.position);
			}
		}
		else if (attacker != null)
		{
			target_pos = ClampProjectileHeight(attacker.transform.position);
		}
		else
		{
			Explode();
		}
		Vector3 vector = target_pos - base.transform.position;
		if (vector.sqrMagnitude <= 0.0001f)
		{
			Explode();
			return;
		}
		Vector3 normalized = vector.normalized;
		Quaternion quaternion = Quaternion.LookRotation(normalized, Vector3.up);
		launch_rotation_offset = Quaternion.AngleAxis(yaw_spin_speed_degrees * Time.fixedDeltaTime, Vector3.up) * launch_rotation_offset;
		base.transform.rotation = quaternion * launch_rotation_offset;
		base.transform.position += normalized * speed;
		if ((base.transform.position - target_pos).magnitude < 0.5f)
		{
			if (return_to_attacker && !returning_to_attacker)
			{
				BeginReturnToAttacker();
			}
			else
			{
				Explode();
			}
		}
	}

	private void BeginReturnToAttacker()
	{
		ApplyDamageToTarget();
		if (attacker == null)
		{
			Explode();
			return;
		}
		returning_to_attacker = true;
		target_pos = ClampProjectileHeight(attacker.transform.position);
	}

	private void Explode()
	{
		exploded = true;
		DisableSlashEffect();
		ApplyDamageToTarget();
		TrySpawnExplosion();
		if (hide_on_collide != null)
		{
			hide_on_collide.SetActive(false);
		}
		else
		{
			HideVisibleModel();
		}
		if (stop_on_collide != null)
		{
			stop_on_collide.Stop();
		}
		UnityEngine.Object.Destroy(base.gameObject, 1.5f);
	}

	private void TrySpawnExplosion()
	{
		if (spawn_explosion_on_hit && !(CombatControl.Instance == null) && !(target == null))
		{
			CombatControl.Instance.SpawnExplosion(ClampProjectileHeight(target_pos), explosion_size_on_hit, target, target, use_explosion_color_override, explosion_color_override);
		}
	}

	private void ApplyDamageToTarget()
	{
		if (damage_applied || !(attacker != null) || !(target != null))
		{
			return;
		}
		if (!bonus_hit_only)
		{
			CombatControl.Instance.CalculateHitLocally(attacker, target);
		}
		else
		{
			CombatControl.Instance.BonusHitLocally(attacker, target);
		}
		damage_applied = true;
	}

	private void OnDestroy()
	{
		DisableSlashEffect();
	}

	private void DisableSlashEffect()
	{
		CacheTrailEffects();
		if (cached_slash_effect != null)
		{
			cached_slash_effect.DisableSlashEffect();
		}
		if (cached_trail_effect != null)
		{
			cached_trail_effect.DisableSlashEffect();
		}
	}

	private void CacheTrailEffects()
	{
		if (cached_slash_effect == null)
		{
			cached_slash_effect = GetComponent<SlashEffect>();
		}
		if (cached_slash_effect == null)
		{
			cached_slash_effect = GetComponentInChildren<SlashEffect>(true);
		}
		if (cached_trail_effect == null)
		{
			cached_trail_effect = GetComponent<TrailEffect>();
		}
		if (cached_trail_effect == null)
		{
			cached_trail_effect = GetComponentInChildren<TrailEffect>(true);
		}
	}

	private Vector3 ClampProjectileHeight(Vector3 pos)
	{
		pos.y = PROJECTILE_HEIGHT_Y;
		return pos;
	}

	private Quaternion GetShooterFacingRotation()
	{
		if (attacker == null)
		{
			return base.transform.rotation;
		}
		Vector3 forward = attacker.transform.forward;
		if (forward.sqrMagnitude > 0.0001f)
		{
			return Quaternion.LookRotation(forward.normalized, Vector3.up);
		}
		return attacker.transform.rotation;
	}

	private void HideVisibleModel()
	{
		if (cached_renderers == null)
		{
			cached_renderers = GetComponentsInChildren<Renderer>(true);
		}
		Renderer[] array = cached_renderers;
		foreach (Renderer renderer in array)
		{
			if (renderer != null)
			{
				renderer.enabled = false;
			}
		}
	}
}
