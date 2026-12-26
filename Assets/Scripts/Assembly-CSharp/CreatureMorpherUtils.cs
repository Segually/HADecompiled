using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class CreatureMorpherUtils : MonoBehaviour
{
	public static CreatureMorpherUtils Instance;

	public GameObject player_particle_type;

	public List<string> all_creature_names = new List<string>();

	public List<string> default_creature_names = new List<string>();

	public Dictionary<string, List<string>> premium_creature_names = new Dictionary<string, List<string>>();

	private static bool CreatureFileExists(string creatures_path, string creatureName)
	{
		if (File.Exists(Path.Combine(creatures_path, creatureName + ".json")))
		{
			return true;
		}
		return File.Exists(Path.Combine(creatures_path, creatureName + ".txt"));
	}

	public void Init()
	{
	}

	public void LoadCreatureList()
	{
		bool success = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines("AutoGen/(Auto Gen) Creatures List Default", ref success);
		if (success)
		{
			foreach (string item in textFileLines)
			{
				if (!Startup.StringNullOrWhitespace(item))
				{
					all_creature_names.Add(item);
					default_creature_names.Add(item);
				}
			}
		}
		success = false;
		textFileLines = ResourceControl.Instance.GetTextFileLines("AutoGen/(Auto Gen) Creatures List Premium", ref success);
		if (!success)
		{
			return;
		}
		string key = "";
		for (int i = 0; i < textFileLines.Count; i++)
		{
			string text = textFileLines[i];
			if (Startup.StringNullOrWhitespace(text))
			{
				continue;
			}
			if (text[0] == '[')
			{
				key = text.Replace("[", "").Replace("]", "");
				continue;
			}
			all_creature_names.Add(text);
			if (!premium_creature_names.ContainsKey(key))
			{
				premium_creature_names.Add(key, new List<string>());
			}
			premium_creature_names[key].Add(text);
		}
	}

	public static void GenerateCreatureLists()
	{
		string text = Application.dataPath + "/SYNCHRONOUS/TextFiles/AutoGen/";
		string text2 = Application.dataPath + "/SYNCHRONOUS/TextFiles/creatures";
		string path = Application.dataPath + "/SYNCHRONOUS/TextFiles/PurchaseStructs";
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		HashSet<string> hashSet = new HashSet<string>();
		string[] files = Directory.GetFiles(text2);
		foreach (string text3 in files)
		{
			string text8 = Path.GetExtension(text3).ToLower();
			if (text8 == ".json" || text8 == ".txt")
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text3);
				if (!hashSet.Contains(fileNameWithoutExtension))
				{
					hashSet.Add(fileNameWithoutExtension);
					list.Add(fileNameWithoutExtension);
				}
			}
		}
		files = Directory.GetFiles(path);
		foreach (string text4 in files)
		{
			if (!(Path.GetExtension(text4) == ".txt"))
			{
				continue;
			}
			list2.Add("[" + Path.GetFileNameWithoutExtension(text4) + "]");
			string[] array = File.ReadAllLines(text4);
			foreach (string text5 in array)
			{
				int num = text5.IndexOf('=');
				if (num == -1)
				{
					continue;
				}
				string text6 = text5.Substring(0, num - 1);
				string text7 = text5.Substring(num + 2, text5.Length - (num + 2));
				if (text6 == "animal0" || text6 == "animal1" || text6 == "animal2" || text6 == "animal3" || text6 == "animal4")
				{
					if (!CreatureFileExists(text2, text7))
					{
						Debug.Log("ERROR: '" + text7 + "' DOES NOT EXIST IN '" + Path.GetFileNameWithoutExtension(text4) + "'");
					}
					else
					{
						list2.Add(text7);
					}
					list.Remove(text7);
				}
			}
			list2.Add("");
		}
		Startup.WriteOnlyIfChanged(text + "(Auto Gen) Creatures List Premium.txt", list2.ToArray());
		Startup.WriteOnlyIfChanged(text + "(Auto Gen) Creatures List Default.txt", list.ToArray());
	}

	public void CreateMutantParticle(LiteModel model)
	{
		int count = model.original.creatures_that_made_me.Count;
		if (count != 2)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(player_particle_type);
			gameObject.transform.SetParent(model.transform);
			gameObject.transform.localScale = Vector3.one;
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.GetComponent<ParticleSystem>().startColor = get_mutant_particle_color(count - 2);
		}
	}

	private Color get_mutant_particle_color(int N)
	{
		switch (N)
		{
		case 1:
			return new Color(0f, 1f, 0f, 1f);
		case 2:
			return new Color(0.2f, 0.2f, 1f, 1f);
		case 3:
			return new Color(0f, 1f, 1f, 1f);
		case 4:
			return new Color(0.7f, 0.2f, 1f, 1f);
		case 5:
			return new Color(1f, 0f, 0f, 1f);
		default:
			return new Color(1f, 1f, 0f, 1f);
		}
	}

	public string GetRandomCreature()
	{
		return all_creature_names[UnityEngine.Random.Range(0, all_creature_names.Count)];
	}

	public string GetRandomPremiumCreature()
	{
		List<string> list = new List<string>(premium_creature_names.Keys);
		List<string> list2 = premium_creature_names[list[UnityEngine.Random.Range(0, premium_creature_names.Count)]];
		return list2[UnityEngine.Random.Range(0, list2.Count)];
	}

	public int GetCreatureIndex_(string name)
	{
		int num = all_creature_names.IndexOf(name);
		if (num != -1)
		{
			return num;
		}
		return all_creature_names.IndexOf("crab");
	}

	public string GetCreatureName_(int index)
	{
		if (index >= 0 && index < all_creature_names.Count)
		{
			return all_creature_names[index];
		}
		return "crab";
	}

	public int GetNumCreatures()
	{
		return all_creature_names.Count;
	}

	public List<string> GetPackCreatures(string pack_name)
	{
		return premium_creature_names[pack_name];
	}

	public void SetLocalHeight(LiteModel model, Vector3 local_origin)
	{
		model.ApplyOrStoreLocalHeight(local_origin, 0f);
	}

	public void SetLocalHeight(GameObject obj, Vector3 local_origin)
	{
		LiteModel component = obj.GetComponent<LiteModel>();
		if (component != null)
		{
			component.ApplyOrStoreLocalHeight(local_origin, 0f);
		}
	}

	public void SetLocalHeight(LiteModel model, Vector3 local_origin, float extra)
	{
		model.ApplyOrStoreLocalHeight(local_origin, extra);
	}

	public void SetLocalHeight(GameObject obj, Vector3 local_origin, float extra)
	{
		LiteModel component = obj.GetComponent<LiteModel>();
		if (component != null)
		{
			component.ApplyOrStoreLocalHeight(local_origin, extra);
		}
	}
}
