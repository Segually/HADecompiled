using UnityEngine;

public class PerkAnimation : MonoBehaviour
{
	public GameObject currently_animating;

	public PerkData perk_data;

	public int perk_level;

	public Vector3 original_localPosition;

	public Quaternion original_localRotation;

	public Vector3 original_localScale;

	public bool EffectOnTargetRangeCheck;

	public bool EffectOnTarget2RangeCheck;

	public void TriggerEffectOnTarget()
	{
		if (EffectsOnTarget != null)
		{
			string[] array = EffectsOnTarget;
			foreach (string str in array)
			{
				TriggerEffectOnTargetGeneric(str, EffectOnTargetRangeCheck);
			}
		}
	}

	public void TriggerEffectOnTarget2()
	{
		if (EffectsOnTarget2 != null)
		{
			string[] array = EffectsOnTarget2;
			foreach (string str in array)
			{
				TriggerEffectOnTargetGeneric(str, EffectOnTarget2RangeCheck);
			}
		}
	}

	private void TriggerEffectOnTargetGeneric(string str, bool range_check)
	{
		if (str == "" || currently_animating == null)
		{
			return;
		}
		string combat_name = currently_animating.GetComponent<Combatant>().combat_name;
		int caster_level = ((currently_animating.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature) ? currently_animating.GetComponent<SharedCreature>().level : 1);
		if (currently_animating.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature && currently_animating.GetComponent<SharedCreature>().is_local_mob && currently_animating.GetComponent<CreatureBrain>().main_target != null)
		{
			string effect_name = str.Replace("[", "").Replace("]", "");
			if (!range_check || currently_animating.GetComponent<CreatureBrain>().CloseEnoughToStrike())
			{
				currently_animating.GetComponent<CreatureBrain>().main_target.GetComponent<PerkReceiver>().ApplyPerkEffect(false, effect_name, perk_data, perk_level, combat_name, caster_level, true);
			}
		}
	}

	public void TriggerEffectOnSelf()
	{
		if (EffectsOnSelf != null)
		{
			string[] array = EffectsOnSelf;
			foreach (string str in array)
			{
				TriggerEffectOnSelfGeneric(str);
			}
		}
	}

	public void TriggerEffectOnSelf2()
	{
		if (EffectsOnSelf2 != null)
		{
			string[] array = EffectsOnSelf2;
			foreach (string str in array)
			{
				TriggerEffectOnSelfGeneric(str);
			}
		}
	}

	private void TriggerEffectOnSelfGeneric(string str)
	{
		if (str == "" || currently_animating == null)
		{
			return;
		}
		string combat_name = currently_animating.GetComponent<Combatant>().combat_name;
		int caster_level = ((currently_animating.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature) ? currently_animating.GetComponent<SharedCreature>().level : 1);
		if (currently_animating.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature && currently_animating.GetComponent<SharedCreature>().is_local_mob)
		{
			string effect_name = str.Replace("[", "").Replace("]", "");
			currently_animating.GetComponent<PerkReceiver>().ApplyPerkEffect(false, effect_name, perk_data, perk_level, combat_name, caster_level, true);
		}
	}

	public void AnimationComplete()
	{
		if (currently_animating == null)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			currently_animating.GetComponent<PerkReceiver>().PerkAnimationComplete();
		}
	}


	public string[] EffectsOnTarget;


	public string[] EffectsOnTarget2;


	public string[] EffectsOnSelf;


	public string[] EffectsOnSelf2;
}
