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

	public List<string> creatures_that_made_me = new List<string>();

	public List<string> creatures_that_made_me_TRANSLATED = new List<string>();

	public string myName = "Shark";

	public string grammatical_gender = "?";

	public string adjective_M = "Untitled";

	public string adjective_F = "Untitled";

	public string adjective_N = "Untitled";

	public string noun = "Untitled";

	public List<string> all_possible_drops = new List<string>();

	public string drop1 = "";

	public string drop2 = "";

	public float height;

	public int torsoIndex;

	public int headIndex;

	public int handIndex;

	public int eyeIndex = -1;

	public int mouthIndex = -1;

	public void ClearRuntimeCaches()
	{
		if (limbs == null)
		{
			return;
		}
		for (int i = 0; i < limbs.Length; i++)
		{
			if (limbs[i] != null)
			{
				limbs[i].ClearRuntimeCaches();
			}
		}
	}

	public void RebuildChildrenFromParents()
	{
		if (limbs == null)
		{
			return;
		}
		for (int i = 0; i < limbs.Length; i++)
		{
			limbs[i].childrenIndices.Clear();
		}
		for (int j = 0; j < limbs.Length; j++)
		{
			int parentIndex = limbs[j].parentIndex;
			if (parentIndex >= 0 && parentIndex < limbs.Length)
			{
				limbs[parentIndex].childrenIndices.Add(j);
			}
		}
	}

	public void ComputeDummiesFromSymmetry()
	{
		if (limbs == null)
		{
			return;
		}
		RebuildChildrenFromParents();
		for (int i = 0; i < limbs.Length; i++)
		{
			if (limbs[i].symmetrical)
			{
				MarkSubtree(i);
			}
		}
	}

	private void MarkSubtree(int idx)
	{
		LimbData limbData = limbs[idx];
		limbData.has_dummy = true;
		for (int i = 0; i < limbData.childrenIndices.Count; i++)
		{
			MarkSubtree(limbData.childrenIndices[i]);
		}
	}
}
