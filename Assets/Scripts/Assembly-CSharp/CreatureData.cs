using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class CreatureData
{
	public string key;

	public int secs_until_deload;

	public int n_LITE_instances;

	public LimbData[] limbs;

	public Color base_color;

	public string start_perk;

	public float seed;

	public List<string> creatures_that_made_me;

	public List<string> creatures_that_made_me_TRANSLATED;

	public string myName;

	public string grammatical_gender;

	public string adjective_M;

	public string adjective_F;

	public string adjective_N;

	public string noun;

	public List<string> all_possible_drops;

	public string drop1;

	public string drop2;

	public float height;

	public int torsoIndex;

	public int headIndex;

	public int handIndex;

	public int eyeIndex;

	public int mouthIndex;

	public void ClearRuntimeCaches()
	{
	}

	public void RebuildChildrenFromParents()
	{
	}

	public void ComputeDummiesFromSymmetry()
	{
	}
}
