using System;
using System.Collections.Generic;
using UnityEngine;

public class PaintableObject : MonoBehaviour
{
	[Serializable]
	public struct target_mesh
	{
		public MeshRenderer renderer;

		public Texture2D details_tex;

		public int[] paint_material;

		public int render_queue;
	}

	public static string DebugPaint = "Black & Gold";

	public bool is_interior_model;

	public target_mesh[] target_meshes;

	private class CachedMaterialVariant
	{
		public string key;

		public Material material;

		public int last_used_tick;

		public int ref_count;
	}

	private class CachedMaterialArray
	{
		public string key;

		public Material[] materials;

		public string[] material_variant_keys;

		public int last_used_tick;

		public int ref_count;
	}

	private const int MaxCachedMaterialVariants = 96;

	private const int MaxCachedMaterialArrays = 256;

	private const string MusketWorldObjPath = "Equipment/holdables/new-weapon-models/Musket";

	private const string FlintlockWorldObjPath = "Equipment/holdables/new-weapon-models/Flintlock";

	private static readonly Dictionary<string, CachedMaterialVariant> cached_material_variants = new Dictionary<string, CachedMaterialVariant>();

	private static readonly Dictionary<string, CachedMaterialArray> cached_material_arrays = new Dictionary<string, CachedMaterialArray>();

	private static int cache_tick;

	private static readonly int PropMainTex = Shader.PropertyToID("_MainTex");

	private static readonly int PropPatternTex = Shader.PropertyToID("_PatternTex");

	private static readonly int PropSideTex = Shader.PropertyToID("_SideTex");

	private static readonly int PropSymbolTex = Shader.PropertyToID("_SymbolTex");

	private static readonly int PropColorA = Shader.PropertyToID("_ColorA");

	private static readonly int PropColorB = Shader.PropertyToID("_ColorB");

	private static readonly int PropColorC = Shader.PropertyToID("_ColorC");

	private static readonly int PropColorD = Shader.PropertyToID("_ColorD");

	private List<Material> runtime_mats = new List<Material>();

	private readonly List<MaterialPropertyBlock> material_blocks = new List<MaterialPropertyBlock>();

	private readonly List<string> acquired_material_array_keys = new List<string>();

	private readonly List<string> acquired_particle_material_keys = new List<string>();

	private bool has_last_colorize_state;

	private string last_paint_name;

	private string last_stamp;

	private string last_layout_item;

	private string last_actual_item;

	private float last_particle_scale = 1f;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ClearSharedMaterialCaches()
	{
		foreach (KeyValuePair<string, CachedMaterialVariant> cached_material_variant in cached_material_variants)
		{
			if (cached_material_variant.Value.material != null)
			{
				UnityEngine.Object.Destroy(cached_material_variant.Value.material);
			}
		}
		cached_material_variants.Clear();
		cached_material_arrays.Clear();
		cache_tick = 0;
	}

	private void OnDestroy()
	{
		ReleaseCachedMaterials(true);
		if (runtime_mats == null)
		{
			return;
		}
		foreach (Material runtime_mat in runtime_mats)
		{
			UnityEngine.Object.Destroy(runtime_mat);
		}
		runtime_mats.Clear();
	}

	public void Colorize(string paint_name, string stamp, string layout_item, string actual_item, bool process_particles = false, bool log = false)
	{
		Colorize(paint_name, stamp, layout_item, actual_item, 1f, process_particles);
	}

	public void Colorize(string paint_name, string stamp, string layout_item, string actual_item, float particle_scale, bool process_particles = false, bool log = false)
	{
		particle_scale = ResolveParticleScale(actual_item, particle_scale);
		has_last_colorize_state = true;
		last_paint_name = paint_name;
		last_stamp = stamp;
		last_layout_item = layout_item;
		last_actual_item = actual_item;
		last_particle_scale = particle_scale;
		ReleaseCachedMaterials(false);
		ColorScheme colorScheme = ResourceControl.Instance.GetColorScheme(paint_name);
		LoadLayoutData(colorScheme.GetLayout(), layout_item);
		if (process_particles)
		{
			int num = 0;
			string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(layout_item, "ParticleTransform" + num);
			while (stringFromItemFile != "")
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(ResourceControl.Instance.prefab_weapon_particle_system);
				gameObject.transform.SetParent(base.transform);
				Vector3 local_position = Vector3.zero;
				Quaternion local_rotation = Quaternion.identity;
				Vector3 local_scale = Vector3.one;
				string shape_type = "";
				Dictionary<string, string> shape_data = new Dictionary<string, string>();
				ResourceControl.DeserializeParticleTransform(stringFromItemFile, ref local_position, ref local_rotation, ref local_scale, ref shape_type, ref shape_data);
				gameObject.transform.localPosition = local_position;
				gameObject.transform.localRotation = local_rotation;
				gameObject.transform.localScale = local_scale;
				if (!colorScheme.GetParticleBool("enabled"))
				{
					gameObject.SetActive(false);
				}
				else
				{
					gameObject.SetActive(true);
					ParticleSystem component = gameObject.GetComponent<ParticleSystem>();
					if (shape_type == "CONE")
					{
						ParticleSystem.ShapeModule shape = component.shape;
						shape.shapeType = ParticleSystemShapeType.ConeVolume;
						shape.length = float.Parse(shape_data["shape_CONE_length"], Startup.parse_culture);
						shape.radius = float.Parse(shape_data["shape_CONE_radius"], Startup.parse_culture);
					}
					component.startSpeed = colorScheme.GetParticleFloat("start_speed");
					component.startSize = colorScheme.GetParticleFloat("start_size") * particle_scale;
					component.startLifetime = colorScheme.GetParticleFloat("start_lifetime");
					component.startColor = colorScheme.GetParticleColor("start_col");
					component.emissionRate = colorScheme.GetParticleFloat("emission_over_time");
					ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = component.sizeOverLifetime;
					if (colorScheme.GetParticleBool("size_over_lifetime_enabled"))
					{
						sizeOverLifetime.enabled = true;
						sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, colorScheme.GetParticleCurve("size_over_lifetime_curve"));
					}
					else
					{
						sizeOverLifetime.enabled = false;
					}
					ParticleSystem.ColorOverLifetimeModule colorOverLifetime = component.colorOverLifetime;
					if (colorScheme.GetParticleBool("color_over_lifetime_enabled"))
					{
						colorOverLifetime.enabled = true;
						colorOverLifetime.color = new ParticleSystem.MinMaxGradient(colorScheme.GetParticleGradient("color_over_lifetime_gradient"));
					}
					else
					{
						colorOverLifetime.enabled = false;
					}
					ParticleSystemRenderer component2 = component.GetComponent<ParticleSystemRenderer>();
					string material_key = "";
					component2.sharedMaterial = GetOrCreateParticleMaterial(colorScheme, ref material_key);
					AcquireParticleMaterial(material_key);
					component.gravityModifier = colorScheme.GetParticleFloat("gravity_modifier");
					string particleString = colorScheme.GetParticleString("render_mode");
					component2.renderMode = ((!(particleString == "billboard")) ? ((particleString == "stretched billboard") ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard) : ParticleSystemRenderMode.Billboard);
					ParticleSystem.MainModule main = component.main;
					main.prewarm = true;
				}
				num++;
				stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(layout_item, "ParticleTransform" + num);
			}
		}
		for (int i = 0; i < target_meshes.Length; i++)
		{
			ColorizeMesh(target_meshes[i].renderer, target_meshes[i].details_tex, colorScheme, paint_name, i, stamp, layout_item, actual_item);
		}
		if (!(actual_item == "Party Hat"))
		{
			return;
		}
		ParticleSystem component3 = base.transform.Find("party-hat-particles").GetComponent<ParticleSystem>();
		if (target_meshes.Length != 0 && target_meshes[0].paint_material.Length > 2)
		{
			string text = ResolveColorKey(colorScheme, target_meshes[0].paint_material[2]);
			Color color = ((text != "None") ? colorScheme.GetColor(text, "color") : Color.black);
			HsvColor hsvColor = HSVUtil.ConvertRgbToHsv(color);
			HsvColor hsvColor2 = HSVUtil.ConvertRgbToHsv(component3.startColor);
			component3.startColor = HSVUtil.ConvertHsvToRgb(hsvColor.H, hsvColor2.S, hsvColor2.V, 1f);
		}
	}

	private float ResolveParticleScale(string actual_item, float requested_scale)
	{
		if (inventory_ctr.Instance == null || Startup.StringNullOrEmpty(actual_item))
		{
			return requested_scale;
		}
		string itemWorldObjPath = inventory_ctr.Instance.GetItemWorldObjPath(actual_item);
		if (itemWorldObjPath == MusketWorldObjPath || itemWorldObjPath == FlintlockWorldObjPath)
		{
			return 0.5f;
		}
		return requested_scale;
	}

	private void LoadLayoutData(string layout_name, string layout_item)
	{
		for (int i = 0; i < target_meshes.Length; i++)
		{
			int materialsLength = MaterialSetUtil.GetMaterialsLength(target_meshes[i].renderer);
			target_meshes[i].paint_material = new int[materialsLength];
			for (int j = 0; j < materialsLength; j++)
			{
				target_meshes[i].paint_material[j] = 0;
			}
			target_meshes[i].render_queue = -1;
		}
		if (!(layout_name != "None"))
		{
			return;
		}
		for (int k = 0; k < target_meshes.Length; k++)
		{
			string text = "PaintLayout" + (is_interior_model ? "INTERIOR" : "") + k;
			string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(layout_item, text + "_" + layout_name);
			if (!Startup.StringNullOrWhitespace(stringFromItemFile))
			{
				int num = 0;
				int num2 = -1;
				for (int l = 0; l < stringFromItemFile.Length; l++)
				{
					char c = stringFromItemFile[l];
					if (c == ',')
					{
						int num3 = int.Parse(stringFromItemFile.Substring(num, l - num), Startup.parse_culture);
						target_meshes[k].paint_material[num2] = num3;
						num = l + 2;
					}
					else if (c == '-')
					{
						num2 = int.Parse(stringFromItemFile.Substring(num, l - num), Startup.parse_culture);
						num = l + 1;
					}
				}
			}
			int intFromItemFile = ResourceControl.Instance.GetIntFromItemFile(layout_item, text + "_RENDERQUEUE");
			if (intFromItemFile != 0)
			{
				target_meshes[k].render_queue = intFromItemFile;
			}
		}
	}

	private void ColorizeMesh(MeshRenderer mesh_renderer, Texture2D tex, ColorScheme scheme, string paint_name, int mesh_index, string stamp, string layout_item, string actual_item)
	{
		int materialsLength = MaterialSetUtil.GetMaterialsLength(mesh_renderer);
		int[] paint_material = target_meshes[mesh_index].paint_material;
		int render_queue = target_meshes[mesh_index].render_queue;
		if ((actual_item == "Armor Display" || actual_item == "Custom Statue") && mesh_index == 1)
		{
			string array_key = "";
			MaterialSetUtil.SetSharedMaterials(mesh_renderer, GetOrCreateColorOnlySharedMaterials(actual_item, paint_name, stamp, layout_item, mesh_index, materialsLength, paint_material, scheme, ref array_key));
			AcquireSharedMaterialArray(array_key);
			EnsureMaterialBlocks(materialsLength);
			for (int i = 0; i < materialsLength; i++)
			{
				material_blocks[i].Clear();
				mesh_renderer.SetPropertyBlock(material_blocks[i], i);
			}
			return;
		}
		string array_key2 = "";
		MaterialSetUtil.SetSharedMaterials(mesh_renderer, GetOrCreateSharedMaterials(actual_item, paint_name, stamp, layout_item, mesh_index, materialsLength, render_queue, ref array_key2));
		AcquireSharedMaterialArray(array_key2);
		EnsureMaterialBlocks(materialsLength);
		for (int j = 0; j < paint_material.Length; j++)
		{
			string text = ResolveColorKey(scheme, paint_material[j]);
			string swatchType = scheme.GetSwatchType(text, "Solid");
			string symbolType = scheme.GetSymbolType("Side Pattern");
			MaterialPropertyBlock materialPropertyBlock = material_blocks[j];
			materialPropertyBlock.Clear();
			materialPropertyBlock.SetTexture(PropMainTex, (tex != null) ? tex : ResourceControl.Instance.white_tex);
			materialPropertyBlock.SetColor(PropColorA, (text == "None") ? Color.black : scheme.GetColor(text, "color"));
			if (swatchType == "Pattern")
			{
				materialPropertyBlock.SetTexture(PropPatternTex, ResourceControl.Instance.GetFullPattern(scheme.GetTexture(text, "pattern_tex")));
				materialPropertyBlock.SetColor(PropColorB, scheme.GetColor(text, "colorB"));
			}
			if (symbolType == "Enabled")
			{
				materialPropertyBlock.SetTexture(PropSideTex, ResourceControl.Instance.GetSidePattern(scheme.GetTexture("Side Pattern", "pattern_tex")));
				materialPropertyBlock.SetColor(PropColorC, scheme.GetColor(text, "col_side"));
			}
			if (!Startup.StringNullOrWhitespace(stamp))
			{
				materialPropertyBlock.SetTexture(PropSymbolTex, ResourceControl.Instance.GetSymbol(stamp));
				materialPropertyBlock.SetColor(PropColorD, scheme.GetColor(text, "col_symbol"));
			}
			mesh_renderer.SetPropertyBlock(materialPropertyBlock, j);
		}
	}

	public void ReapplyLastRendererColorization(bool log = false)
	{
		if (has_last_colorize_state)
		{
			Colorize(last_paint_name, last_stamp, last_layout_item, last_actual_item, last_particle_scale, false, log);
		}
	}

	public void CopyLastRendererColorizationFrom(PaintableObject source, bool log = false)
	{
		if (!(source == null) && source.has_last_colorize_state)
		{
			has_last_colorize_state = true;
			last_paint_name = source.last_paint_name;
			last_stamp = source.last_stamp;
			last_layout_item = source.last_layout_item;
			last_actual_item = source.last_actual_item;
			last_particle_scale = source.last_particle_scale;
			Colorize(last_paint_name, last_stamp, last_layout_item, last_actual_item, last_particle_scale, false, log);
		}
	}

	private string ResolveColorKey(ColorScheme scheme, int paint_material_index)
	{
		return ResolveColorKeyStatic(scheme, paint_material_index);
	}

	private void EnsureMaterialBlocks(int count)
	{
		while (material_blocks.Count < count)
		{
			material_blocks.Add(new MaterialPropertyBlock());
		}
	}

	private void ReleaseCachedMaterials(bool include_particles)
	{
		foreach (string acquired_material_array_key in acquired_material_array_keys)
		{
			ReleaseSharedMaterialArray(acquired_material_array_key);
		}
		acquired_material_array_keys.Clear();
		if (include_particles)
		{
			foreach (string acquired_particle_material_key in acquired_particle_material_keys)
			{
				ReleaseMaterialVariant(acquired_particle_material_key);
			}
			acquired_particle_material_keys.Clear();
		}
		TrimMaterialArrayCache();
		TrimMaterialVariantCache();
	}

	private void AcquireSharedMaterialArray(string key)
	{
		if (!Startup.StringNullOrWhitespace(key) && cached_material_arrays.TryGetValue(key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			value.ref_count++;
			acquired_material_array_keys.Add(key);
			string[] material_variant_keys = value.material_variant_keys;
			for (int i = 0; i < material_variant_keys.Length; i++)
			{
				AcquireMaterialVariant(material_variant_keys[i]);
			}
		}
	}

	private void AcquireParticleMaterial(string key)
	{
		if (!Startup.StringNullOrWhitespace(key))
		{
			AcquireMaterialVariant(key);
			acquired_particle_material_keys.Add(key);
		}
	}

	private static void ReleaseSharedMaterialArray(string key)
	{
		if (cached_material_arrays.TryGetValue(key, out var value))
		{
			if (value.ref_count > 0)
			{
				value.ref_count--;
			}
			string[] material_variant_keys = value.material_variant_keys;
			for (int i = 0; i < material_variant_keys.Length; i++)
			{
				ReleaseMaterialVariant(material_variant_keys[i]);
			}
		}
	}

	private static void AcquireMaterialVariant(string key)
	{
		if (cached_material_variants.TryGetValue(key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			value.ref_count++;
		}
	}

	private static void ReleaseMaterialVariant(string key)
	{
		if (cached_material_variants.TryGetValue(key, out var value) && value.ref_count > 0)
		{
			value.ref_count--;
		}
	}

	private static Material GetOrCreateParticleMaterial(ColorScheme scheme, ref string material_key)
	{
		Texture2D particleTexture = ResourceControl.Instance.GetParticleTexture(scheme.GetTexture("Particle Texture", "pattern_tex"));
		int num = ((particleTexture != null) ? particleTexture.GetInstanceID() : 0);
		material_key = "particle|" + ResourceControl.Instance.mat_weapon_particle.GetInstanceID() + "|" + num;
		if (cached_material_variants.TryGetValue(material_key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			return value.material;
		}
		Material material = MaterialSetUtil.CloneMaterial(ResourceControl.Instance.mat_weapon_particle);
		material.mainTexture = particleTexture;
		AddMaterialVariant(material_key, material);
		return material;
	}

	private static void AddMaterialVariant(string key, Material material)
	{
		cached_material_variants[key] = new CachedMaterialVariant
		{
			key = key,
			material = material,
			last_used_tick = ++cache_tick
		};
		TrimMaterialVariantCache();
	}

	private static void AddMaterialArray(string key, Material[] materials, List<string> variant_keys)
	{
		cached_material_arrays[key] = new CachedMaterialArray
		{
			key = key,
			materials = materials,
			material_variant_keys = variant_keys.ToArray(),
			last_used_tick = ++cache_tick
		};
		TrimMaterialArrayCache();
	}

	private static Material[] GetOrCreateSharedMaterials(string actual_item, string paint_name, string stamp, string layout_item, int mesh_index, int materials_len, int render_queue, ref string array_key)
	{
		array_key = actual_item + "|" + paint_name + "|" + stamp + "|" + layout_item + "|" + mesh_index + "|" + materials_len + "|" + render_queue;
		if (cached_material_arrays.TryGetValue(array_key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			return value.materials;
		}
		Material[] array = new Material[materials_len];
		List<string> list = new List<string>();
		for (int i = 0; i < materials_len; i++)
		{
			string material_key = "";
			array[i] = GetOrCreateSharedMaterialVariant(actual_item, mesh_index, render_queue, ref material_key);
			if (!list.Contains(material_key))
			{
				list.Add(material_key);
			}
		}
		AddMaterialArray(array_key, array, list);
		return array;
	}

	private static Material[] GetOrCreateColorOnlySharedMaterials(string actual_item, string paint_name, string stamp, string layout_item, int mesh_index, int materials_len, int[] mesh_paint_mats, ColorScheme scheme, ref string array_key)
	{
		array_key = actual_item + "|" + paint_name + "|" + stamp + "|" + layout_item + "|" + mesh_index + "|" + materials_len + "|colorOnly";
		if (cached_material_arrays.TryGetValue(array_key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			return value.materials;
		}
		Material[] array = new Material[materials_len];
		List<string> list = new List<string>();
		for (int i = 0; i < materials_len; i++)
		{
			string text = ResolveColorKeyStatic(scheme, mesh_paint_mats[i]);
			Color color = ((text != "None") ? scheme.GetColor(text, "color") : Color.black);
			string material_key = "";
			array[i] = GetOrCreateColorOnlyMaterialVariant(color, ref material_key);
			if (!list.Contains(material_key))
			{
				list.Add(material_key);
			}
		}
		AddMaterialArray(array_key, array, list);
		return array;
	}

	private static Material GetOrCreateSharedMaterialVariant(string actual_item, int mesh_index, int render_queue, ref string material_key)
	{
		Material material = ((actual_item == "Lava") ? ResourceControl.Instance.mat_paint_advanced_no_light : ResourceControl.Instance.mat_paint_advanced);
		material_key = material.GetInstanceID() + "|" + render_queue;
		if (cached_material_variants.TryGetValue(material_key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			return value.material;
		}
		Material material2 = MaterialSetUtil.CloneMaterial(material);
		if (render_queue != -1)
		{
			material2.SetFloat("_ZTest", 8f);
			material2.renderQueue = render_queue;
		}
		AddMaterialVariant(material_key, material2);
		return material2;
	}

	private static Material GetOrCreateColorOnlyMaterialVariant(Color color, ref string material_key)
	{
		material_key = inventory_ctr.Instance.mobile_diffuse_colorONLY.GetInstanceID() + "|" + ColorUtility.ToHtmlStringRGBA(color);
		if (cached_material_variants.TryGetValue(material_key, out var value))
		{
			value.last_used_tick = ++cache_tick;
			return value.material;
		}
		Material material = MaterialSetUtil.CloneMaterial(inventory_ctr.Instance.mobile_diffuse_colorONLY);
		material.color = color;
		AddMaterialVariant(material_key, material);
		return material;
	}

	private static string ResolveColorKeyStatic(ColorScheme scheme, int paint_material_index)
	{
		if (paint_material_index != 0)
		{
			foreach (KeyValuePair<string, Dictionary<string, object>> datum in scheme.data)
			{
				if (datum.Value.ContainsKey("palette_index") && int.Parse((string)datum.Value["palette_index"], Startup.parse_culture) == paint_material_index - 1)
				{
					return datum.Key;
				}
			}
		}
		return "None";
	}

	private static void TrimMaterialVariantCache()
	{
		while (cached_material_variants.Count > MaxCachedMaterialVariants)
		{
			string text = "";
			int num = int.MaxValue;
			foreach (KeyValuePair<string, CachedMaterialVariant> cached_material_variant in cached_material_variants)
			{
				if (cached_material_variant.Value.ref_count == 0 && cached_material_variant.Value.last_used_tick < num)
				{
					num = cached_material_variant.Value.last_used_tick;
					text = cached_material_variant.Key;
				}
			}
			if (text == "")
			{
				break;
			}
			Material material = cached_material_variants[text].material;
			cached_material_variants.Remove(text);
			if (material != null)
			{
				UnityEngine.Object.Destroy(material);
			}
		}
	}

	private static void TrimMaterialArrayCache()
	{
		while (cached_material_arrays.Count > MaxCachedMaterialArrays)
		{
			string text = "";
			int num = int.MaxValue;
			foreach (KeyValuePair<string, CachedMaterialArray> cached_material_array in cached_material_arrays)
			{
				if (cached_material_array.Value.ref_count == 0 && cached_material_array.Value.last_used_tick < num)
				{
					num = cached_material_array.Value.last_used_tick;
					text = cached_material_array.Key;
				}
			}
			if (text == "")
			{
				break;
			}
			cached_material_arrays.Remove(text);
		}
	}
}
