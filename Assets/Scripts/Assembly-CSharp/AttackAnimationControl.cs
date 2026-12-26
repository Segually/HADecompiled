using UnityEngine;

public class AttackAnimationControl : MonoBehaviour, OrderedStart
{
	public static AttackAnimationControl Instance;

	public Material slash_effect_mat;

	public AnimationCurve slash_effect_taper_curve;

	public int slash_effect_sliceCount = 12;

	public float slash_effect_sliceDeltaTime = 0.01f;

	public float slash_effect_taperBias = 0.333f;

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
		Instance = this;
	}

	public void Start_1()
	{
	}

	private void DisableMeshRenderers(GameObject instance)
	{
		MeshRenderer[] componentsInChildren = instance.GetComponentsInChildren<MeshRenderer>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
	}

	public void CreateAttackAnimationPrefabForSampling(string item_name, SharedCreature creature)
	{
		if (creature.myCreatureModel.attack_anm_prefab != null)
		{
			Object.Destroy(creature.myCreatureModel.attack_anm_prefab.gameObject);
			creature.myCreatureModel.attack_anm_prefab = null;
		}
		string text = "";
		Color color = col_slash_default;
		switch (item_name)
		{
		case "Spirit Scythe":
			color = col_slash_spirit;
			text = "Scythe-animation";
			break;
		case "Ice Musket":
			color = col_slash_ice;
			text = "Ranged-animation";
			break;
		case "Metal Slingshot":
			color = col_slash_metal;
			text = "Ranged-animation";
			break;
		case "Titanium CurveSword":
			color = col_slash_titanium;
			text = "CurveSword-animation";
			break;
		case "Spirit Lance":
			color = col_slash_spirit;
			text = "Hasta-animation";
			break;
		case "Metal Cleaver":
			color = col_slash_metal;
			text = "BigSword-animation";
			break;
		case "Titanium Pick":
			color = col_slash_titanium;
			text = "OldTwistedSword-animation";
			break;
		case "Gold Bow":
			color = col_slash_gold;
			text = "Ranged-animation";
			break;
		case "Spirit Trident":
			color = col_slash_spirit;
			text = "Hasta-animation";
			break;
		case "Uranium Crossbow":
			color = col_slash_uranium;
			text = "Ranged-animation";
			break;
		case "Ice Hasta":
			color = col_slash_ice;
			text = "Hasta-animation";
			break;
		case "Magma Hasta":
			color = col_slash_magma;
			text = "Hasta-animation";
			break;
		case "Stone DoubleDagger":
			text = "DoubleDagger-animation";
			break;
		case "Wood Pick":
			text = "OldTwistedSword-animation";
			break;
		case "Dark SwirlSword":
			color = col_slash_dark;
			text = "SwirlSword-animation";
			break;
		case "Metal DoubleDagger":
			color = col_slash_metal;
			text = "DoubleDagger-animation";
			break;
		case "Magma SwirlSword":
			color = col_slash_magma;
			text = "SwirlSword-animation";
			break;
		case "Uranium Hasta":
			color = col_slash_uranium;
			text = "Hasta-animation";
			break;
		case "Titanium DoubleDagger":
			color = col_slash_titanium;
			text = "DoubleDagger-animation";
			break;
		case "Stone Pick":
			text = "OldTwistedSword-animation";
			break;
		case "Chaos Lance":
			color = col_slash_chaos;
			text = "Hasta-animation";
			break;
		case "Metal Boomerang":
			color = col_slash_metal;
			text = "Boomerang-animation";
			break;
		case "Gold Cleaver":
			color = col_slash_gold;
			text = "BigSword-animation";
			break;
		case "Metal Pick":
			color = col_slash_metal;
			text = "OldTwistedSword-animation";
			break;
		case "Ancient Scythe":
			color = col_slash_ancient;
			text = "Scythe-animation";
			break;
		case "Uranium Flintlock":
			color = col_slash_uranium;
			text = "Ranged-animation";
			break;
		case "Titanium Boomerang":
			color = col_slash_titanium;
			text = "Boomerang-animation";
			break;
		case "Uranium DoubleSword":
			color = col_slash_uranium;
			text = "DoubleSword-animation";
			break;
		case "Magma Musket":
			color = col_slash_magma;
			text = "Ranged-animation";
			break;
		case "Stone Pickaxe-Boomerang":
			text = "Boomerang-animation";
			break;
		case "Titanium Cleaver":
			color = col_slash_titanium;
			text = "BigSword-animation";
			break;
		case "Ice SwirlSword":
			color = col_slash_ice;
			text = "SwirlSword-animation";
			break;
		case "Ice MachineGun":
			color = col_slash_ice;
			text = "MachineGun-animation";
			break;
		case "Ancient Lance":
			color = col_slash_ancient;
			text = "Hasta-animation";
			break;
		case "Dark Scythe":
			color = col_slash_dark;
			text = "Scythe-animation";
			break;
		case "Spirit Bazooka":
			color = col_slash_spirit;
			text = "Ranged-animation";
			break;
		case "Gold DoubleSword":
			color = col_slash_gold;
			text = "DoubleSword-animation";
			break;
		case "Dark MachineGun":
			color = col_slash_dark;
			text = "MachineGun-animation";
			break;
		case "Ice DoubleSword":
			color = col_slash_ice;
			text = "DoubleSword-animation";
			break;
		case "Meteor Lance":
			color = col_slash_meteor;
			text = "Hasta-animation";
			break;
		case "Ancient Bazooka":
			color = col_slash_ancient;
			text = "Ranged-animation";
			break;
		case "Wood Slingshot":
			text = "Ranged-animation";
			break;
		case "Gold Crossbow":
			color = col_slash_gold;
			text = "Ranged-animation";
			break;
		case "Magma Flintlock":
			color = col_slash_magma;
			text = "Ranged-animation";
			break;
		case "Gold CurveSword":
			color = col_slash_gold;
			text = "CurveSword-animation";
			break;
		case "Dark Sniper":
			color = col_slash_dark;
			text = "Ranged-animation";
			break;
		case "Titanium Bow":
			color = col_slash_titanium;
			text = "Ranged-animation";
			break;
		case "Dark Hasta":
			color = col_slash_dark;
			text = "Hasta-animation";
			break;
		case "Ancient Sniper":
			color = col_slash_ancient;
			text = "Ranged-animation";
			break;
		case "Uranium CurveSword":
			color = col_slash_uranium;
			text = "CurveSword-animation";
			break;
		case "Magma DoubleSword":
			color = col_slash_magma;
			text = "DoubleSword-animation";
			break;
		case "Ancient SwirlSword":
			color = col_slash_ancient;
			text = "SwirlSword-animation";
			break;
		case "Metal Sword":
			color = col_slash_metal;
			text = "OldTwistedSword-animation";
			break;
		case "Stone Sword":
			text = "OldTwistedSword-animation";
			break;
		}
		if (text == "")
		{
			return;
		}
		ResourceControl.Instance.AsyncInstantiateAttackAnimation(text, delegate(GameObject instance)
		{
			if (creature == null || creature.myCreatureModel == null)
			{
				Object.Destroy(instance);
				return;
			}
			DisableMeshRenderers(instance);
			instance.transform.SetParent(creature.myCreatureModel.transform.parent);
			instance.transform.localPosition = creature.myCreatureModel.transform.localPosition;
			instance.transform.localRotation = Quaternion.identity;
			instance.transform.localScale = Vector3.one;
			AttackAnimationPrefab component = instance.GetComponent<AttackAnimationPrefab>();
			creature.myCreatureModel.attack_anm_prefab = component;
			component.who_instantiated_me = creature;
			component.InitAndPlay(color);
		});
	}
}
