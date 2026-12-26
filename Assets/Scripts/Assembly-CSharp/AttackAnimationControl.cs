using UnityEngine;

public class AttackAnimationControl : MonoBehaviour, OrderedStart
{
	public static AttackAnimationControl Instance;

	public Material slash_effect_mat;

	public AnimationCurve slash_effect_taper_curve;

	public int slash_effect_sliceCount;

	public float slash_effect_sliceDeltaTime;

	public float slash_effect_taperBias;

	public Color col_slash_default;

	public Color col_slash_metal;

	public Color col_slash_titanium;

	public Color col_slash_gold;

	public Color col_slash_uranium;

	public Color col_slash_magma;

	public Color col_slash_ice;

	public Color col_slash_dark;

	public Color col_slash_ancient;

	public Color col_slash_spirit;

	public Color col_slash_chaos;

	public Color col_slash_meteor;

	public void Start_0()
	{
	}

	public void Start_1()
	{
	}

	private void DisableMeshRenderers(GameObject instance)
	{
	}

	public void CreateAttackAnimationPrefabForSampling(string item_name, SharedCreature creature)
	{
	}
}
