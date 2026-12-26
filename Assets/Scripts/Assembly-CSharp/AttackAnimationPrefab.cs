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
	}

	public void BonusHit()
	{
	}

	public void InitAndPlay(Color slash_col)
	{
	}

	public float GetBlendAmount()
	{
		return 0f;
	}

	private void Update()
	{
	}
}
