using System.Collections.Generic;
using UnityEngine;

public class CreatureMorpherUtils : MonoBehaviour
{
	public static CreatureMorpherUtils Instance;

	public GameObject player_particle_type;

	public List<string> all_creature_names;

	public List<string> default_creature_names;

	public Dictionary<string, List<string>> premium_creature_names;

	private static bool CreatureFileExists(string creatures_path, string creatureName)
	{
		return false;
	}

	public void Init()
	{
	}

	public void LoadCreatureList()
	{
	}

	public static void GenerateCreatureLists()
	{
	}

	public void CreateMutantParticle(LiteModel model)
	{
	}

	private Color get_mutant_particle_color(int N)
	{
		return default;
	}

	public string GetRandomCreature()
	{
		return null;
	}

	public string GetRandomPremiumCreature()
	{
		return null;
	}

	public int GetCreatureIndex_(string name)
	{
		return 0;
	}

	public string GetCreatureName_(int index)
	{
		return null;
	}

	public int GetNumCreatures()
	{
		return 0;
	}

	public List<string> GetPackCreatures(string pack_name)
	{
		return null;
	}

	public void SetLocalHeight(LiteModel model, Vector3 local_origin)
	{
	}

	public void SetLocalHeight(GameObject obj, Vector3 local_origin)
	{
	}

	public void SetLocalHeight(LiteModel model, Vector3 local_origin, float extra)
	{
	}

	public void SetLocalHeight(GameObject obj, Vector3 local_origin, float extra)
	{
	}
}
