using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class CreatureMorpher : MonoBehaviour
{
	private sealed class PendingHybridInstance
	{
		public LiteModel model;

		public bool no_fog;
	}

	private sealed class PendingHybridBuild
	{
		public string key;

		public List<string> parents;

		public readonly List<PendingHybridInstance> waiters = new List<PendingHybridInstance>();
	}

	private sealed class PendingVisualHydration
	{
		public LiteModel model;

		public CreatureData data;

		public bool no_fog;
	}

	[Serializable]
	private sealed class CreatureSaveDataJson
	{
		public float height;

		public BaseColorJson baseColor;

		public string startPerk;

		public float seed;

		public CreatureNamesJson names;

		public CreatureDropsJson drops;

		public List<LimbSaveDataJson> limbs;
	}

	[Serializable]
	private sealed class BaseColorJson
	{
		public float r;

		public float g;

		public float b;

		public float a = 1f;
	}

	[Serializable]
	private sealed class CreatureNamesJson
	{
		public string adjective;

		public string noun;

		public string name_Portugese;

		public string adjective_M_Portugese;

		public string noun_Portugese;

		public string name_Russian;

		public string adjective_M_Russian;

		public string noun_Russian;

		public string name_Indonesian;

		public string adjective_Indonesian;

		public string noun_Indonesian;

		public string name_Spanish;

		public string adjective_M_Spanish;

		public string noun_Spanish;

		public string name_Thai;

		public string adjective_Thai;

		public string noun_Thai;

		public string adjective_F_Portugese;

		public string adjective_F_Russian;

		public string adjective_F_Spanish;

		public string gender_Portugese;

		public string gender_Russian;

		public string gender_Spanish;

		public string adjective_N_Russian;

		public string name_Arabic;

		public string noun_Arabic;

		public string adjective_M_Arabic;

		public string adjective_F_Arabic;

		public string gender_Arabic;

		public string name_German;

		public string noun_German;

		public string adjective_M_German;

		public string adjective_F_German;

		public string adjective_N_German;

		public string gender_German;

		public string name_Japanese;

		public string noun_Japanese;

		public string adjective_Japanese;

		public string name_Korean;

		public string noun_Korean;

		public string adjective_Korean;

		public string name_Polish;

		public string noun_Polish;

		public string adjective_M_Polish;

		public string adjective_F_Polish;

		public string adjective_N_Polish;

		public string gender_Polish;

		public string name_Turkish;

		public string noun_Turkish;

		public string adjective_Turkish;

		public string name_Vietnamese;

		public string noun_Vietnamese;

		public string adjective_Vietnamese;

		public string name_French;

		public string noun_French;

		public string adjective_M_French;

		public string adjective_F_French;

		public string gender_French;

		public string name_Italian;

		public string noun_Italian;

		public string adjective_M_Italian;

		public string adjective_F_Italian;

		public string gender_Italian;
	}

	[Serializable]
	private sealed class CreatureDropsJson
	{
		public string drop_1;

		public string drop_2;

		public string drop_3;

		public string drop_4;

		public string drop_5;
	}

	[Serializable]
	private sealed class LimbSaveDataJson
	{
		public string compName;

		public bool isDecorative;

		public bool symmetrical;

		public bool invertSymmAnm;

		public bool inherit;

		public bool hideOnHat;

		public string localScaleCsv;

		public string visualLocalPositionCsv;

		public int parentIndex = -1;

		public string hsvValuesCsv;

		public string textureName;

		public List<AnimationSaveDataJson> animations;
	}

	[Serializable]
	private sealed class AnimationSaveDataJson
	{
		public List<KeyframeSaveDataJson> frames;
	}

	[Serializable]
	private sealed class KeyframeSaveDataJson
	{
		public string rotationCsv;

		public string snapPositionCsv;
	}

	public static CreatureMorpher Instance;

	public Material limb_material;

	public Material limb_material_NOFOG;

	public Material limb_material_INSTANCING;

	public Material limb_material_NOFOG_INSTANCING;

	public Material decorative_material;

	public Material decorative_material_NOFOG;

	public Material decorative_material_INSTANCING;

	public Material decorative_material_NOFOG_INSTANCING;

	public Mesh limb_mesh;

	public Mesh decorative_mesh;

	public Mesh decorative_mesh_dummy;

	public static float animation_choppiness = 1f;

	private Dictionary<string, CreatureData> hybrid_prefabs = new Dictionary<string, CreatureData>();

	private Dictionary<string, CreatureData> plain_creature_cache = new Dictionary<string, CreatureData>();

	private readonly Queue<PendingHybridBuild> queued_hybrid_builds = new Queue<PendingHybridBuild>();

	private readonly Dictionary<string, PendingHybridBuild> hybrid_builds_inflight = new Dictionary<string, PendingHybridBuild>();

	private readonly Queue<PendingVisualHydration> queued_visual_hydrations = new Queue<PendingVisualHydration>();

	private readonly List<Coroutine> queued_builds_coroutines = new List<Coroutine>(3);

	private readonly List<Coroutine> queued_visuals_coroutines = new List<Coroutine>(1);

	private const float codex_timeslice_budget_seconds = 0.0015f;

	private const float codex_total_frame_budget_seconds = 0.006f;

	private const int codex_parallel_build_workers = 3;

	private const int codex_parallel_visual_workers = 1;

	private int codex_budget_frame = -1;

	private float codex_budget_spent_seconds;

	private int max_secs_til_deload = 60;

	public string[] animationNames;

	public int[] maxFrames;

	private float snap_surface_scale = 1f;

	public void Init()
	{
		StartCoroutine(ClearHybridPrefabsCoroutine());
		while (queued_builds_coroutines.Count < 3)
		{
			queued_builds_coroutines.Add(StartCoroutine(ProcessQueuedHybridBuildsCoroutine()));
		}
		while (queued_visuals_coroutines.Count < 1)
		{
			queued_visuals_coroutines.Add(StartCoroutine(ProcessQueuedVisualHydrationsCoroutine()));
		}
	}

	private void ResetCodexFrameBudgetIfNeeded()
	{
		if (codex_budget_frame != Time.frameCount)
		{
			codex_budget_frame = Time.frameCount;
			codex_budget_spent_seconds = 0f;
		}
	}

	private bool CodexOverBudget(float sliceStart)
	{
		ResetCodexFrameBudgetIfNeeded();
		float num = Time.realtimeSinceStartup - sliceStart;
		float num2 = num + codex_budget_spent_seconds;
		bool flag = num >= 0.0015f || num2 >= 0.006f;
		if (flag)
		{
			codex_budget_spent_seconds = num2;
		}
		return flag;
	}

	private void ResetCodexSlice(ref float sliceStart)
	{
		ResetCodexFrameBudgetIfNeeded();
		sliceStart = Time.realtimeSinceStartup;
	}

	private IEnumerator ClearHybridPrefabsCoroutine()
	{
		int interval = 5;
		while (true)
		{
			yield return new WaitForSeconds(interval);
			List<string> list = new List<string>();
			foreach (KeyValuePair<string, CreatureData> hybrid_prefab in hybrid_prefabs)
			{
				CreatureData value = hybrid_prefab.Value;
				if (value.n_LITE_instances == 0)
				{
					value.secs_until_deload -= interval;
					if (value.secs_until_deload < 1)
					{
						list.Add(hybrid_prefab.Key);
					}
				}
				else
				{
					value.secs_until_deload = max_secs_til_deload;
				}
			}
			for (int i = 0; i < list.Count; i++)
			{
				CreatureData value2;
				if (hybrid_prefabs.TryGetValue(list[i], out value2))
				{
					value2.ClearRuntimeCaches();
					hybrid_prefabs.Remove(list[i]);
				}
			}
		}
	}

	public void ClearAllHybridPrefabs()
	{
		foreach (KeyValuePair<string, CreatureData> hybrid_prefab in hybrid_prefabs)
		{
			hybrid_prefab.Value.ClearRuntimeCaches();
		}
		hybrid_prefabs.Clear();
		plain_creature_cache.Clear();
	}

	public Color ComputeCubeColor(float[] hsv_get, Color base_color)
	{
		HsvColor hsvColor = HSVUtil.ConvertRgbToHsv(base_color);
		float normalizedH = hsvColor.normalizedH;
		float num = hsv_get[0];
		float num2 = Mathf.Clamp01(hsvColor.normalizedS + hsv_get[1] / 100f * 3f);
		float num3 = Mathf.Clamp01(hsvColor.normalizedV + hsv_get[2] / 100f * 4f);
		float num4 = (normalizedH + num / 100f) % 1f;
		return HSVUtil.ConvertHsvToRgb(num4 * 360f, num2, num3, 1f);
	}

	public List<T> GetCulledParentList<T>(List<T> parents)
	{
		List<T> list = new List<T>();
		if (parents.Count < 13)
		{
			foreach (T parent in parents)
			{
				list.Add(parent);
			}
		}
		else
		{
			for (int i = 0; i < 3; i++)
			{
				list.Add(parents[i]);
			}
			int count = parents.Count;
			float num = 2f;
			for (int j = 0; j < 6; j++)
			{
				num += ((float)(count - 6) - 1f) / 6f;
				list.Add(parents[(int)num]);
			}
			for (int k = -3; k < 0; k++)
			{
				list.Add(parents[parents.Count + k]);
			}
		}
		return list;
	}

	public GameObject GetHybridLite_(string parent, LiteModel.context model_context, bool no_fog = false, bool always_visible = false)
	{
		List<string> list = new List<string>();
		list.Add(parent);
		return GetHybridLite_Optimized(list, model_context, no_fog, always_visible);
	}

	public GameObject GetHybridLite_(List<string> parents, LiteModel.context model_context, bool no_fog = false, bool always_visible = false)
	{
		return GetHybridLite_Optimized(parents, model_context, no_fog, always_visible);
	}

	private GameObject GetHybridLite_Optimized(List<string> parents, LiteModel.context model_context, bool no_fog = false, bool always_visible = false)
	{
		string text = BuildHybridName(parents);
		CreatureData value;
		if (hybrid_prefabs.TryGetValue(text, out value))
		{
			value.secs_until_deload = max_secs_til_deload;
			value.n_LITE_instances++;
			GameObject gameObject = CreateDeferredHybridLite_(parents, text, model_context, no_fog, always_visible, value);
			if (gameObject != null)
			{
				EnqueueVisualHydration(gameObject.GetComponent<LiteModel>(), value, no_fog);
			}
			return gameObject;
		}
		GameObject gameObject2 = CreateDeferredHybridLite_(parents, text, model_context, no_fog, always_visible, null);
		if (gameObject2 != null)
		{
			LiteModel component = gameObject2.GetComponent<LiteModel>();
			PendingHybridBuild value2;
			if (!hybrid_builds_inflight.TryGetValue(text, out value2))
			{
				value2 = new PendingHybridBuild();
				value2.key = text;
				value2.parents = new List<string>(parents);
				hybrid_builds_inflight.Add(text, value2);
				queued_hybrid_builds.Enqueue(value2);
			}
			value2.waiters.Add(new PendingHybridInstance
			{
				model = component,
				no_fog = no_fog
			});
		}
		return gameObject2;
	}

	private string BuildHybridName(List<string> parents)
	{
		string text = "";
		foreach (string parent in parents)
		{
			text = text + parent + "+";
		}
		return text;
	}

	private CreatureData CreatePlaceholderCreatureData(List<string> parents, string hybrid_name)
	{
		CreatureData creatureData = new CreatureData();
		creatureData.key = hybrid_name;
		creatureData.base_color = Color.white;
		creatureData.height = 1f;
		creatureData.limbs = new LimbData[0];
		creatureData.start_perk = "";
		creatureData.myName = ((parents != null && parents.Count >= 1) ? parents[0] : "creature");
		if (parents != null && parents.Count > 0)
		{
			for (int i = 0; i < parents.Count; i++)
			{
				creatureData.creatures_that_made_me.Add(parents[i]);
				creatureData.creatures_that_made_me_TRANSLATED.Add(parents[i]);
			}
			if (parents.Count > 1)
			{
				creatureData.myName = parents[0] + "-" + parents[1];
			}
		}
		return creatureData;
	}

	private GameObject CreateDeferredHybridLite_(List<string> parents, string hybrid_name, LiteModel.context model_context, bool no_fog, bool always_visible)
	{
		return CreateDeferredHybridLite_(parents, hybrid_name, model_context, no_fog, always_visible, null);
	}

	private GameObject CreateDeferredHybridLite_(List<string> parents, string hybrid_name, LiteModel.context model_context, bool no_fog, bool always_visible, CreatureData initialData)
	{
		GameObject gameObject = new GameObject("model-LITE");
		LiteModel liteModel = gameObject.AddComponent<LiteModel>();
		CreatureData placeholderData = initialData ?? CreatePlaceholderCreatureData(parents, hybrid_name);
		liteModel.InitializeDeferredShell(placeholderData, model_context, no_fog, always_visible);
		return gameObject;
	}

	private void EnqueueVisualHydration(LiteModel model, CreatureData data, bool no_fog)
	{
		if (!(model == null) && data != null)
		{
			model.SetResolvedDataPendingVisuals(data, no_fog);
			queued_visual_hydrations.Enqueue(new PendingVisualHydration
			{
				model = model,
				data = data,
				no_fog = no_fog
			});
		}
	}

	private IEnumerator ProcessQueuedHybridBuildsCoroutine()
	{
		while (true)
		{
			if (queued_hybrid_builds.Count == 0)
			{
				yield return null;
				continue;
			}
			PendingHybridBuild pending = queued_hybrid_builds.Dequeue();
			if (pending == null)
			{
				yield return null;
				continue;
			}
			if (hybrid_prefabs.ContainsKey(pending.key))
			{
				hybrid_builds_inflight.Remove(pending.key);
				yield return null;
				continue;
			}
			CreatureData builtData = null;
			yield return StartCoroutine(BuildHybridDataStaggeredCoroutine(pending.parents, pending.key, delegate(CreatureData result)
			{
				builtData = result;
			}));
			if (builtData != null)
			{
				builtData.key = pending.key;
				hybrid_prefabs[pending.key] = builtData;
				for (int i = 0; i < pending.waiters.Count; i++)
				{
					PendingHybridInstance pendingHybridInstance = pending.waiters[i];
					if (pendingHybridInstance != null && !(pendingHybridInstance.model == null))
					{
						builtData.secs_until_deload = max_secs_til_deload;
						builtData.n_LITE_instances++;
						EnqueueVisualHydration(pendingHybridInstance.model, builtData, pendingHybridInstance.no_fog);
					}
				}
			}
			hybrid_builds_inflight.Remove(pending.key);
		}
	}

	private IEnumerator BuildHybridDataStaggeredCoroutine(List<string> parents, string hybrid_name, Action<CreatureData> on_complete)
	{
		CreatureData resultData = null;
		if (parents == null || parents.Count == 0)
		{
			if (on_complete != null)
			{
				on_complete(new CreatureData());
			}
			yield break;
		}
		if (parents.Count == 1)
		{
			yield return StartCoroutine(LoadPlainCreatureCachedAsync(parents[0], delegate(CreatureData result)
			{
				resultData = result;
			}));
		}
		else
		{
			List<string> culled_parent_list = GetCulledParentList(parents);
			List<CreatureData> parentDatas = new List<CreatureData>(culled_parent_list.Count);
			for (int i = 0; i < culled_parent_list.Count; i++)
			{
				CreatureData parentData = null;
				yield return StartCoroutine(LoadPlainCreatureCachedAsync(culled_parent_list[i], delegate(CreatureData result)
				{
					parentData = result;
				}));
				parentDatas.Add(parentData);
			}
			yield return StartCoroutine(MorphCreaturesTimeSlicedCoroutine(parentDatas, false, 0, hybrid_name, delegate(CreatureData result)
			{
				resultData = result;
			}));
		}
		if (on_complete != null)
		{
			on_complete(resultData);
		}
	}

	private IEnumerator ProcessQueuedVisualHydrationsCoroutine()
	{
		while (true)
		{
			if (queued_visual_hydrations.Count == 0)
			{
				yield return null;
				continue;
			}
			PendingVisualHydration pendingVisualHydration = queued_visual_hydrations.Dequeue();
			if (pendingVisualHydration != null && !(pendingVisualHydration.model == null) && pendingVisualHydration.data != null)
			{
				yield return StartCoroutine(FinalizeDeferredLiteModelTimeSlicedCoroutine(pendingVisualHydration.model, pendingVisualHydration.data, pendingVisualHydration.no_fog));
			}
			else
			{
				yield return null;
			}
		}
	}

	private CreatureData LoadPlainCreatureCached(string animal_ENGLISH)
	{
		CreatureData value;
		if (!plain_creature_cache.TryGetValue(animal_ENGLISH, out value))
		{
			value = LoadPlainCreatureFromDisk(animal_ENGLISH);
			plain_creature_cache[animal_ENGLISH] = value;
		}
		return value;
	}

	private IEnumerator LoadPlainCreatureCachedAsync(string animal_ENGLISH, Action<CreatureData> on_complete)
	{
		CreatureData loaded;
		if (!plain_creature_cache.TryGetValue(animal_ENGLISH, out loaded))
		{
			yield return StartCoroutine(LoadPlainCreatureFromDiskAsync(animal_ENGLISH, delegate(CreatureData result)
			{
				loaded = result;
			}));
			plain_creature_cache[animal_ENGLISH] = loaded;
		}
		if (on_complete != null)
		{
			on_complete(loaded);
		}
	}

	private string ReadLine(ref List<string> lines, ref int curr_line, int n_skips = 0)
	{
		string text;
		do
		{
			if (n_skips > 50)
			{
				return "0";
			}
			n_skips++;
			text = lines[curr_line];
			curr_line++;
		}
		while (Startup.StringNullOrWhitespace(text));
		return text;
	}

	private static string NullSafe(string value)
	{
		return value ?? "";
	}

	private static float[] ParseCsvFloats(string csv, int expectedCount, float[] fallback)
	{
		if (fallback == null || fallback.Length < expectedCount)
		{
			fallback = new float[expectedCount];
		}
		if (!string.IsNullOrWhiteSpace(csv))
		{
			string[] array = csv.Split(',');
			if (array.Length == expectedCount)
			{
				float[] array2 = new float[expectedCount];
				for (int i = 0; i < expectedCount; i++)
				{
					if (!float.TryParse(array[i], NumberStyles.Float, CultureInfo.InvariantCulture, out array2[i]))
					{
						return fallback;
					}
				}
				return array2;
			}
		}
		return fallback;
	}

	private static Vector3 ParseVector3Csv(string csv, Vector3 fallback)
	{
		float[] array = ParseCsvFloats(csv, 3, new float[3] { fallback.x, fallback.y, fallback.z });
		return new Vector3(array[0], array[1], array[2]);
	}

	private static Quaternion ParseQuaternionCsv(string csv, Quaternion fallback)
	{
		float[] array = ParseCsvFloats(csv, 4, new float[4] { fallback.x, fallback.y, fallback.z, fallback.w });
		return new Quaternion(array[0], array[1], array[2], array[3]);
	}

	private void AddDropIfValid(CreatureData model, string drop)
	{
		string text = ((drop == "none") ? "?" : drop);
		if (!Startup.StringNullOrWhitespace(text) && text != "?")
		{
			model.all_possible_drops.Add(text);
		}
	}

	private void ApplyLocalizedNamesFromJson(CreatureData model, string animal_ENGLISH, CreatureNamesJson names)
	{
		if (names == null)
		{
			names = new CreatureNamesJson();
		}
		switch ((int)TranslationControl.Instance.use_language)
		{
		case 0:
			model.myName = animal_ENGLISH;
			model.noun = NullSafe(names.noun);
			model.adjective_M = NullSafe(names.adjective);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(animal_ENGLISH);
			break;
		case 1:
			model.myName = NullSafe(names.name_Russian);
			model.noun = NullSafe(names.noun_Russian);
			model.adjective_M = NullSafe(names.adjective_M_Russian);
			model.adjective_F = NullSafe(names.adjective_F_Russian);
			model.adjective_N = NullSafe(names.adjective_N_Russian);
			model.grammatical_gender = NullSafe(names.gender_Russian);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Russian));
			break;
		case 2:
			model.myName = NullSafe(names.name_Portugese);
			model.noun = NullSafe(names.noun_Portugese);
			model.adjective_M = NullSafe(names.adjective_M_Portugese);
			model.adjective_F = NullSafe(names.adjective_F_Portugese);
			model.adjective_N = "?";
			model.grammatical_gender = NullSafe(names.gender_Portugese);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Portugese));
			break;
		case 3:
			model.myName = NullSafe(names.name_Indonesian);
			model.noun = NullSafe(names.noun_Indonesian);
			model.adjective_M = NullSafe(names.adjective_Indonesian);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Indonesian));
			break;
		case 4:
			model.myName = NullSafe(names.name_Spanish);
			model.noun = NullSafe(names.noun_Spanish);
			model.adjective_M = NullSafe(names.adjective_M_Spanish);
			model.adjective_F = NullSafe(names.adjective_F_Spanish);
			model.adjective_N = "?";
			model.grammatical_gender = NullSafe(names.gender_Spanish);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Spanish));
			break;
		case 5:
			model.myName = NullSafe(names.name_Thai);
			model.noun = NullSafe(names.noun_Thai);
			model.adjective_M = NullSafe(names.adjective_Thai);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Thai));
			break;
		case 6:
			model.myName = NullSafe(names.name_Arabic);
			model.noun = NullSafe(names.noun_Arabic);
			model.adjective_M = NullSafe(names.adjective_M_Arabic);
			model.adjective_F = NullSafe(names.adjective_F_Arabic);
			model.adjective_N = "?";
			model.grammatical_gender = NullSafe(names.gender_Arabic);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Arabic));
			break;
		case 7:
			model.myName = NullSafe(names.name_German);
			model.noun = NullSafe(names.noun_German);
			model.adjective_M = NullSafe(names.adjective_M_German);
			model.adjective_F = NullSafe(names.adjective_F_German);
			model.adjective_N = NullSafe(names.adjective_N_German);
			model.grammatical_gender = NullSafe(names.gender_German);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_German));
			break;
		case 8:
			model.myName = NullSafe(names.name_Japanese);
			model.noun = NullSafe(names.noun_Japanese);
			model.adjective_M = NullSafe(names.adjective_Japanese);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Japanese));
			break;
		case 9:
			model.myName = NullSafe(names.name_Korean);
			model.noun = NullSafe(names.noun_Korean);
			model.adjective_M = NullSafe(names.adjective_Korean);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Korean));
			break;
		case 10:
			model.myName = NullSafe(names.name_Polish);
			model.noun = NullSafe(names.noun_Polish);
			model.adjective_M = NullSafe(names.adjective_M_Polish);
			model.adjective_F = NullSafe(names.adjective_F_Polish);
			model.adjective_N = NullSafe(names.adjective_N_Polish);
			model.grammatical_gender = NullSafe(names.gender_Polish);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Polish));
			break;
		case 11:
			model.myName = NullSafe(names.name_Turkish);
			model.noun = NullSafe(names.noun_Turkish);
			model.adjective_M = NullSafe(names.adjective_Turkish);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Turkish));
			break;
		case 12:
			model.myName = NullSafe(names.name_Vietnamese);
			model.noun = NullSafe(names.noun_Vietnamese);
			model.adjective_M = NullSafe(names.adjective_Vietnamese);
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Vietnamese));
			break;
		case 13:
			model.myName = NullSafe(names.name_French);
			model.noun = NullSafe(names.noun_French);
			model.adjective_M = NullSafe(names.adjective_M_French);
			model.adjective_F = NullSafe(names.adjective_F_French);
			model.adjective_N = "?";
			model.grammatical_gender = NullSafe(names.gender_French);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_French));
			break;
		case 14:
			model.myName = NullSafe(names.name_Italian);
			model.noun = NullSafe(names.noun_Italian);
			model.adjective_M = NullSafe(names.adjective_M_Italian);
			model.adjective_F = NullSafe(names.adjective_F_Italian);
			model.adjective_N = "?";
			model.grammatical_gender = NullSafe(names.gender_Italian);
			model.creatures_that_made_me_TRANSLATED.Add(NullSafe(names.name_Italian));
			break;
		}
	}

	private bool TryLoadPlainCreatureFromJson(string animal_ENGLISH, CreatureData model)
	{
		bool file_exists = false;
		string textFile = ResourceControl.Instance.GetTextFile("creatures/" + animal_ENGLISH, ".json", ref file_exists);
		if (!file_exists || Startup.StringNullOrWhitespace(textFile))
		{
			return false;
		}
		return TryApplyPlainCreatureJson(animal_ENGLISH, model, textFile);
	}

	private bool TryApplyPlainCreatureJson(string animal_ENGLISH, CreatureData model, string json)
	{
		try
		{
			CreatureSaveDataJson creatureSaveDataJson = JsonUtility.FromJson<CreatureSaveDataJson>(json);
			if (creatureSaveDataJson == null)
			{
				return false;
			}
			model.height = creatureSaveDataJson.height;
			model.base_color = ((creatureSaveDataJson.baseColor == null) ? Color.white : new Color(creatureSaveDataJson.baseColor.r, creatureSaveDataJson.baseColor.g, creatureSaveDataJson.baseColor.b, creatureSaveDataJson.baseColor.a));
			model.start_perk = NullSafe(creatureSaveDataJson.startPerk);
			model.seed = creatureSaveDataJson.seed;
			ApplyLocalizedNamesFromJson(model, animal_ENGLISH, creatureSaveDataJson.names);
			CreatureDropsJson creatureDropsJson = creatureSaveDataJson.drops ?? new CreatureDropsJson();
			AddDropIfValid(model, creatureDropsJson.drop_1);
			AddDropIfValid(model, creatureDropsJson.drop_2);
			AddDropIfValid(model, creatureDropsJson.drop_3);
			AddDropIfValid(model, creatureDropsJson.drop_4);
			AddDropIfValid(model, creatureDropsJson.drop_5);
			int num = ((creatureSaveDataJson.limbs != null) ? creatureSaveDataJson.limbs.Count : 0);
			model.limbs = new LimbData[num];
			for (int i = 0; i < num; i++)
			{
				model.limbs[i] = new LimbData();
				model.limbs[i].InitFrames(maxFrames);
			}
			for (int j = 0; j < num; j++)
			{
				LimbData limbData = model.limbs[j];
				LimbSaveDataJson limbSaveDataJson = creatureSaveDataJson.limbs[j] ?? new LimbSaveDataJson();
				limbData.compName = NullSafe(limbSaveDataJson.compName);
				TestForSpecialLimb(limbData.compName, model, j);
				if (limbData.compName == "eyes" || limbData.compName == "mouth")
				{
					limbData.rigid_limb = true;
				}
				limbData.isDecorative = limbSaveDataJson.isDecorative;
				limbData.symmetrical = limbSaveDataJson.symmetrical;
				limbData.invertSymmAnm = limbSaveDataJson.invertSymmAnm;
				limbData.inherit = limbSaveDataJson.inherit;
				limbData.hide_on_wear_hat = limbSaveDataJson.hideOnHat;
				limbData.visualLocalScale = ParseVector3Csv(limbSaveDataJson.localScaleCsv, Vector3.one);
				limbData.visualLocalPosition = ParseVector3Csv(limbSaveDataJson.visualLocalPositionCsv, Vector3.zero);
				int num2 = limbSaveDataJson.parentIndex;
				if (num2 >= num || num2 < -1)
				{
					num2 = -1;
				}
				limbData.parentIndex = num2;
				limbData.hsv_values = ParseCsvFloats(limbSaveDataJson.hsvValuesCsv, 4, new float[4]);
				limbData.textureName = NullSafe(limbSaveDataJson.textureName);
				limbData.cube_color = ComputeCubeColor(limbData.hsv_values, model.base_color);
				List<AnimationSaveDataJson> animations = limbSaveDataJson.animations;
				if (animations == null)
				{
					continue;
				}
				for (int k = 0; k < animations.Count && k < limbData.GetNumAnimations(); k++)
				{
					AnimationSaveDataJson animationSaveDataJson = animations[k];
					if (animationSaveDataJson == null || animationSaveDataJson.frames == null)
					{
						continue;
					}
					for (int l = 0; l < animationSaveDataJson.frames.Count && l < limbData.GetNumFrames(k); l++)
					{
						KeyframeSaveDataJson keyframeSaveDataJson = animationSaveDataJson.frames[l] ?? new KeyframeSaveDataJson();
						Quaternion value = ParseQuaternionCsv(keyframeSaveDataJson.rotationCsv, Quaternion.identity);
						Vector3 value2 = ParseVector3Csv(keyframeSaveDataJson.snapPositionCsv, Vector3.zero);
						limbData.SetFrameRotation(k, l, value);
						limbData.SetFrameSnapPosition(k, l, value2);
					}
				}
			}
			if (model.headIndex < 0)
			{
				model.headIndex = 0;
			}
			model.torsoIndex = 0;
			if (model.handIndex < 0)
			{
				model.handIndex = 0;
			}
			model.ComputeDummiesFromSymmetry();
			return true;
		}
		catch (Exception ex)
		{
			if (Application.isEditor)
			{
				Debug.LogWarning("Creature JSON parse failed for '" + animal_ENGLISH + "': " + ex.Message);
			}
			return false;
		}
	}

	private IEnumerator TryLoadPlainCreatureFromJsonAsync(string animal_ENGLISH, CreatureData model, Action<bool> on_complete)
	{
		string json = "";
		bool jsonExists = false;
		bool callbackInvoked = false;
		ResourceControl.Instance.GetTextFileAsync("creatures/" + animal_ENGLISH, ".json", delegate(string loadedJson, bool fileExists)
		{
			json = loadedJson;
			jsonExists = fileExists;
			callbackInvoked = true;
		});
		while (!callbackInvoked)
		{
			yield return null;
		}
		if (!jsonExists || Startup.StringNullOrWhitespace(json))
		{
			if (on_complete != null)
			{
				on_complete(false);
			}
		}
		else if (on_complete != null)
		{
			on_complete(TryApplyPlainCreatureJson(animal_ENGLISH, model, json));
		}
	}

	private List<string> SplitCreatureTextLines(string text)
	{
		if (Startup.StringNullOrWhitespace(text))
		{
			return new List<string>();
		}
		return new List<string>(text.Split(new string[3] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries));
	}

	private void PopulateMissingCreatureFallback(string animal_ENGLISH, CreatureData model)
	{
		model.myName = animal_ENGLISH;
		model.base_color = Color.white;
		model.limbs = new LimbData[0];
		model.headIndex = 0;
		model.handIndex = 0;
		model.torsoIndex = 0;
	}

	private void ParseLegacyPlainCreatureText(string animal_ENGLISH, CreatureData model, List<string> lines)
	{
		int curr_line = 0;
		int.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		model.height = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		float r = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		float g = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		float b = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		model.base_color = new Color(r, g, b, 1f);
		model.start_perk = ReadLine(ref lines, ref curr_line);
		ReadLine(ref lines, ref curr_line);
		model.seed = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		string adj = ReadLine(ref lines, ref curr_line);
		string noun = ReadLine(ref lines, ref curr_line);
		string namePt = ReadLine(ref lines, ref curr_line);
		string adjPt = ReadLine(ref lines, ref curr_line);
		string nounPt = ReadLine(ref lines, ref curr_line);
		string nameRu = ReadLine(ref lines, ref curr_line);
		string adjRu = ReadLine(ref lines, ref curr_line);
		string nounRu = ReadLine(ref lines, ref curr_line);
		string nameId = ReadLine(ref lines, ref curr_line);
		string adjId = ReadLine(ref lines, ref curr_line);
		string nounId = ReadLine(ref lines, ref curr_line);
		string nameEs = ReadLine(ref lines, ref curr_line);
		string adjEs = ReadLine(ref lines, ref curr_line);
		string nounEs = ReadLine(ref lines, ref curr_line);
		string nameTh = ReadLine(ref lines, ref curr_line);
		string adjTh = ReadLine(ref lines, ref curr_line);
		string nounTh = ReadLine(ref lines, ref curr_line);
		string adjFPt = ReadLine(ref lines, ref curr_line);
		string adjFRu = ReadLine(ref lines, ref curr_line);
		string adjFEs = ReadLine(ref lines, ref curr_line);
		string genPt = ReadLine(ref lines, ref curr_line);
		string genRu = ReadLine(ref lines, ref curr_line);
		string genEs = ReadLine(ref lines, ref curr_line);
		string adjNRu = ReadLine(ref lines, ref curr_line);
		switch ((int)TranslationControl.Instance.use_language)
		{
		case 0:
			model.myName = animal_ENGLISH;
			model.noun = noun;
			model.adjective_M = adj;
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(animal_ENGLISH);
			break;
		case 1:
			model.myName = nameRu;
			model.noun = nounRu;
			model.adjective_M = adjRu;
			model.adjective_F = adjFRu;
			model.adjective_N = adjNRu;
			model.grammatical_gender = genRu;
			model.creatures_that_made_me_TRANSLATED.Add(nameRu);
			break;
		case 2:
			model.myName = namePt;
			model.noun = nounPt;
			model.adjective_M = adjPt;
			model.adjective_F = adjFPt;
			model.adjective_N = "?";
			model.grammatical_gender = genPt;
			model.creatures_that_made_me_TRANSLATED.Add(namePt);
			break;
		case 3:
			model.myName = nameId;
			model.noun = nounId;
			model.adjective_M = adjId;
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(nameId);
			break;
		case 4:
			model.myName = nameEs;
			model.noun = nounEs;
			model.adjective_M = adjEs;
			model.adjective_F = adjFEs;
			model.adjective_N = "?";
			model.grammatical_gender = genEs;
			model.creatures_that_made_me_TRANSLATED.Add(nameEs);
			break;
		case 5:
			model.myName = nameTh;
			model.noun = nounTh;
			model.adjective_M = adjTh;
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add(nameTh);
			break;
		case 6:
		case 13:
		case 14:
			model.myName = "";
			model.noun = "";
			model.adjective_M = "";
			model.adjective_F = "";
			model.adjective_N = "?";
			model.grammatical_gender = "";
			model.creatures_that_made_me_TRANSLATED.Add("");
			break;
		case 7:
		case 10:
			model.myName = "";
			model.noun = "";
			model.adjective_M = "";
			model.adjective_F = "";
			model.adjective_N = "";
			model.grammatical_gender = "";
			model.creatures_that_made_me_TRANSLATED.Add("");
			break;
		case 8:
		case 9:
		case 11:
		case 12:
			model.myName = "";
			model.noun = "";
			model.adjective_M = "";
			model.adjective_F = "?";
			model.adjective_N = "?";
			model.grammatical_gender = "?";
			model.creatures_that_made_me_TRANSLATED.Add("");
			break;
		}
		ReadLine(ref lines, ref curr_line);
		for (int i = 0; i < 5; i++)
		{
			AddDropIfValid(model, ReadLine(ref lines, ref curr_line));
		}
		int num = int.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
		model.limbs = new LimbData[num];
		for (int j = 0; j < num; j++)
		{
			model.limbs[j] = new LimbData();
			model.limbs[j].InitFrames(maxFrames);
		}
		for (int k = 0; k < num; k++)
		{
			LimbData limbData = model.limbs[k];
			limbData.compName = ReadLine(ref lines, ref curr_line);
			TestForSpecialLimb(limbData.compName, model, k);
			if (limbData.compName == "eyes" || limbData.compName == "mouth")
			{
				limbData.rigid_limb = true;
			}
			limbData.isDecorative = bool.Parse(ReadLine(ref lines, ref curr_line));
			limbData.symmetrical = bool.Parse(ReadLine(ref lines, ref curr_line));
			limbData.invertSymmAnm = bool.Parse(ReadLine(ref lines, ref curr_line));
			limbData.inherit = bool.Parse(ReadLine(ref lines, ref curr_line));
			limbData.hide_on_wear_hat = bool.Parse(ReadLine(ref lines, ref curr_line));
			float x = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			float y = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			float z = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			limbData.visualLocalScale = new Vector3(x, y, z);
			float x2 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			float y2 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			float z2 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			limbData.visualLocalPosition = new Vector3(x2, y2, z2);
			limbData.parentIndex = int.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			int num2 = int.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			for (int l = 0; l < num2; l++)
			{
				ReadLine(ref lines, ref curr_line);
			}
			if (limbData.hsv_values == null || limbData.hsv_values.Length < 4)
			{
				limbData.hsv_values = new float[4];
			}
			for (int m = 0; m < 4; m++)
			{
				limbData.hsv_values[m] = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			}
			limbData.textureName = ReadLine(ref lines, ref curr_line);
			limbData.cube_color = ComputeCubeColor(limbData.hsv_values, model.base_color);
			int num3 = int.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
			for (int n = 0; n < num3; n++)
			{
				int num4 = int.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
				for (int num5 = 0; num5 < num4; num5++)
				{
					float x3 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					float y3 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					float z3 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					float w = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					float x4 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					float y4 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					float z4 = float.Parse(ReadLine(ref lines, ref curr_line), Startup.parse_culture);
					if (num5 < limbData.GetNumFrames(n))
					{
						limbData.SetFrameRotation(n, num5, new Quaternion(x3, y3, z3, w));
						limbData.SetFrameSnapPosition(n, num5, new Vector3(x4, y4, z4));
					}
				}
			}
		}
		if (model.headIndex < 0)
		{
			model.headIndex = 0;
		}
		model.torsoIndex = 0;
		if (model.handIndex < 0)
		{
			model.handIndex = 0;
		}
		model.ComputeDummiesFromSymmetry();
	}

	private CreatureData LoadPlainCreatureFromDisk(string animal_ENGLISH)
	{
		if (!CreatureMorpherUtils.Instance.all_creature_names.Contains(animal_ENGLISH))
		{
			animal_ENGLISH = "crab";
		}
		CreatureData creatureData = new CreatureData();
		creatureData.creatures_that_made_me.Add(animal_ENGLISH);
		if (!TryLoadPlainCreatureFromJson(animal_ENGLISH, creatureData))
		{
			bool file_exists = false;
			List<string> textFileLines = ResourceControl.Instance.GetTextFileLines("creatures/" + animal_ENGLISH, ref file_exists);
			if (!file_exists)
			{
				PopulateMissingCreatureFallback(animal_ENGLISH, creatureData);
			}
			else
			{
				ParseLegacyPlainCreatureText(animal_ENGLISH, creatureData, textFileLines);
			}
		}
		return creatureData;
	}

	private CreatureData MorphCreatures(List<CreatureData> creaturesToMorph, bool justHead, int screenshot, string key)
	{
		CreatureData creatureData = new CreatureData();
		creatureData.key = key;
		if (creaturesToMorph == null || creaturesToMorph.Count == 0)
		{
			return creatureData;
		}
		CreatureData first = creaturesToMorph[0];
		CreatureData last = creaturesToMorph[creaturesToMorph.Count - 1];
		string myName = creaturesToMorph[0].myName;
		if (creaturesToMorph.Count >= 2)
		{
			myName = myName + "-" + creaturesToMorph[1].myName;
		}
		creatureData.myName = myName;
		creatureData.adjective_M = first.adjective_M;
		creatureData.adjective_F = first.adjective_F;
		creatureData.adjective_N = first.adjective_N;
		creatureData.noun = last.noun;
		creatureData.grammatical_gender = last.grammatical_gender;
		int drop1_num = 0;
		int drop2_num = 0;
		int letter_counter = 0;
		foreach (CreatureData item in creaturesToMorph)
		{
			if (item != null)
			{
				AddParentStrings(creatureData, item, ref drop1_num, ref drop2_num, ref letter_counter);
			}
		}
		int count = creatureData.all_possible_drops.Count;
		if (count > 0)
		{
			creatureData.drop1 = creatureData.all_possible_drops[drop1_num % count];
			creatureData.drop2 = creatureData.all_possible_drops[((count >= 2) ? drop2_num : drop1_num) % count];
		}
		Color base_color = Color.white;
		int base_color_index = -1;
		double largest_color_score = 0.0;
		for (int r = 0; r < creaturesToMorph.Count; r++)
		{
			CreatureData creatureData2 = creaturesToMorph[r];
			if (creatureData2 != null)
			{
				HsvColor hsvColor = HSVUtil.ConvertRgbToHsv(creatureData2.base_color);
				bool flag = (hsvColor.V > (double)0.85f && hsvColor.S < (double)0.15f) || hsvColor.V < (double)0.1f;
				double num = (flag ? 2.0 : (hsvColor.S + hsvColor.V));
				if (largest_color_score < num)
				{
					largest_color_score = num;
					base_color = creatureData2.base_color;
					base_color_index = r;
				}
			}
		}
		bool delete_nose = false;
		List<string> list = new List<string>();
		List<LimbData> list2 = new List<LimbData>();
		for (int r2 = 0; r2 < creaturesToMorph.Count; r2++)
		{
			CreatureData creatureData3 = creaturesToMorph[r2];
			if (creatureData3 != null && creatureData3.limbs != null)
			{
				if (!CollectLimbNames(creatureData, creatureData3, list, list2))
				{
					delete_nose = true;
				}
				if (r2 != base_color_index)
				{
					base_color = Color.Lerp(base_color, creatureData3.base_color, 1f / (float)creaturesToMorph.Count * 0.25f);
				}
			}
		}
		if (delete_nose)
		{
			RemoveNose(creatureData, list, list2);
		}
		for (int p = 0; p < list2.Count; p++)
		{
			string text = list[p];
			int nInstancesOfLimb = 0;
			for (int q = 0; q < creaturesToMorph.Count; q++)
			{
				CreatureData creatureData4 = creaturesToMorph[q];
				if (creatureData4 != null && creatureData4.limbs != null)
				{
					for (int m = 0; m < creatureData4.limbs.Length; m++)
					{
						if (!(creatureData4.limbs[m].compName != text))
						{
							MergeLimb(creatureData4, creatureData4.limbs[m], list, list2[p], ref nInstancesOfLimb);
						}
					}
				}
			}
			if (nInstancesOfLimb == 1 && list2[p].compName == "mouth")
			{
				list2[p].textureName = "InvisibleMouth";
			}
		}
		creatureData.base_color = base_color;
		creatureData.limbs = list2.ToArray();
		if (creatureData.headIndex < 0)
		{
			creatureData.headIndex = 0;
		}
		creatureData.torsoIndex = 0;
		if (creatureData.handIndex < 0)
		{
			creatureData.handIndex = 0;
		}
		for (int n = 0; n < creatureData.limbs.Length; n++)
		{
			LimbData limbData = creatureData.limbs[n];
			if (limbData.hsv_values == null || limbData.hsv_values.Length < 4)
			{
				limbData.hsv_values = new float[4];
			}
			limbData.cube_color = ComputeCubeColor(limbData.hsv_values, creatureData.base_color);
		}
		creatureData.ComputeDummiesFromSymmetry();
		BakeAllSnapsToSurface(creatureData);
		creatureData.height = CalculateHeight(creatureData);
		if (creaturesToMorph.Count < 2)
		{
			creatureData.start_perk = creaturesToMorph[0].start_perk;
		}
		else
		{
			creatureData.start_perk = GetStartingPerk(creaturesToMorph[0].start_perk, creaturesToMorph[1].start_perk, creaturesToMorph[0].seed, creaturesToMorph[1].seed);
		}
		return creatureData;
	}

	private IEnumerator LoadPlainCreatureFromDiskAsync(string animal_ENGLISH, Action<CreatureData> on_complete)
	{
		if (!CreatureMorpherUtils.Instance.all_creature_names.Contains(animal_ENGLISH))
		{
			animal_ENGLISH = "crab";
		}
		CreatureData model = new CreatureData();
		model.creatures_that_made_me.Add(animal_ENGLISH);
		bool loadedFromJson = false;
		yield return StartCoroutine(TryLoadPlainCreatureFromJsonAsync(animal_ENGLISH, model, delegate(bool result)
		{
			loadedFromJson = result;
		}));
		if (!loadedFromJson)
		{
			string text = "";
			bool fileExists = false;
			bool callbackInvoked = false;
			ResourceControl.Instance.GetTextFileAsync("creatures/" + animal_ENGLISH, ".txt", delegate(string loadedText, bool exists)
			{
				text = loadedText;
				fileExists = exists;
				callbackInvoked = true;
			});
			while (!callbackInvoked)
			{
				yield return null;
			}
			if (!fileExists)
			{
				PopulateMissingCreatureFallback(animal_ENGLISH, model);
			}
			else
			{
				ParseLegacyPlainCreatureText(animal_ENGLISH, model, SplitCreatureTextLines(text));
			}
		}
		if (on_complete != null)
		{
			on_complete(model);
		}
	}

	private IEnumerator MorphCreaturesTimeSlicedCoroutine(List<CreatureData> creaturesToMorph, bool justHead, int screenshot, string key, Action<CreatureData> on_complete)
	{
		CreatureData creatureData = new CreatureData();
		creatureData.key = key;
		if (creaturesToMorph == null || creaturesToMorph.Count == 0)
		{
			if (on_complete != null)
			{
				on_complete(creatureData);
			}
			yield break;
		}
		float sliceStart = Time.realtimeSinceStartup;
		CreatureData first = creaturesToMorph[0];
		CreatureData last = creaturesToMorph[creaturesToMorph.Count - 1];
		string myName = creaturesToMorph[0].myName;
		if (creaturesToMorph.Count >= 2)
		{
			myName = myName + "-" + creaturesToMorph[1].myName;
		}
		creatureData.myName = myName;
		creatureData.adjective_M = first.adjective_M;
		creatureData.adjective_F = first.adjective_F;
		creatureData.adjective_N = first.adjective_N;
		creatureData.noun = last.noun;
		creatureData.grammatical_gender = last.grammatical_gender;
		int drop1_num = 0;
		int drop2_num = 0;
		int letter_counter = 0;
		foreach (CreatureData item in creaturesToMorph)
		{
			if (item != null)
			{
				AddParentStrings(creatureData, item, ref drop1_num, ref drop2_num, ref letter_counter);
				if (CodexOverBudget(sliceStart))
				{
					yield return null;
					ResetCodexSlice(ref sliceStart);
				}
			}
		}
		int count = creatureData.all_possible_drops.Count;
		if (count > 0)
		{
			creatureData.drop1 = creatureData.all_possible_drops[drop1_num % count];
			creatureData.drop2 = creatureData.all_possible_drops[((count >= 2) ? drop2_num : drop1_num) % count];
		}
		Color base_color = Color.white;
		int base_color_index = -1;
		double largest_color_score = 0.0;
		for (int r = 0; r < creaturesToMorph.Count; r++)
		{
			CreatureData creatureData2 = creaturesToMorph[r];
			if (creatureData2 != null)
			{
				HsvColor hsvColor = HSVUtil.ConvertRgbToHsv(creatureData2.base_color);
				bool flag = (hsvColor.V > (double)0.85f && hsvColor.S < (double)0.15f) || hsvColor.V < (double)0.1f;
				double num = (flag ? 2.0 : (hsvColor.S + hsvColor.V));
				if (largest_color_score < num)
				{
					largest_color_score = num;
					base_color = creatureData2.base_color;
					base_color_index = r;
				}
				if (CodexOverBudget(sliceStart))
				{
					yield return null;
					ResetCodexSlice(ref sliceStart);
				}
			}
		}
		bool delete_nose = false;
		List<string> list = new List<string>();
		List<LimbData> list2 = new List<LimbData>();
		for (int r2 = 0; r2 < creaturesToMorph.Count; r2++)
		{
			CreatureData creatureData3 = creaturesToMorph[r2];
			if (creatureData3 != null && creatureData3.limbs != null)
			{
				if (!CollectLimbNames(creatureData, creatureData3, list, list2))
				{
					delete_nose = true;
				}
				if (r2 != base_color_index)
				{
					base_color = Color.Lerp(base_color, creatureData3.base_color, 1f / (float)creaturesToMorph.Count * 0.25f);
				}
				if (CodexOverBudget(sliceStart))
				{
					yield return null;
					ResetCodexSlice(ref sliceStart);
				}
			}
		}
		if (delete_nose)
		{
			RemoveNose(creatureData, list, list2);
		}
		for (int p = 0; p < list2.Count; p++)
		{
			string text = list[p];
			int nInstancesOfLimb = 0;
			for (int q = 0; q < creaturesToMorph.Count; q++)
			{
				CreatureData creatureData4 = creaturesToMorph[q];
				if (creatureData4 != null && creatureData4.limbs != null)
				{
					for (int m = 0; m < creatureData4.limbs.Length; m++)
					{
						if (!(creatureData4.limbs[m].compName != text))
						{
							MergeLimb(creatureData4, creatureData4.limbs[m], list, list2[p], ref nInstancesOfLimb);
						}
					}
					if (CodexOverBudget(sliceStart))
					{
						yield return null;
						ResetCodexSlice(ref sliceStart);
					}
				}
			}
			if (nInstancesOfLimb == 1 && list2[p].compName == "mouth")
			{
				list2[p].textureName = "InvisibleMouth";
			}
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				ResetCodexSlice(ref sliceStart);
			}
		}
		creatureData.base_color = base_color;
		creatureData.limbs = list2.ToArray();
		if (creatureData.headIndex < 0)
		{
			creatureData.headIndex = 0;
		}
		creatureData.torsoIndex = 0;
		if (creatureData.handIndex < 0)
		{
			creatureData.handIndex = 0;
		}
		for (int n = 0; n < creatureData.limbs.Length; n++)
		{
			LimbData limbData = creatureData.limbs[n];
			if (limbData.hsv_values == null || limbData.hsv_values.Length < 4)
			{
				limbData.hsv_values = new float[4];
			}
			limbData.cube_color = ComputeCubeColor(limbData.hsv_values, creatureData.base_color);
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				ResetCodexSlice(ref sliceStart);
			}
		}
		creatureData.ComputeDummiesFromSymmetry();
		yield return StartCoroutine(BakeAllSnapsToSurfaceTimeSlicedCoroutine(creatureData));
		float height = 0f;
		yield return StartCoroutine(CalculateHeightTimeSlicedCoroutine(creatureData, 0, 0, delegate(float value)
		{
			height = value;
		}));
		creatureData.height = height;
		if (creaturesToMorph.Count < 2)
		{
			creatureData.start_perk = creaturesToMorph[0].start_perk;
		}
		else
		{
			creatureData.start_perk = GetStartingPerk(creaturesToMorph[0].start_perk, creaturesToMorph[1].start_perk, creaturesToMorph[0].seed, creaturesToMorph[1].seed);
		}
		if (on_complete != null)
		{
			on_complete(creatureData);
		}
		yield break;
	}

	private void TestForSpecialLimb(string compName, CreatureData model, int limbIndex)
	{
		if (compName == "head")
		{
			model.headIndex = limbIndex;
		}
		if (compName == "mouth")
		{
			model.mouthIndex = limbIndex;
		}
		if (compName == "eyes")
		{
			model.eyeIndex = limbIndex;
		}
		if (compName == "hand")
		{
			model.handIndex = limbIndex;
		}
		else if ((compName == "arm" || compName == "wing") && model.handIndex < 0)
		{
			model.handIndex = limbIndex;
		}
	}

	private static Vector3 SnapDirectionToUnitBoxSurface(Vector3 v, Vector3 halfExtents)
	{
		if (!(v.sqrMagnitude > 1E-12f))
		{
			return Vector3.zero;
		}
		Vector3 normalized = v.normalized;
		float a = ((Mathf.Abs(normalized.x) <= 1E-06f) ? float.PositiveInfinity : (halfExtents.x / Mathf.Abs(normalized.x)));
		float b = ((Mathf.Abs(normalized.y) <= 1E-06f) ? float.PositiveInfinity : (halfExtents.y / Mathf.Abs(normalized.y)));
		float b2 = ((Mathf.Abs(normalized.z) <= 1E-06f) ? float.PositiveInfinity : (halfExtents.z / Mathf.Abs(normalized.z)));
		float num = Mathf.Min(a, Mathf.Min(b, b2));
		if (num > 0f && !float.IsInfinity(num))
		{
			return normalized * num;
		}
		return Vector3.zero;
	}

	private Vector3 UnitHalfExtentsForLimbMesh(bool decorative)
	{
		Mesh mesh = (decorative ? decorative_mesh : limb_mesh);
		if (mesh != null)
		{
			Vector3 extents = mesh.bounds.extents;
			float num = Mathf.Max(extents.x, Mathf.Max(extents.y, extents.z));
			if (num > 1E-06f)
			{
				return extents / num;
			}
		}
		return Vector3.one;
	}

	private void BakeAllSnapsToSurface(CreatureData creature)
	{
		if (creature == null || creature.limbs == null || creature.limbs.Length == 0)
		{
			return;
		}
		for (int i = 0; i < creature.limbs.Length; i++)
		{
			LimbData limbData = creature.limbs[i];
			int parentIndex = limbData.parentIndex;
			if (parentIndex < 0)
			{
				continue;
			}
			bool decorative = parentIndex < creature.limbs.Length && creature.limbs[parentIndex].isDecorative;
			Vector3 halfExtents = UnitHalfExtentsForLimbMesh(decorative) * snap_surface_scale;
			for (int j = 0; j < limbData.GetNumAnimations(); j++)
			{
				for (int k = 0; k < limbData.GetNumFrames(j); k++)
				{
					limbData.SetFrameSnapPosition(j, k, SnapDirectionToUnitBoxSurface(limbData.GetFrameSnapPosition(j, k), halfExtents));
				}
			}
		}
	}

	private IEnumerator BakeAllSnapsToSurfaceTimeSlicedCoroutine(CreatureData creature)
	{
		if (creature == null || creature.limbs == null || creature.limbs.Length == 0)
		{
			yield break;
		}
		float sliceStart = Time.realtimeSinceStartup;
		for (int i = 0; i < creature.limbs.Length; i++)
		{
			LimbData limbData = creature.limbs[i];
			int parentIndex = limbData.parentIndex;
			if (parentIndex < 0)
			{
				continue;
			}
			bool decorative = parentIndex < creature.limbs.Length && creature.limbs[parentIndex].isDecorative;
			Vector3 halfExtents = UnitHalfExtentsForLimbMesh(decorative) * snap_surface_scale;
			for (int a = 0; a < limbData.GetNumAnimations(); a++)
			{
				int frames = limbData.GetNumFrames(a);
				for (int f = 0; f < frames; f++)
				{
					limbData.SetFrameSnapPosition(a, f, SnapDirectionToUnitBoxSurface(limbData.GetFrameSnapPosition(a, f), halfExtents));
					if (CodexOverBudget(sliceStart))
					{
						yield return null;
						ResetCodexSlice(ref sliceStart);
					}
				}
			}
		}
	}

	private void PopulateLiteModelFromData(LiteModel new_lite_model, CreatureData original_model, bool no_fog)
	{
		new_lite_model.original = original_model;
		int num = ((original_model != null && original_model.limbs != null) ? original_model.limbs.Length : 0);
		new_lite_model.limbs_ = new LimbLite[num];
		if (num < 1)
		{
			new_lite_model.head_limb_index = -1;
			new_lite_model.hand_limb_index = -1;
			new_lite_model.mouth_limb_index = -1;
			new_lite_model.eye_limb_index = -1;
		}
		else
		{
			new_lite_model.head_limb_index = ((original_model.headIndex >= 0) ? Mathf.Min(original_model.headIndex, num - 1) : 0);
			new_lite_model.hand_limb_index = ((original_model.handIndex >= 0) ? Mathf.Min(original_model.handIndex, num - 1) : 0);
			new_lite_model.eye_limb_index = ((original_model.eyeIndex >= 0 && original_model.eyeIndex < num) ? original_model.eyeIndex : (-1));
			new_lite_model.mouth_limb_index = ((original_model.mouthIndex >= 0 && original_model.mouthIndex < num) ? original_model.mouthIndex : (-1));
		}
		for (int i = 0; i < num; i++)
		{
			LimbData limbData = original_model.limbs[i];
			LimbLite limbLite = LimbLite.Rent();
			new_lite_model.limbs_[i] = limbLite;
			limbLite.original = limbData;
			limbLite.visual_transform_localScale = limbData.visualLocalScale;
			Vector3 s = limbLite.visual_transform_localScale;
			if (s.x < 0f || s.y < 0f || s.z < 0f)
			{
				limbLite.visual_transform_localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
			}
			Vector3 vector = ((limbData.parentIndex < 0) ? limbData.GetFrameSnapPosition(0, 0) : limbData.visualLocalPosition);
			limbLite.visual_transform_localPosition = vector;
			if (limbData.has_dummy)
			{
				limbLite.dummy_visual_transform_localPosition = new Vector3(0f - vector.x, vector.y, vector.z);
			}
		}
		for (int j = 0; j < num; j++)
		{
			int parentIndex = original_model.limbs[j].parentIndex;
			if (parentIndex >= 0 && parentIndex < num)
			{
				new_lite_model.limbs_[j].parent_limb_ = new_lite_model.limbs_[parentIndex];
			}
		}
		int[] array = BuildDepthOrder(original_model.limbs);
		foreach (int num2 in array)
		{
			ApplyBindPose(new_lite_model.limbs_[num2], original_model.limbs[num2]);
		}
		new_lite_model.CreateMeshClones(no_fog);
		new_lite_model.TryAssignEyeTexture();
		new_lite_model.StartBlinking();
		new_lite_model.TryAssignMouthTexture("Mouths");
	}

	public GameObject CloneHybridLite_(CreatureData original_model, LiteModel.context model_context, bool no_fog, bool always_visible = false)
	{
		GameObject gameObject = new GameObject("model-LITE");
		LiteModel liteModel = gameObject.AddComponent<LiteModel>();
		liteModel.model_context = model_context;
		liteModel.always_visible = always_visible;
		PopulateLiteModelFromData(liteModel, original_model, no_fog);
		return gameObject;
	}

	public void FinalizeDeferredLiteModel(LiteModel lite_model, CreatureData original_model, bool no_fog)
	{
		if (!(lite_model == null))
		{
			PopulateLiteModelFromData(lite_model, original_model, no_fog);
		}
	}

	private IEnumerator FinalizeDeferredLiteModelTimeSlicedCoroutine(LiteModel lite_model, CreatureData original_model, bool no_fog)
	{
		if (lite_model == null || original_model == null)
		{
			yield break;
		}
		lite_model.SetResolvedDataPendingVisuals(original_model, no_fog);
		float sliceStart = Time.realtimeSinceStartup;
		LiteModel new_lite_model = lite_model;
		int limbCount = ((original_model.limbs != null) ? original_model.limbs.Length : 0);
		new_lite_model.limbs_ = new LimbLite[limbCount];
		if (limbCount < 1)
		{
			new_lite_model.head_limb_index = -1;
			new_lite_model.hand_limb_index = -1;
			new_lite_model.mouth_limb_index = -1;
			new_lite_model.eye_limb_index = -1;
		}
		else
		{
			new_lite_model.head_limb_index = ((original_model.headIndex >= 0) ? Mathf.Min(original_model.headIndex, limbCount - 1) : 0);
			new_lite_model.hand_limb_index = ((original_model.handIndex >= 0) ? Mathf.Min(original_model.handIndex, limbCount - 1) : 0);
			new_lite_model.eye_limb_index = ((original_model.eyeIndex >= 0 && original_model.eyeIndex < limbCount) ? original_model.eyeIndex : (-1));
			new_lite_model.mouth_limb_index = ((original_model.mouthIndex >= 0 && original_model.mouthIndex < limbCount) ? original_model.mouthIndex : (-1));
		}
		for (int i = 0; i < limbCount; i++)
		{
			LimbData limbData = original_model.limbs[i];
			LimbLite limbLite = LimbLite.Rent();
			new_lite_model.limbs_[i] = limbLite;
			limbLite.original = limbData;
			limbLite.visual_transform_localScale = limbData.visualLocalScale;
			Vector3 s = limbLite.visual_transform_localScale;
			if (s.x < 0f || s.y < 0f || s.z < 0f)
			{
				limbLite.visual_transform_localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
			}
			Vector3 vector = ((limbData.parentIndex < 0) ? limbData.GetFrameSnapPosition(0, 0) : limbData.visualLocalPosition);
			limbLite.visual_transform_localPosition = vector;
			if (limbData.has_dummy)
			{
				limbLite.dummy_visual_transform_localPosition = new Vector3(0f - vector.x, vector.y, vector.z);
			}
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				if (lite_model == null)
				{
					yield break;
				}
				ResetCodexSlice(ref sliceStart);
			}
		}
		for (int j = 0; j < limbCount; j++)
		{
			int parentIndex = original_model.limbs[j].parentIndex;
			if (parentIndex >= 0 && parentIndex < limbCount)
			{
				new_lite_model.limbs_[j].parent_limb_ = new_lite_model.limbs_[parentIndex];
			}
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				if (lite_model == null)
				{
					yield break;
				}
				ResetCodexSlice(ref sliceStart);
			}
		}
		int[] order = BuildDepthOrder(original_model.limbs);
		for (int k = 0; k < order.Length; k++)
		{
			ApplyBindPose(new_lite_model.limbs_[order[k]], original_model.limbs[order[k]]);
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				if (lite_model == null)
				{
					yield break;
				}
				ResetCodexSlice(ref sliceStart);
			}
		}
		yield return new_lite_model.CreateMeshClonesTimeSliced(no_fog, () => CodexOverBudget(sliceStart), () => lite_model == null, delegate
		{
			ResetCodexFrameBudgetIfNeeded();
			sliceStart = Time.realtimeSinceStartup;
		});
		if (lite_model == null)
		{
			yield break;
		}
		if (CodexOverBudget(sliceStart))
		{
			yield return null;
			if (lite_model == null)
			{
				yield break;
			}
			ResetCodexSlice(ref sliceStart);
		}
		new_lite_model.TryAssignEyeTexture();
		if (CodexOverBudget(sliceStart))
		{
			yield return null;
			if (lite_model == null)
			{
				yield break;
			}
			ResetCodexSlice(ref sliceStart);
		}
		new_lite_model.StartBlinking();
		if (CodexOverBudget(sliceStart))
		{
			yield return null;
			if (lite_model == null)
			{
				yield break;
			}
			ResetCodexSlice(ref sliceStart);
		}
		new_lite_model.TryAssignMouthTexture("Mouths");
		if (CodexOverBudget(sliceStart))
		{
			yield return null;
			if (lite_model == null)
			{
				yield break;
			}
			ResetCodexSlice(ref sliceStart);
		}
		new_lite_model.FinishDeferredVisualsReady();
	}

	private static Vector3 LimbLite_ParentTransformPoint(LimbLite parent, Vector3 localPoint)
	{
		return parent.transform_position + parent.transform_rotation * (Vector3.Scale(localPoint, parent.visual_transform_localScale) + parent.visual_transform_localPosition);
	}

	private static Vector3 LimbLite_ParentDummyTransformPoint(LimbLite parent, Vector3 localPoint)
	{
		return parent.dummy_transform_position + parent.dummy_transform_rotation * (Vector3.Scale(localPoint, parent.visual_transform_localScale) + parent.dummy_visual_transform_localPosition);
	}

	private int[] BuildDepthOrder(LimbData[] limbs)
	{
		int n = limbs.Length;
		int[] array = new int[n];
		for (int i = 0; i < n; i++)
		{
			array[i] = i;
		}
		int[] depthMemo = new int[n];
		bool[] depthSet = new bool[n];
		bool[] visiting = new bool[n];
		Func<int, int> Depth = null;
		Depth = delegate(int i)
		{
			if (i < 0 || i >= n)
			{
				return 0;
			}
			if (depthSet[i])
			{
				return depthMemo[i];
			}
			if (visiting[i])
			{
				return 0;
			}
			visiting[i] = true;
			int parentIndex = limbs[i].parentIndex;
			int num = ((parentIndex >= 0) ? (Depth(parentIndex) + 1) : 0);
			visiting[i] = false;
			depthSet[i] = true;
			depthMemo[i] = num;
			return num;
		};
		Array.Sort(array, delegate(int a, int b)
		{
			int num2 = Depth(a).CompareTo(Depth(b));
			return (num2 != 0) ? num2 : a.CompareTo(b);
		});
		return array;
	}

	private float CalculateHeight(CreatureData model, int animationNumber = 0, int frameNumber = 0)
	{
		if (model == null || model.limbs == null || model.limbs.Length == 0)
		{
			return 0f;
		}
		LimbData[] limbs = model.limbs;
		int n = limbs.Length;
		animationNumber = ((animationNumber >= 0) ? Mathf.Min(animationNumber, limbs[0].GetNumAnimations() - 1) : 0);
		frameNumber = ((frameNumber >= 0) ? Mathf.Min(frameNumber, limbs[0].GetNumFrames(animationNumber) - 1) : 0);
		int[] order = BuildDepthOrder(limbs);
		Vector3[] pivotPos = new Vector3[n];
		Quaternion[] pivotRot = new Quaternion[n];
		Vector3[] visualPos = new Vector3[n];
		for (int i = 0; i < n; i++)
		{
			visualPos[i] = ((limbs[i].parentIndex < 0) ? limbs[i].GetFrameSnapPosition(animationNumber, frameNumber) : limbs[i].visualLocalPosition);
			Quaternion quaternion = limbs[i].GetFrameRotation(animationNumber, frameNumber);
			int parentIndex = limbs[i].parentIndex;
			if (parentIndex >= 0 && limbs[i].inherit)
			{
				quaternion = pivotRot[parentIndex] * quaternion;
			}
			pivotRot[i] = quaternion;
		}
		for (int j = 0; j < order.Length; j++)
		{
			int num = order[j];
			int parentIndex2 = limbs[num].parentIndex;
			if (parentIndex2 < 0)
			{
				pivotPos[num] = Vector3.zero;
			}
			else
			{
				Vector3 frameSnapPosition = limbs[num].GetFrameSnapPosition(animationNumber, frameNumber);
				pivotPos[num] = pivotPos[parentIndex2] + pivotRot[parentIndex2] * (Vector3.Scale(frameSnapPosition, limbs[parentIndex2].visualLocalScale) + visualPos[parentIndex2]);
			}
		}
		int num2 = ((model.torsoIndex >= 0) ? Mathf.Min(model.torsoIndex, n - 1) : 0);
		Vector3 vector = pivotPos[num2] + pivotRot[num2] * visualPos[num2];
		float num3 = float.PositiveInfinity;
		for (int k = 0; k < n; k++)
		{
			Vector3 vector2 = UnitHalfExtentsForLimbMesh(limbs[k].isDecorative);
			Vector3 visualLocalScale = limbs[k].visualLocalScale;
			for (int x = -1; x <= 1; x += 2)
			{
				for (int y = -1; y <= 1; y += 2)
				{
					for (int z = -1; z <= 1; z += 2)
					{
						Vector3 point = new Vector3(visualLocalScale.x * vector2.x * (float)x, visualLocalScale.y * vector2.y * (float)y, visualLocalScale.z * vector2.z * (float)z) + visualPos[k];
						float num4 = pivotPos[k].y + (pivotRot[k] * point).y;
						if (num4 < num3)
						{
							num3 = num4;
						}
					}
				}
			}
		}
		return Mathf.Max(vector.y - num3, 0f);
	}

	private IEnumerator CalculateHeightTimeSlicedCoroutine(CreatureData model, int animationNumber, int frameNumber, Action<float> on_complete)
	{
		if (model == null || model.limbs == null || model.limbs.Length == 0)
		{
			if (on_complete != null)
			{
				on_complete(0f);
			}
			yield break;
		}
		LimbData[] limbs = model.limbs;
		int n = limbs.Length;
		animationNumber = ((animationNumber >= 0) ? Mathf.Min(animationNumber, limbs[0].GetNumAnimations() - 1) : 0);
		frameNumber = ((frameNumber >= 0) ? Mathf.Min(frameNumber, limbs[0].GetNumFrames(animationNumber) - 1) : 0);
		int[] order = BuildDepthOrder(limbs);
		Vector3[] pivotPos = new Vector3[n];
		Quaternion[] pivotRot = new Quaternion[n];
		Vector3[] visualPos = new Vector3[n];
		float sliceStart = Time.realtimeSinceStartup;
		for (int i = 0; i < n; i++)
		{
			visualPos[i] = ((limbs[i].parentIndex < 0) ? limbs[i].GetFrameSnapPosition(animationNumber, frameNumber) : limbs[i].visualLocalPosition);
			Quaternion quaternion = limbs[i].GetFrameRotation(animationNumber, frameNumber);
			int parentIndex = limbs[i].parentIndex;
			if (parentIndex >= 0 && limbs[i].inherit)
			{
				quaternion = pivotRot[parentIndex] * quaternion;
			}
			pivotRot[i] = quaternion;
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				ResetCodexSlice(ref sliceStart);
			}
		}
		for (int j = 0; j < order.Length; j++)
		{
			int num = order[j];
			int parentIndex2 = limbs[num].parentIndex;
			if (parentIndex2 < 0)
			{
				pivotPos[num] = Vector3.zero;
			}
			else
			{
				Vector3 frameSnapPosition = limbs[num].GetFrameSnapPosition(animationNumber, frameNumber);
				pivotPos[num] = pivotPos[parentIndex2] + pivotRot[parentIndex2] * (Vector3.Scale(frameSnapPosition, limbs[parentIndex2].visualLocalScale) + visualPos[parentIndex2]);
			}
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				ResetCodexSlice(ref sliceStart);
			}
		}
		int num2 = ((model.torsoIndex >= 0) ? Mathf.Min(model.torsoIndex, n - 1) : 0);
		Vector3 vector = pivotPos[num2] + pivotRot[num2] * visualPos[num2];
		float num3 = float.PositiveInfinity;
		for (int k = 0; k < n; k++)
		{
			Vector3 vector2 = UnitHalfExtentsForLimbMesh(limbs[k].isDecorative);
			Vector3 visualLocalScale = limbs[k].visualLocalScale;
			for (int x = -1; x <= 1; x += 2)
			{
				for (int y = -1; y <= 1; y += 2)
				{
					for (int z = -1; z <= 1; z += 2)
					{
						Vector3 point = new Vector3(visualLocalScale.x * vector2.x * (float)x, visualLocalScale.y * vector2.y * (float)y, visualLocalScale.z * vector2.z * (float)z) + visualPos[k];
						float num4 = pivotPos[k].y + (pivotRot[k] * point).y;
						if (num4 < num3)
						{
							num3 = num4;
						}
					}
				}
			}
			if (CodexOverBudget(sliceStart))
			{
				yield return null;
				ResetCodexSlice(ref sliceStart);
			}
		}
		if (on_complete != null)
		{
			on_complete(Mathf.Max(vector.y - num3, 0f));
		}
		yield break;
	}

	public string GetStartingPerk(string perkA, string perkB, float seedA, float seedB)
	{
		int[] array = new int[6];
		for (int i = 0; i < 6; i++)
		{
			seedA *= 10f;
			array[i] = (int)seedA % 10;
		}
		int[] array2 = new int[6];
		for (int j = 0; j < 6; j++)
		{
			seedB *= 10f;
			array2[j] = (int)seedB % 10;
		}
		if ((float)(array2[1] + array2[0] * 10) * 0.1f < (float)(array[1] + array[0] * 10) * 0.1f)
		{
			return perkA;
		}
		return perkB;
	}

	private static void AddParentStrings(CreatureData model, CreatureData parent, ref int drop1_num, ref int drop2_num, ref int letter_counter)
	{
		foreach (string item in parent.creatures_that_made_me)
		{
			model.creatures_that_made_me.Add(item);
			for (int i = 0; i < item.Length; i++)
			{
				int num = item[i];
				drop1_num += num;
				letter_counter++;
				if (letter_counter >= 3)
				{
					drop2_num += num;
					letter_counter = 0;
				}
			}
		}
		foreach (string item2 in parent.creatures_that_made_me_TRANSLATED)
		{
			model.creatures_that_made_me_TRANSLATED.Add(item2);
		}
		foreach (string all_possible_drop in parent.all_possible_drops)
		{
			if (!model.all_possible_drops.Contains(all_possible_drop))
			{
				model.all_possible_drops.Add(all_possible_drop);
			}
		}
	}

	// Returns whether this parent has a nose.
	private bool CollectLimbNames(CreatureData model, CreatureData parent, List<string> compNames, List<LimbData> limbs)
	{
		bool flag = false;
		for (int i = 0; i < parent.limbs.Length; i++)
		{
			string compName = parent.limbs[i].compName;
			flag |= compName == "nose";
			if (compNames.IndexOf(compName) == -1)
			{
				compNames.Add(compName);
				LimbData limbData = new LimbData();
				limbData.compName = compName;
				limbData.InitFrames(maxFrames);
				if (limbData.hsv_values == null || limbData.hsv_values.Length < 4)
				{
					limbData.hsv_values = new float[4];
				}
				int count = limbs.Count;
				limbs.Add(limbData);
				TestForSpecialLimb(compName, model, count);
				if (compName == "eyes" || compName == "mouth")
				{
					limbData.rigid_limb = true;
				}
			}
		}
		return flag;
	}

	private static void RemoveNose(CreatureData model, List<string> compNames, List<LimbData> limbs)
	{
		int num = compNames.IndexOf("nose");
		if (num == -1)
		{
			return;
		}
		compNames.RemoveAt(num);
		limbs.RemoveAt(num);
		for (int i = 0; i < limbs.Count; i++)
		{
			if (limbs[i].parentIndex == num)
			{
				limbs[i].parentIndex = 0;
			}
			else if (limbs[i].parentIndex > num)
			{
				limbs[i].parentIndex--;
			}
		}
		model.headIndex = ShiftRemovedIndex(model.headIndex, num);
		model.mouthIndex = ShiftRemovedIndex(model.mouthIndex, num);
		model.eyeIndex = ShiftRemovedIndex(model.eyeIndex, num);
		model.handIndex = ShiftRemovedIndex(model.handIndex, num);
		model.torsoIndex = ShiftRemovedIndex(model.torsoIndex, num);
	}

	private static int ShiftRemovedIndex(int index, int removed)
	{
		if (index == removed)
		{
			return -1;
		}
		return (index > removed) ? (index - 1) : index;
	}

	private static void MergeLimb(CreatureData parent, LimbData source, List<string> compNames, LimbData target, ref int nInstancesOfLimb)
	{
		if (nInstancesOfLimb == 0)
		{
			target.visualLocalScale = source.visualLocalScale;
			target.visualLocalPosition = source.visualLocalPosition;
			target.isDecorative = source.isDecorative;
			target.symmetrical = source.symmetrical;
			target.inherit = source.inherit;
			if (source.hide_on_wear_hat)
			{
				target.hide_on_wear_hat = true;
			}
			target.invertSymmAnm = source.invertSymmAnm;
			target.rigid_limb = source.rigid_limb;
			if (source.hsv_values == null)
			{
				if (target.hsv_values == null || target.hsv_values.Length < 4)
				{
					target.hsv_values = new float[4];
				}
			}
			else
			{
				target.hsv_values = (float[])source.hsv_values.Clone();
			}
			target.textureName = source.textureName;
			int parentIndex = source.parentIndex;
			target.parentIndex = ((parentIndex >= 0 && parentIndex < parent.limbs.Length) ? compNames.IndexOf(parent.limbs[parentIndex].compName) : (-1));
			for (int i = 0; i < source.GetNumAnimations(); i++)
			{
				for (int j = 0; j < source.GetNumFrames(i); j++)
				{
					target.SetFrameRotation(i, j, source.GetFrameRotation(i, j));
					target.SetFrameSnapPosition(i, j, source.GetFrameSnapPosition(i, j));
				}
			}
			nInstancesOfLimb = 1;
			return;
		}
		float num = nInstancesOfLimb;
		nInstancesOfLimb++;
		float num2 = nInstancesOfLimb;
		target.visualLocalScale = (target.visualLocalScale * num + source.visualLocalScale) / num2;
		target.visualLocalPosition = (target.visualLocalPosition * num + source.visualLocalPosition) / num2;
		if (source.isDecorative)
		{
			target.isDecorative = true;
		}
		if (source.symmetrical)
		{
			target.symmetrical = true;
		}
		if (source.hide_on_wear_hat)
		{
			target.hide_on_wear_hat = true;
		}
		if (source.invertSymmAnm)
		{
			target.invertSymmAnm = true;
		}
		if (target.hsv_values == null || target.hsv_values.Length < 4)
		{
			target.hsv_values = new float[4];
		}
		if (source.hsv_values != null && source.hsv_values.Length > 3)
		{
			for (int k = 0; k < 4; k++)
			{
				target.hsv_values[k] = (target.hsv_values[k] * num + source.hsv_values[k]) / num2;
			}
		}
		if (target.textureName == "None")
		{
			target.textureName = source.textureName;
		}
		for (int l = 0; l < source.GetNumAnimations(); l++)
		{
			for (int m = 0; m < source.GetNumFrames(l); m++)
			{
				target.SetFrameRotation(l, m, Quaternion.Lerp(target.GetFrameRotation(l, m), source.GetFrameRotation(l, m), 0.5f));
				if (source.parentIndex >= 0)
				{
					Vector3 vector = (target.GetFrameSnapPosition(l, m).normalized * num + source.GetFrameSnapPosition(l, m).normalized) / num2;
					target.SetFrameSnapPosition(l, m, vector.normalized);
				}
			}
		}
	}

	private static void ApplyBindPose(LimbLite limbLite, LimbData limbData)
	{
		Quaternion frameRotation = limbData.GetFrameRotation(0, 0);
		Vector3 frameSnapPosition = limbData.GetFrameSnapPosition(0, 0);
		Quaternion quaternion = new Quaternion(0f - frameRotation.x, frameRotation.y, frameRotation.z, 0f - frameRotation.w);
		LimbLite parent_limb_ = limbLite.parent_limb_;
		if (parent_limb_ == null)
		{
			limbLite.transform_rotation = frameRotation;
			limbLite.transform_position = Vector3.zero;
			if (limbData.has_dummy)
			{
				limbLite.dummy_transform_position = Vector3.zero;
				limbLite.dummy_transform_rotation = quaternion;
			}
			return;
		}
		limbLite.transform_position = LimbLite_ParentTransformPoint(parent_limb_, frameSnapPosition);
		limbLite.transform_rotation = (limbData.inherit ? (parent_limb_.transform_rotation * frameRotation) : frameRotation);
		if (limbData.has_dummy)
		{
			Vector3 localPoint = new Vector3(0f - frameSnapPosition.x, frameSnapPosition.y, frameSnapPosition.z);
			limbLite.dummy_transform_position = (limbData.symmetrical ? LimbLite_ParentTransformPoint(parent_limb_, localPoint) : LimbLite_ParentDummyTransformPoint(parent_limb_, localPoint));
			if (limbData.inherit)
			{
				quaternion = (limbData.symmetrical ? parent_limb_.transform_rotation : parent_limb_.dummy_transform_rotation) * quaternion;
			}
			limbLite.dummy_transform_rotation = quaternion;
		}
	}
}
