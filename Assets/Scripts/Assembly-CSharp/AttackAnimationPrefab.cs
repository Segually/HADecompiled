using UnityEngine;

public class AttackAnimationPrefab : MonoBehaviour
{
	private Animation anm;

	private bool is_playing;

	public SharedCreature who_instantiated_me;

	public GameObject the_weapon;

	public GameObject the_weapon2;

	public GameObject entire_creature;

	public bool slash_effect_enabled;

	public bool slash_effect2_enabled;

	public Color slash_col;

	public void HitNow()
	{
		if (who_instantiated_me != null)
		{
			who_instantiated_me.AttemptHit();
		}
	}

	public void BonusHit()
	{
		if (who_instantiated_me != null)
		{
			who_instantiated_me.AttemptBonusHit();
		}
	}

	public void InitAndPlay(Color slash_col)
	{
		this.slash_col = slash_col;
		anm = GetComponent<Animation>();
		anm.Play();
		is_playing = true;
	}

	public float GetBlendAmount()
	{
		if (anm == null || !is_playing || anm.clip == null)
		{
			return 0f;
		}
		float num = Mathf.Clamp01(anm[anm.clip.name].normalizedTime);
		if (num < 0.1f)
		{
			return Mathf.Clamp01(num / 0.1f);
		}
		if (num <= 0.8f)
		{
			return 1f;
		}
		return Mathf.Clamp01((num - 1f) / -0.19999999f);
	}

	private void Update()
	{
		if (is_playing && !anm.isPlaying)
		{
			if (who_instantiated_me != null)
			{
				who_instantiated_me.OnAttackAnimationComplete();
			}
			Object.Destroy(base.gameObject);
		}
	}
}
