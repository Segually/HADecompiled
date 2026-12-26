using System;
using System.Collections.Generic;
using UnityEngine;

public class ModularObjectControl : MonoBehaviour, OrderedStart
{
	[Serializable]
	public struct flooring_item
	{
		public string item_name;

		public GameObject particle_obj;

		public GameObject particle_obj_2;
	}

	public struct pathway_bend_type
	{
		public int sprite_index;

		public int rot;
	}

	public enum segment
	{
		top_edge = 0,
		bottom_edge = 1,
		left_edge = 2,
		right_edge = 3,
		topLeft_corner = 4,
		topRight_corner = 5,
		bottomLeft_corner = 6,
		bottomRight_corner = 7,
		center_chunk = 8,
		undefined = 9
	}

	public enum type
	{
		PATHWAYS = 0,
		WALLS = 1
	}

	public static ModularObjectControl Instance;

	private int max_modular_process;

	private Dictionary<string, pathway_bend_type> pathway_bend_types = new Dictionary<string, pathway_bend_type>();

	public flooring_item[] flooring_items;

	private Dictionary<string, GameObject> loaded_mesh_objects = new Dictionary<string, GameObject>();

	private List<string> delayed_redraws_keys = new List<string>();

	private Dictionary<string, delayed_redraw> delayed_redraws = new Dictionary<string, delayed_redraw>();

	public void Start_0()
	{
		Instance = this;
	}

	public void Start_1()
	{
		bool file_exists = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines("pathway_configurations", ref file_exists);
		if (file_exists)
		{
			pathway_bend_type value = default(pathway_bend_type);
			foreach (string item in textFileLines)
			{
				if (!Startup.StringNullOrWhitespace(item))
				{
					if (item[0] == '[')
					{
						int num = item.IndexOf(',');
						value.sprite_index = int.Parse(item.Substring(1, num - 1), Startup.parse_culture);
						value.rot = int.Parse(item.Substring(num + 1, item.Length - num - 2), Startup.parse_culture);
					}
					else
					{
						pathway_bend_types.Add(item, value);
					}
				}
			}
		}
		modular_prefabs_folder = new GameObject("Modular-prefabs");
		max_modular_process = 18;
	}

	public flooring_item GetPathwayItem(string item_name)
	{
		for (int i = 0; i < flooring_items.Length; i++)
		{
			if (flooring_items[i].item_name == item_name)
			{
				return flooring_items[i];
			}
		}
		return flooring_items[0];
	}

	public void ModularChangedAt(int x, int z, type type, string zone, int chunkX, int chunkZ)
	{
		TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.center_chunk);
		if (x == 0 && z == 0)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ - 1, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.top_edge);
		}
		else if (x == 0 && z == 9)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ + 1, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottom_edge);
		}
		else if (x == 9 && z == 0)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ - 1, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.top_edge);
		}
		else if (x == 9 && z == 9)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ + 1, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottom_edge);
		}
		else if (x == 0 && z == 1)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.right_edge);
		}
		else if (x == 0 && z == 8)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.right_edge);
		}
		else if (x == 9 && z == 1)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.left_edge);
		}
		else if (x == 9 && z == 8)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.left_edge);
		}
		else if (x == 1 && z == 0)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.top_edge);
		}
		else if (x == 1 && z == 9)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottom_edge);
		}
		else if (x == 8 && z == 0)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.top_edge);
		}
		else if (x == 8 && z == 9)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottom_edge);
		}
		else if (x == 1 && z == 1)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
		}
		else if (x == 1 && z == 8)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topLeft_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
		}
		else if (x == 8 && z == 1)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottomRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
		}
		else if (x == 8 && z == 8)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.topRight_corner);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
		}
		else if (x == 0)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
			TryRedrawAtDelayed(type, zone, chunkX - 1, chunkZ, segment.right_edge);
		}
		else if (x == 9)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
			TryRedrawAtDelayed(type, zone, chunkX + 1, chunkZ, segment.left_edge);
		}
		else if (z == 9)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ + 1, segment.bottom_edge);
		}
		else if (z == 0)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ - 1, segment.top_edge);
		}
		else if (x == 1)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.left_edge);
		}
		else if (x == 8)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.right_edge);
		}
		else if (z == 1)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.bottom_edge);
		}
		else if (z == 8)
		{
			TryRedrawAtDelayed(type, zone, chunkX, chunkZ, segment.top_edge);
		}
	}

	private void SetComplete(string chunkStr, segment set_segment, type set_type)
	{
		Chunk chunk = ChunkControl.Instance.GetChunk(chunkStr);
		string item = set_type.ToString() + "," + set_segment;
		chunk.mid_load_modulars.Remove(item);
		if (chunk.all_modulars_accounted_for && chunk.mid_load_modulars.Count == 0)
		{
			ChunkControl.Instance.ChangeChunkStatus(chunkStr, Chunk.status_t.async_building_modularsComplete);
		}
	}

	private void FixedUpdate()
	{
		if (delayed_redraws.Count == 0)
		{
			return;
		}
		int num = max_modular_process;
		while (num > 0 && delayed_redraws.Count > 0)
		{
			string key = delayed_redraws_keys[0];
			delayed_redraw delayed_redraw = delayed_redraws[key];
			num = delayed_redraw.Process(num);
			if (delayed_redraw.status == delayed_redraw.process_status.complete)
			{
				delayed_redraw.FinalizeAll();
				if (delayed_redraw.redraw_type == type.WALLS)
				{
					delayed_redraw.ProcessPaintings();
				}
				delayed_redraws.Remove(key);
				delayed_redraws_keys.RemoveAt(0);
				SetComplete(delayed_redraw.chunkStr, delayed_redraw.segment_to_redraw, delayed_redraw.redraw_type);
			}
			else if (delayed_redraw.status == delayed_redraw.process_status.no_longer_exists)
			{
				delayed_redraws.Remove(key);
				delayed_redraws_keys.RemoveAt(0);
			}
		}
	}

	public void TryRedrawAtDelayed(type redraw_type, string zone, int chunkX, int chunkZ, segment segment_to_redraw)
	{
		string text = redraw_type.ToString() + "," + zone + "," + chunkX + "," + chunkZ + "," + segment_to_redraw;
		if (delayed_redraws_keys.Contains(text))
		{
			return;
		}
		string chunkString = ChunkControl.Instance.GetChunkString(zone, chunkX, chunkZ);
		if (!ChunkControl.Instance.IsChunkFullyLoadedOrMidload(chunkString))
		{
			return;
		}
		ChunkObj chunkObj = ChunkControl.Instance.GetChunkObj(chunkString);
		Dictionary<string, GameObject> dictionary = null;
		switch (redraw_type)
		{
		case type.WALLS:
			dictionary = chunkObj.wall_segments;
			break;
		case type.PATHWAYS:
			dictionary = chunkObj.pathway_segments;
			break;
		}
		string suffix = GetSuffix(segment_to_redraw);
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, GameObject> item in dictionary)
		{
			if (item.Key.Contains(suffix))
			{
				list.Add(item.Key);
			}
		}
		foreach (string item2 in list)
		{
			if (dictionary[item2] != null)
			{
				UnityEngine.Object.Destroy(dictionary[item2]);
			}
			dictionary.Remove(item2);
		}
		delayed_redraw value = new delayed_redraw(redraw_type, zone, chunkX, chunkZ, segment_to_redraw);
		delayed_redraws.Add(text, value);
		delayed_redraws_keys.Add(text);
		ChunkControl.Instance.GetChunk(chunkString).mid_load_modulars.Add(redraw_type.ToString() + "," + segment_to_redraw);
	}

	public string GetSuffix(segment seg)
	{
		return seg switch
		{
			segment.top_edge => "-top_edge",
			segment.bottom_edge => "-bottom_edge",
			segment.left_edge => "-left_edge",
			segment.right_edge => "-right_edge",
			segment.topLeft_corner => "-topLeft_corner",
			segment.topRight_corner => "-topRight_corner",
			segment.bottomLeft_corner => "-bottomLeft_corner",
			segment.bottomRight_corner => "-bottomRight_corner",
			segment.center_chunk => "-center",
			_ => "",
		};
	}

	public void AsyncLoadModularModel(string mesh_path, Action<GameObject> on_complete)
	{
		if (!loaded_mesh_objects.ContainsKey(mesh_path))
		{
			GameObject check_not_null = modular_prefabs_folder;
			ResourceControl.Instance.AsyncInstantiateModularPrefab(mesh_path, delegate(GameObject pathway_mesh_instance)
			{
				if (check_not_null == null)
				{
					UnityEngine.Object.Destroy(pathway_mesh_instance);
				}
				else
				{
					if (!loaded_mesh_objects.ContainsKey(mesh_path))
					{
						pathway_mesh_instance.transform.SetParent(modular_prefabs_folder.transform);
						pathway_mesh_instance.name = mesh_path;
						pathway_mesh_instance.SetActive(false);
						loaded_mesh_objects.Add(mesh_path, pathway_mesh_instance);
					}
					else
					{
						UnityEngine.Object.Destroy(pathway_mesh_instance);
					}
					on_complete(pathway_mesh_instance);
				}
			});
		}
		else
		{
			on_complete(loaded_mesh_objects[mesh_path]);
		}
	}

	private void FinalizePathway(PartiallyGeneratedModularModel new_model)
	{
		string chunkString = ChunkControl.Instance.GetChunkString(new_model.zone, new_model.chunkX, new_model.chunkZ);
		ChunkObj chunkObj = ChunkControl.Instance.GetChunkObj(chunkString);
		if (chunkObj == null || chunkObj.pathway_segments.ContainsKey(new_model.unique_key))
		{
			return;
		}
		GameObject gameObject = new_model.parent;
		gameObject.SetActive(true);
		gameObject.transform.position = new Vector3(new_model.chunkX * 10, 0f, new_model.chunkZ * 10);
		gameObject.transform.SetParent(chunkObj.parent_obj.transform);
		gameObject.name = "(pathways) " + new_model.unique_key;
		chunkObj.pathway_segments.Add(new_model.unique_key, gameObject);
		GameObject particle_obj = GetPathwayItem(new_model.item.item_name).particle_obj;
		if (!(particle_obj != null))
		{
			return;
		}
		int num2 = GraphicsControl.Instance.GetNumFloorParticles(new_model.segment);
		if (num2 < 1 || new_model.filled_locations.Count < 1)
		{
			return;
		}
		int chunkX = new_model.chunkX;
		int chunkZ = new_model.chunkZ;
		List<Vector2> list = new List<Vector2>();
		foreach (Vector2 filled_location in new_model.filled_locations)
		{
			list.Add(filled_location);
		}
		while (list.Count != 0)
		{
			int index = UnityEngine.Random.Range(0, list.Count);
			Vector2 vector = list[index];
			list.RemoveAt(index);
			GameObject gameObject2 = UnityEngine.Object.Instantiate(particle_obj);
			gameObject2.transform.position = new Vector3(vector.x + 0.5f + (float)(chunkX * 10), 0f, vector.y + 0.5f + (float)(chunkZ * 10));
			gameObject2.transform.SetParent(gameObject.transform);
			num2--;
			if (num2 == 0)
			{
				break;
			}
		}
	}

	private void FinalizeWalls(PartiallyGeneratedModularModel new_model)
	{
		string chunkString = ChunkControl.Instance.GetChunkString(new_model.zone, new_model.chunkX, new_model.chunkZ);
		ChunkObj chunkObj = ChunkControl.Instance.GetChunkObj(chunkString);
		if (chunkObj == null)
		{
			return;
		}
		GameObject gameObject = new_model.parent;
		gameObject.SetActive(true);
		gameObject.transform.position = new Vector3(new_model.chunkX * 10, 0f, new_model.chunkZ * 10);
		gameObject.transform.SetParent(chunkObj.parent_obj.transform);
		if (!chunkObj.wall_segments.ContainsKey(new_model.unique_key))
		{
			gameObject.name = "(walls)" + new_model.unique_key;
			chunkObj.wall_segments.Add(new_model.unique_key, gameObject);
		}
		else
		{
			gameObject.name = "(walls) ERROR";
			chunkObj.wall_segments.Add(ShopControl.RandomString(), gameObject);
		}
		if (new_model.filled_locations.Count == 0)
		{
			return;
		}
		float num = ((new_model.item.item_name == "Palisade Wall" || new_model.item.item_name == "Tall Stone Wall") ? 2f : ((new_model.item.item_name == "Hedge Wall") ? 1.5f : 1f));
		bool[,] array = new bool[10, 10];
		foreach (Vector2 filled_location in new_model.filled_locations)
		{
			array[(int)filled_location.x, (int)filled_location.y] = true;
		}
		for (int i = 0; i < 200; i++)
		{
			int num2 = 0;
			Vector2 vector = Vector2.zero;
			Vector2 vector2 = Vector2.zero;
			for (int j = 0; j < 10; j++)
			{
				int num3 = 0;
				for (int k = 0; k < 10; k++)
				{
					if (array[k, j])
					{
						if (num3 == 0)
						{
							vector2 = new Vector2(k, j);
							num3 = 1;
						}
						else
						{
							num3++;
						}
						continue;
					}
					if (num3 > num2)
					{
						num2 = num3;
						vector = vector2;
					}
					num3 = 0;
				}
				if (num3 > num2)
				{
					num2 = num3;
					vector = vector2;
				}
			}
			int num4 = 0;
			Vector2 vector3 = Vector2.zero;
			for (int l = 0; l < 10; l++)
			{
				int num5 = 0;
				for (int m = 0; m < 10; m++)
				{
					if (array[l, m])
					{
						if (num5 == 0)
						{
							vector2 = new Vector2(l, m);
							num5 = 1;
						}
						else
						{
							num5++;
						}
						continue;
					}
					if (num5 > num4)
					{
						num4 = num5;
						vector3 = vector2;
					}
					num5 = 0;
				}
				if (num5 > num4)
				{
					num4 = num5;
					vector3 = vector2;
				}
			}
			if (num2 == 0 && num4 == 0)
			{
				break;
			}
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			if (num2 < num4)
			{
				for (int n = 0; n < num4; n++)
				{
					array[(int)vector3.x, (int)vector3.y + n] = false;
				}
				boxCollider.center = new Vector3(vector3.x + 0.5f, num * 0.5f, vector3.y + (float)num4 * 0.5f);
				boxCollider.size = new Vector3(1f, num, num4);
			}
			else
			{
				for (int num6 = 0; num6 < num2; num6++)
				{
					array[(int)vector.x + num6, (int)vector.y] = false;
				}
				boxCollider.center = new Vector3(vector.x + (float)num2 * 0.5f, num * 0.5f, vector.y + 0.5f);
				boxCollider.size = new Vector3(num2, num, 1f);
			}
		}
	}


	internal class delayed_redraw
	{
		public enum process_status
		{
			more_to_process = 0,
			complete = 1,
			no_longer_exists = 2
		}

		public type redraw_type;

		public string zone;

		public int chunkX;

		public int chunkZ;

		public segment segment_to_redraw;

		public string chunkStr;

		private string suffix;

		private List<Vector2> squares_to_process;

		private Dictionary<string, PartiallyGeneratedModularModel> partially_generated_models;

		public process_status status;

		public delayed_redraw(type redraw_type, string zone, int chunkX, int chunkZ, segment segment_to_redraw)
		{
			this.redraw_type = redraw_type;
			this.zone = zone;
			this.chunkX = chunkX;
			this.chunkZ = chunkZ;
			this.segment_to_redraw = segment_to_redraw;
			squares_to_process = GetVecList(segment_to_redraw);
			partially_generated_models = new Dictionary<string, PartiallyGeneratedModularModel>();
			suffix = Instance.GetSuffix(segment_to_redraw);
			chunkStr = ChunkControl.Instance.GetChunkString(zone, chunkX, chunkZ);
		}

		public int Process(int remaining)
		{
			if (!ChunkControl.Instance.IsChunkFullyLoadedOrMidload(chunkStr))
			{
				status = process_status.no_longer_exists;
				return remaining;
			}
			do
			{
				if (squares_to_process.Count > 0)
				{
					ProcessOne(squares_to_process[0]);
					squares_to_process.RemoveAt(0);
					remaining--;
					if (squares_to_process.Count == 0)
					{
						status = process_status.complete;
						return remaining;
					}
				}
			}
			while (remaining != 0);
			status = process_status.more_to_process;
			return remaining;
		}

		private void ProcessOne(Vector3 V)
		{
			int innerX = (int)V.x;
			int innerZ = (int)V.y;
			ChunkData chunkData = ChunkControl.Instance.GetChunkData(chunkStr);
			foreach (ChunkElement element in chunkData.GetElementsAt(innerX, innerZ))
			{
				if (redraw_type == type.PATHWAYS)
				{
					if (!inventory_ctr.Instance.GetItemBool(element.item.item_name, "is_flooring_obj"))
					{
						continue;
					}
				}
				else if (redraw_type != type.WALLS || !inventory_ctr.Instance.GetItemBool(element.item.item_name, "is_wall_obj"))
				{
					continue;
				}
				string key = element.item.item_name + suffix + "," + element.item.GetString("paint") + "," + element.item.GetString("stamp") + ",";
				PartiallyGeneratedModularModel new_model;
				if (partially_generated_models.ContainsKey(key))
				{
					new_model = partially_generated_models[key];
				}
				else
				{
					GameObject gameObject = new GameObject("incomplete modular model");
					gameObject.SetActive(false);
					new_model = new PartiallyGeneratedModularModel(gameObject, element.item, segment_to_redraw, key, zone, chunkX, chunkZ, chunkData.biome);
					partially_generated_models.Add(key, new_model);
				}
				new_model.n_required_set = false;
				string item_name = element.item.item_name;
				int x_cache = innerX;
				int z_cache = innerZ;
				if (redraw_type == type.PATHWAYS)
				{
					char[] value = new char[8]
					{
						IsFilledWithSimilarObject(zone, 1, -1, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, 1, 0, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, 1, 1, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, 0, -1, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, 0, 1, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, -1, -1, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, -1, 0, chunkX, chunkZ, innerX, innerZ, item_name),
						IsFilledWithSimilarObject(zone, -1, 1, chunkX, chunkZ, innerX, innerZ, item_name)
					};
					string key2 = new string(value);
					if (!Instance.pathway_bend_types.ContainsKey(key2))
					{
						continue;
					}
					pathway_bend_type pathway_bend_type = Instance.pathway_bend_types[key2];
					Instance.GetPathwayItem(item_name);
					int rot = pathway_bend_type.rot;
					if (pathway_bend_type.sprite_index == 1 || pathway_bend_type.sprite_index == 13)
					{
						rot = UnityEngine.Random.Range(0, 4);
					}
					else if (pathway_bend_type.sprite_index == 3)
					{
						if (rot == 0)
						{
							rot = ((UnityEngine.Random.value < 0.5f) ? 2 : 0);
						}
						else if (rot == 1)
						{
							rot = ((UnityEngine.Random.value < 0.5f) ? 3 : 1);
						}
					}
					new_model.n_required++;
					Instance.AsyncLoadModularModel("Pathway-Prefabs/" + item_name + "/" + pathway_bend_type.sprite_index + "_prefab", delegate(GameObject new_obj)
					{
						Instance.AddChildInstance(new_obj, x_cache, z_cache, rot, new_model);
						new_model.OnMeshSegmentAdded();
					});
				}
				else
				{
					bool flag = IsFilledWithSimilarObject(zone, 0, -1, chunkX, chunkZ, innerX, innerZ, item_name) == '1';
					bool flag2 = IsFilledWithSimilarObject(zone, 0, 1, chunkX, chunkZ, innerX, innerZ, item_name) == '1';
					bool flag3 = IsFilledWithSimilarObject(zone, 1, 0, chunkX, chunkZ, innerX, innerZ, item_name) == '1';
					bool flag4 = IsFilledWithSimilarObject(zone, -1, 0, chunkX, chunkZ, innerX, innerZ, item_name) == '1';
					string sprite = "0";
					int rot2 = 0;
					switch ((flag ? 1 : 0) + (flag2 ? 1 : 0) + (flag3 ? 1 : 0) + (flag4 ? 1 : 0))
					{
					case 1:
						sprite = "1";
						rot2 = (flag4 ? 3 : (flag ? 2 : (flag3 ? 1 : 0)));
						break;
					case 2:
						if (flag && flag2)
						{
							sprite = "2a";
						}
						else if (flag3 && flag4)
						{
							sprite = "2a";
							rot2 = 1;
						}
						else if (flag2 && flag4)
						{
							sprite = "2b";
						}
						else if (flag2 && flag3)
						{
							sprite = "2b";
							rot2 = 1;
						}
						else if (flag && flag3)
						{
							sprite = "2b";
							rot2 = 2;
						}
						else if (flag && flag4)
						{
							sprite = "2b";
							rot2 = 3;
						}
						break;
					case 3:
						sprite = "3";
						if (flag && flag3 && flag4)
						{
							rot2 = 1;
						}
						else if (flag && flag2 && flag3)
						{
							rot2 = 0;
						}
						else if (flag3 && flag2 && flag4)
						{
							rot2 = 3;
						}
						else if (flag && flag2 && flag4)
						{
							rot2 = 2;
						}
						break;
					case 4:
						sprite = "4b";
						break;
					}
					new_model.n_required++;
					Instance.AsyncLoadModularModel("Wall-Prefabs/" + item_name + "/" + sprite + "_prefab", delegate(GameObject new_obj)
					{
						Instance.AddChildInstance(new_obj, x_cache, z_cache, rot2, new_model);
						new_model.OnMeshSegmentAdded();
					});
				}
			}
		}

		public void FinalizeAll()
		{
			foreach (KeyValuePair<string, PartiallyGeneratedModularModel> partially_generated_model in partially_generated_models)
			{
				partially_generated_model.Value.n_required_set = true;
				if (partially_generated_model.Value.n_complete == partially_generated_model.Value.n_required)
				{
					if (inventory_ctr.Instance.GetItemBool(partially_generated_model.Value.item.item_name, "is_flooring_obj"))
					{
						Instance.FinalizePathway(partially_generated_model.Value);
					}
					else
					{
						Instance.FinalizeWalls(partially_generated_model.Value);
					}
				}
			}
		}

		public void ProcessPaintings()
		{
			List<Vector2> list = new List<Vector2>();
			switch (segment_to_redraw)
			{
			case segment.top_edge:
				for (int i = 0; i < 10; i++)
				{
					list.Add(new Vector2(i, 8f));
					list.Add(new Vector2(i, 10f));
				}
				list.Add(new Vector2(0f, 9f));
				list.Add(new Vector2(9f, 9f));
				break;
			case segment.bottom_edge:
				for (int j = 0; j < 10; j++)
				{
					list.Add(new Vector2(j, -1f));
					list.Add(new Vector2(j, 1f));
				}
				list.Add(new Vector2(0f, 0f));
				list.Add(new Vector2(9f, 0f));
				break;
			case segment.left_edge:
				for (int k = 0; k < 10; k++)
				{
					list.Add(new Vector2(-1f, k));
					list.Add(new Vector2(1f, k));
				}
				list.Add(new Vector2(0f, 0f));
				list.Add(new Vector2(0f, 9f));
				break;
			case segment.right_edge:
				for (int l = 0; l < 10; l++)
				{
					list.Add(new Vector2(8f, l));
					list.Add(new Vector2(10f, l));
				}
				list.Add(new Vector2(9f, 0f));
				list.Add(new Vector2(9f, 9f));
				break;
			case segment.topLeft_corner:
				list.Add(new Vector2(-1f, 10f));
				list.Add(new Vector2(0f, 10f));
				list.Add(new Vector2(1f, 10f));
				list.Add(new Vector2(-1f, 9f));
				list.Add(new Vector2(1f, 9f));
				list.Add(new Vector2(-1f, 8f));
				list.Add(new Vector2(0f, 8f));
				list.Add(new Vector2(1f, 8f));
				break;
			case segment.topRight_corner:
				list.Add(new Vector2(8f, 10f));
				list.Add(new Vector2(9f, 10f));
				list.Add(new Vector2(10f, 10f));
				list.Add(new Vector2(8f, 9f));
				list.Add(new Vector2(10f, 9f));
				list.Add(new Vector2(8f, 8f));
				list.Add(new Vector2(9f, 8f));
				list.Add(new Vector2(10f, 8f));
				break;
			case segment.bottomLeft_corner:
				list.Add(new Vector2(-1f, 1f));
				list.Add(new Vector2(0f, 1f));
				list.Add(new Vector2(1f, 1f));
				list.Add(new Vector2(-1f, 0f));
				list.Add(new Vector2(1f, 0f));
				list.Add(new Vector2(-1f, -1f));
				list.Add(new Vector2(0f, -1f));
				list.Add(new Vector2(1f, -1f));
				break;
			case segment.bottomRight_corner:
				list.Add(new Vector2(8f, 1f));
				list.Add(new Vector2(9f, 1f));
				list.Add(new Vector2(10f, 1f));
				list.Add(new Vector2(8f, 0f));
				list.Add(new Vector2(10f, 0f));
				list.Add(new Vector2(8f, -1f));
				list.Add(new Vector2(9f, -1f));
				list.Add(new Vector2(10f, -1f));
				break;
			case segment.center_chunk:
				for (int m = -1; m < 11; m++)
				{
					for (int n = -1; n < 11; n++)
					{
						list.Add(new Vector2(m, n));
					}
				}
				break;
			}
			foreach (Vector2 item in list)
			{
				int num = (int)item.x;
				int num2 = (int)item.y;
				int num3 = chunkX - ((num == -1) ? 1 : 0);
				int num4 = chunkZ - ((num2 == -1) ? 1 : 0);
				int num5 = ((num == -1) ? 9 : num);
				int num6 = ((num2 == -1) ? 9 : num2);
				if (num5 == 10)
				{
					num3++;
					num5 = 0;
				}
				if (num6 == 10)
				{
					num4++;
					num6 = 0;
				}
				string chunkString = ChunkControl.Instance.GetChunkString(zone, num3, num4);
				if (!ChunkControl.Instance.IsChunkFullyLoadedOrMidload(chunkString))
				{
					continue;
				}
				ChunkData chunkData = ChunkControl.Instance.GetChunkData(chunkString);
				ChunkObj chunkObj = ChunkControl.Instance.GetChunkObj(chunkString);
				InventoryItem inventoryItem = null;
				foreach (ChunkElement item2 in chunkData.GetElementsAt(num5, num6))
				{
					if (item2.item.item_name == "Painting")
					{
						inventoryItem = item2.item;
						break;
					}
				}
				if (inventoryItem != null)
				{
					GameObject buildableInstanceByItem = chunkObj.GetBuildableInstanceByItem(num5, num6, inventoryItem);
					if (buildableInstanceByItem != null)
					{
						ConstructionControl.Instance.SnapPainting(buildableInstanceByItem, num3, num4, num5, num6);
					}
				}
			}
		}

		private List<Vector2> GetVecList(segment seg)
		{
			List<Vector2> list = new List<Vector2>();
			switch (seg)
			{
			case segment.top_edge:
				for (int i = 1; i < 9; i++)
				{
					list.Add(new Vector2(i, 9f));
				}
				break;
			case segment.bottom_edge:
				for (int j = 1; j < 9; j++)
				{
					list.Add(new Vector2(j, 0f));
				}
				break;
			case segment.left_edge:
				for (int k = 1; k < 9; k++)
				{
					list.Add(new Vector2(0f, k));
				}
				break;
			case segment.right_edge:
				for (int l = 1; l < 9; l++)
				{
					list.Add(new Vector2(9f, l));
				}
				break;
			case segment.topLeft_corner:
				list.Add(new Vector2(0f, 9f));
				break;
			case segment.topRight_corner:
				list.Add(new Vector2(9f, 9f));
				break;
			case segment.bottomLeft_corner:
				list.Add(new Vector2(0f, 0f));
				break;
			case segment.bottomRight_corner:
				list.Add(new Vector2(9f, 0f));
				break;
			case segment.center_chunk:
				for (int m = 1; m < 9; m++)
				{
					for (int n = 1; n < 9; n++)
					{
						list.Add(new Vector2(m, n));
					}
				}
				break;
			}
			return list;
		}

		private char IsFilledWithSimilarObject(string zone, int diffZ, int diffX, int chunkX, int chunkZ, int innerX, int innerZ, string curr_item)
		{
			int num = innerX + diffX;
			int num2 = innerZ + diffZ;
			if (num < 0)
			{
				chunkX--;
				num += 10;
			}
			else if (num > 9)
			{
				chunkX++;
				num -= 10;
			}
			if (num2 < 0)
			{
				chunkZ--;
				num2 += 10;
			}
			else if (num2 > 9)
			{
				chunkZ++;
				num2 -= 10;
			}
			string chunkString = ChunkControl.Instance.GetChunkString(zone, chunkX, chunkZ);
			if (ChunkControl.Instance.IsChunkFullyLoadedOrMidload(chunkString))
			{
				foreach (ChunkElement item in ChunkControl.Instance.GetChunkData(chunkString).GetElementsAt(num, num2))
				{
					string item_name = item.item.item_name;
					if (curr_item == "Dirt Path" || curr_item == "Cobblestone Path" || curr_item == "Stone Bricks" || curr_item == "Bouncy Floor")
					{
						if (item_name == "Dirt Path" || item_name == "Cobblestone Path" || item_name == "Stone Bricks" || item_name == "Bouncy Floor")
						{
							return '1';
						}
					}
					else if (curr_item == item_name)
					{
						return '1';
					}
				}
			}
			return '0';
		}
	}


	internal class PartiallyGeneratedModularModel
	{
		public segment segment;

		public string unique_key;

		public InventoryItem item;

		public GameObject parent;

		public PartiallyGeneratedModularModelSubObj[] sub_objects;

		public string zone;

		public int chunkX;

		public int chunkZ;

		public int biome_id;

		public List<Vector2> filled_locations = new List<Vector2>();

		public int n_complete;

		public int n_required;

		public bool n_required_set;

		public PartiallyGeneratedModularModel(GameObject parent, InventoryItem item, segment segment, string unique_key, string zone, int chunkX, int chunkZ, int biome_id)
		{
			this.parent = parent;
			this.item = item;
			this.segment = segment;
			this.unique_key = unique_key;
			this.zone = zone;
			this.biome_id = biome_id;
			this.chunkX = chunkX;
			this.chunkZ = chunkZ;
			sub_objects = new PartiallyGeneratedModularModelSubObj[0];
		}

		public void OnMeshSegmentAdded()
		{
			n_complete++;
			if (n_required_set && n_complete == n_required)
			{
				if (inventory_ctr.Instance.GetItemBool(item.item_name, "is_flooring_obj"))
				{
					Instance.FinalizePathway(this);
				}
				else
				{
					Instance.FinalizeWalls(this);
				}
			}
		}
	}


	internal class PartiallyGeneratedModularModelSubObj
	{
		public List<Vector3> vertices = new List<Vector3>();

		public List<List<int>> multi_mat_triangles_ = new List<List<int>>();

		public List<Vector3> normals = new List<Vector3>();

		public List<List<Vector2>> multi_UVs = new List<List<Vector2>>();
	}


	private GameObject modular_prefabs_folder;


	private void AddChildInstance(GameObject loaded_prefab, int x, int z, int rot, PartiallyGeneratedModularModel new_model, bool suppress_stamp = false)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(loaded_prefab);
		gameObject.SetActive(true);
		gameObject.transform.SetParent(new_model.parent.transform);
		gameObject.transform.localPosition = new Vector3((float)x + 0.5f, 0f, (float)z + 0.5f);
		gameObject.transform.rotation = Quaternion.Euler(0f, rot * -90, 0f);
		new_model.filled_locations.Add(new Vector2(x, z));
		PaintableObject component = gameObject.GetComponent<PaintableObject>();
		string paint = new_model.item.GetString("paint");
		BanditCampsControl.Instance.ModifyIfBanditPaint(ref paint, new_model.item.item_name, new_model.item.GetString("bandit_camp_instance"));
		if (paint == "")
		{
			bool flag = ChunkControl.Instance.player_zone == "overworld";
			string item_name = new_model.item.item_name;
			int num = -1;
			if (item_name == "Dirt Path" || item_name == "Cobblestone Path" || item_name == "Stone Bricks")
			{
				if (flag)
				{
					num = new_model.biome_id;
				}
				else
				{
					switch (ZoneDataControl.Instance.curr_zonedata.house_item.item_name)
					{
					case "Grass Cave Entrance":
						num = 0;
						break;
					case "Snow Cave Entrance":
					case "Magic Bean":
					case "Pocket World Snow":
						num = 1;
						break;
					case "Desert Cave Entrance":
						num = 2;
						break;
					case "Evergreen Cave Entrance":
					case "Pocket World Evergreen":
						num = 3;
						break;
					case "Ocean Cave Entrance":
						num = 4;
						break;
					case "Swamp Cave Entrance":
					case "Spooky Well":
						num = 6;
						break;
					}
				}
			}
			string text = null;
			if (item_name == "Dirt Path")
			{
				switch (num)
				{
				case 0:
					text = "Biome - Dirt on Grass";
					break;
				case 1:
					text = "Biome - Dirt on Snow";
					break;
				case 2:
					text = "Biome - Dirt on Desert";
					break;
				case 3:
					text = "Biome - Dirt on Evergreen";
					break;
				case 4:
				case 5:
					text = "Biome - Dirt on Ocean";
					break;
				case 6:
				case 7:
					text = "Biome - Dirt on Swamp";
					break;
				case 8:
					text = "Biome - Dirt on Woodlands";
					break;
				case 9:
					text = "Biome - Dirt on Sakura";
					break;
				}
			}
			else if (item_name == "Cobblestone Path")
			{
				switch (num)
				{
				case 0:
					text = "Biome - Cobble on Grass";
					break;
				case 1:
					text = "Biome - Cobble on Snow";
					break;
				case 2:
					text = "Biome - Cobble on Desert";
					break;
				case 3:
					text = "Biome - Cobble on Evergreen";
					break;
				case 4:
				case 5:
					text = "Biome - Cobble on Ocean";
					break;
				case 6:
				case 7:
					text = "Biome - Cobble on Swamp";
					break;
				case 8:
					text = "Biome - Cobble on Woodlands";
					break;
				case 9:
					text = "Biome - Cobble on Sakura";
					break;
				}
			}
			else if (item_name == "Stone Bricks")
			{
				switch (num)
				{
				case 0:
					text = "Biome - Slab on Grass";
					break;
				case 1:
					text = "Biome - Slab on Snow";
					break;
				case 2:
					text = "Biome - Slab on Desert";
					break;
				case 3:
					text = "Biome - Slab on Evergreen";
					break;
				case 4:
				case 5:
					text = "Biome - Slab on Ocean";
					break;
				case 6:
				case 7:
					text = "Biome - Slab on Swamp";
					break;
				case 8:
					text = "Biome - Slab on Woodlands";
					break;
				case 9:
					text = "Biome - Slab on Sakura";
					break;
				}
			}
			paint = text ?? inventory_ctr.Instance.GetPaintFromItemOrUseDefault(new_model.item);
		}
		string stampFromItem = inventory_ctr.Instance.GetStampFromItem(new_model.item);
		component.Colorize(paint, suppress_stamp ? "" : stampFromItem, inventory_ctr.Instance.GetLayoutItemFromItem(new_model.item.item_name), new_model.item.item_name);
	}


	public void CreateExampleFloor(InventoryItem display_item, string paint_str, string stamp_str, string paint_layout_item, Action<GameObject> on_model_ready)
	{
		int n_to_load = 3;
		GameObject mesh5 = null;
		GameObject mesh9 = null;
		GameObject mesh13 = null;
		Action on_all_loaded = delegate
		{
			GameObject gameObject = new GameObject("inv_pathway_parent");
			gameObject.transform.localScale = Vector3.one;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localPosition = Vector3.zero;
			GameObject gameObject2 = new GameObject("outer_ring");
			gameObject2.transform.SetParent(gameObject.transform);
			gameObject2.transform.localScale = Vector3.one;
			gameObject2.transform.localRotation = Quaternion.identity;
			gameObject2.transform.localPosition = Vector3.zero;
			GameObject gameObject3 = new GameObject("inner_square");
			gameObject3.transform.SetParent(gameObject.transform);
			gameObject3.transform.localScale = Vector3.one;
			gameObject3.transform.localRotation = Quaternion.identity;
			gameObject3.transform.localPosition = Vector3.zero;
			PartiallyGeneratedModularModel new_model = new PartiallyGeneratedModularModel(gameObject2, display_item, segment.undefined, "", "", -1, -1, -1);
			AddChildInstance(mesh5, -1, -1, 1, new_model, true);
			AddChildInstance(mesh5, 1, -1, 2, new_model, true);
			AddChildInstance(mesh5, -1, 1, 0, new_model, true);
			AddChildInstance(mesh5, 1, 1, 3, new_model, true);
			AddChildInstance(mesh9, 0, -1, 2, new_model, true);
			AddChildInstance(mesh9, -1, 0, 1, new_model, true);
			AddChildInstance(mesh9, 1, 0, 3, new_model, true);
			AddChildInstance(mesh9, 0, 1, 0, new_model, true);
			PartiallyGeneratedModularModel new_model2 = new PartiallyGeneratedModularModel(gameObject3, display_item, segment.undefined, "", "", -1, -1, -1);
			AddChildInstance(mesh13, 0, 0, 2, new_model2);
			on_model_ready?.Invoke(gameObject);
		};
		AsyncLoadModularModel("Pathway-Prefabs/" + display_item.item_name + "/5_prefab", delegate(GameObject new_mesh)
		{
			mesh5 = new_mesh;
			if (--n_to_load == 0)
			{
				on_all_loaded?.Invoke();
			}
		});
		AsyncLoadModularModel("Pathway-Prefabs/" + display_item.item_name + "/9_prefab", delegate(GameObject new_mesh)
		{
			mesh9 = new_mesh;
			if (--n_to_load == 0)
			{
				on_all_loaded?.Invoke();
			}
		});
		AsyncLoadModularModel("Pathway-Prefabs/" + display_item.item_name + "/13_prefab", delegate(GameObject new_mesh)
		{
			mesh13 = new_mesh;
			if (--n_to_load == 0)
			{
				on_all_loaded?.Invoke();
			}
		});
	}


	public void CreateExampleWall(InventoryItem display_item, Action<GameObject> on_model_ready)
	{
		int n_to_load = 1;
		GameObject mesh1 = null;
		Action on_all_loaded = delegate
		{
			GameObject gameObject = new GameObject("example_wall_instance");
			gameObject.transform.localScale = Vector3.one;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localPosition = Vector3.zero;
			PartiallyGeneratedModularModel new_model = new PartiallyGeneratedModularModel(gameObject, display_item, segment.undefined, "", "", -1, -1, -1);
			Instance.AddChildInstance(mesh1, 0, 0, 0, new_model);
			Instance.AddChildInstance(mesh1, 1, 0, 2, new_model);
			on_model_ready?.Invoke(gameObject);
		};
		Instance.AsyncLoadModularModel("Wall-Prefabs/" + display_item.item_name + "/1_prefab", delegate(GameObject new_mesh)
		{
			mesh1 = new_mesh;
			if (--n_to_load == 0)
			{
				on_all_loaded?.Invoke();
			}
		});
	}


	public void CreateMouseFloor(Action<GameObject> mouse_model_ready)
	{
		GameObject parent = new GameObject();
		parent.transform.localScale = Vector3.one;
		parent.transform.localRotation = Quaternion.identity;
		parent.transform.localPosition = Vector3.zero;
		AsyncLoadModularModel("Pathway-Prefabs/" + inventory_ctr.Instance.ITEM_USING.item_name + "/1_prefab", delegate(GameObject new_mesh)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(new_mesh);
			gameObject.transform.SetParent(parent.transform);
			gameObject.transform.localScale = Vector3.one;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.SetActive(true);
			for (int i = 0; i < gameObject.transform.childCount; i++)
			{
				gameObject.transform.GetChild(i).gameObject.tag = "MouseObjCutout";
			}
			mouse_model_ready?.Invoke(parent);
		});
	}


	public void CreateMouseWall(Action<GameObject> mouse_model_ready)
	{
		GameObject parent = new GameObject();
		parent.transform.localScale = Vector3.one;
		parent.transform.localRotation = Quaternion.identity;
		parent.transform.localPosition = Vector3.zero;
		Instance.AsyncLoadModularModel("Wall-Prefabs/" + inventory_ctr.Instance.ITEM_USING.item_name + "/0_prefab", delegate(GameObject new_mesh)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(new_mesh);
			gameObject.transform.SetParent(parent.transform);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			gameObject.SetActive(true);
			mouse_model_ready?.Invoke(parent);
		});
	}
}
