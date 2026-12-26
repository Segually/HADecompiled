using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ItemScreenshotTaker : MonoBehaviour, OrderedStart
{
	public static ItemScreenshotTaker Instance;

	public Camera item_screenshots_cam;

	public GameObject item_screenshots_light;

	public Dictionary<InventoryItem, completed_item_screenshot> cached_model3d_graphics = new Dictionary<InventoryItem, completed_item_screenshot>();

	public List<screenshot_pair> screenshot_queue = new List<screenshot_pair>();

	public Color item_screenshots_ambientCol;

	public void Start_0()
	{
		Instance = this;
	}

	public void Start_1()
	{
		StartCoroutine(ProcessScreenshots());
		StartCoroutine(ClearUnusedItemSprites());
	}

	private IEnumerator ProcessScreenshots()
	{
		GraphicsControl.graphics_level graphics_level = GraphicsControl.Instance.GraphicsLevel_();
		int frames_delay = 0;
		if (graphics_level >= GraphicsControl.graphics_level.normal && graphics_level <= GraphicsControl.graphics_level.very_high)
		{
			frames_delay = 3;
		}
		else if (graphics_level == GraphicsControl.graphics_level.potato || graphics_level == GraphicsControl.graphics_level.very_low)
		{
			frames_delay = 7;
		}
		else if (graphics_level == GraphicsControl.graphics_level.low)
		{
			frames_delay = 5;
		}
		while (true)
		{
			if (screenshot_queue.Count != 0)
			{
				screenshot_pair pair = screenshot_queue[0];
				screenshot_queue.RemoveAt(0);
				if (!cached_model3d_graphics.ContainsKey(pair.item_unmodified_for_caching))
				{
					for (int i = 0; i < 5; i++)
					{
						if (ShouldCancel(pair))
						{
							break;
						}
						bool finished_screenshot = false;
						switch (i)
						{
						case 0:
							InstantiateObjectForScreenshot(pair);
							break;
						case 1:
							if (!pair.obj_created)
							{
								for (int k = 0; k < frames_delay; k++)
								{
									yield return new WaitForEndOfFrame();
								}
								i--;
								continue;
							}
							PositionCamera(pair);
							EnableObject(pair);
							yield return new WaitForEndOfFrame();
							CaptureBaseScreenshotWithAmbientOverride();
							DisableObject(pair);
							break;
						case 2:
							if (!pair.model_has_particles_by_default && !pair.paint_has_particles_and_model_supports_them)
							{
								ApplyOutlineGlowWithoutParticles(pair);
							}
							else
							{
								TakeParticlesScreenshot(pair);
							}
							break;
						case 3:
							if (!pair.model_has_particles_by_default && !pair.paint_has_particles_and_model_supports_them)
							{
								Finalize(pair);
								finished_screenshot = true;
							}
							else
							{
								ApplyOutlineGlowWithParticles(pair);
							}
							break;
						case 4:
							if (pair.model_has_particles_by_default || pair.paint_has_particles_and_model_supports_them)
							{
								Finalize(pair);
								finished_screenshot = true;
							}
							break;
						}
						for (int l = 0; l < frames_delay; l++)
						{
							yield return new WaitForEndOfFrame();
						}
						if (finished_screenshot)
						{
							break;
						}
					}
					if (pair.obj != null)
					{
						UnityEngine.Object.Destroy(pair.obj);
					}
					pair = null;
				}
				else
				{
					if (pair.itemSprite != null)
					{
						pair.itemSprite.Model3DScreenshotComplete(cached_model3d_graphics[pair.item_unmodified_for_caching]);
					}
					if (pair.obj != null)
					{
						UnityEngine.Object.Destroy(pair.obj);
					}
					for (int m = 0; m < frames_delay; m++)
					{
						yield return new WaitForEndOfFrame();
					}
				}
			}
			else
			{
				for (int n = 0; n < frames_delay; n++)
				{
					yield return new WaitForEndOfFrame();
				}
			}
		}
	}

	public void QueueForScreenshot(InventoryItem item_unmodified, GameObject model3d_generated_graphic_, ItemSprite original_sprite)
	{
		InventoryItem inventoryItem = InventoryItem.SetDisplayDefaults(item_unmodified);
		if (!cached_model3d_graphics.ContainsKey(item_unmodified))
		{
			model3d_generated_graphic_.GetComponent<RawImage>().enabled = false;
			screenshot_pair screenshot_pair = new screenshot_pair();
			screenshot_pair.item_unmodified_for_caching = item_unmodified;
			screenshot_pair.item_adjusted_for_rendering = inventoryItem;
			screenshot_pair.itemSprite = original_sprite;
			if (InventoryUtils.IsPaintbrush(inventoryItem.item_name))
			{
				screenshot_pair.paint_str = inventoryItem.item_name;
				screenshot_pair.stamp_str = "";
			}
			else
			{
				bool flag = InventoryUtils.IsStamp(inventoryItem.item_name);
				screenshot_pair.paint_str = inventory_ctr.Instance.GetPaintFromItemOrUseDefault(inventoryItem);
				screenshot_pair.stamp_str = (flag ? inventoryItem.item_name : inventory_ctr.Instance.GetStampFromItem(inventoryItem));
			}
			string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(inventoryItem.item_name, "Copy3dModelEntirely");
			screenshot_pair.paint_layout_item = inventory_ctr.Instance.GetLayoutItemFromItem(Startup.StringNullOrWhitespace(stringFromItemFile) ? inventoryItem.item_name : stringFromItemFile);
			screenshot_pair.glowCol = AssignGlowCol(screenshot_pair);
			Instance.screenshot_queue.Add(screenshot_pair);
		}
		else
		{
			original_sprite.Model3DScreenshotComplete(cached_model3d_graphics[item_unmodified]);
		}
	}

	private void InstantiateObjectForScreenshot(screenshot_pair pair)
	{
		InventoryItem inventoryItem = Get3dRenderSourceItem(pair.item_adjusted_for_rendering);
		bool itemBool = inventory_ctr.Instance.GetItemBool(inventoryItem.item_name, "is_wall_obj");
		bool itemBool2 = inventory_ctr.Instance.GetItemBool(inventoryItem.item_name, "is_flooring_obj");
		Action<GameObject> action = delegate(GameObject instance)
		{
			pair.obj = instance;
			OnObjectInstantiated(pair);
		};
		if (itemBool)
		{
			ModularObjectControl.Instance.CreateExampleWall(inventoryItem, action);
		}
		else if (itemBool2)
		{
			ModularObjectControl.Instance.CreateExampleFloor(inventoryItem, pair.paint_str, pair.stamp_str, pair.paint_layout_item, action);
		}
		else
		{
			ResourceControl.Instance.AsyncInstantiateWorldObjectPrefab(inventoryItem, null, action);
		}
	}

	private void OnObjectInstantiated(screenshot_pair pair)
	{
		GameObject instance = pair.obj;
		InventoryItem inventoryItem = Get3dRenderSourceItem(pair.item_adjusted_for_rendering);
		DetectParticles(pair);
		if (!inventory_ctr.Instance.GetItemBool(inventoryItem.item_name, "is_flooring_obj") && instance.GetComponent<PaintableObject>() != null)
		{
			inventory_ctr.inv_type_t itemType = inventory_ctr.Instance.GetItemType(pair.item_adjusted_for_rendering);
			float particle_scale = ((itemType == inventory_ctr.inv_type_t.armor || itemType == inventory_ctr.inv_type_t.helmet) ? 3f : 1f);
			instance.GetComponent<PaintableObject>().Colorize(pair.paint_str, pair.stamp_str, pair.paint_layout_item, inventoryItem.item_name, particle_scale, pair.paint_has_particles_and_model_supports_them, true);
		}
		instance.SetActive(false);
		ConstructionControl.Instance.DeleteUnnecessaryComponents(inventoryItem, instance);
		ConstructionControl.Instance.AdjustBuildableInstance(instance, inventoryItem, ConstructionControl.usage_context_t.on_item_screenshot, delegate
		{
			ItemSprite.RecursiveApplyLayer(instance.transform, LayerMask.NameToLayer("ItemScreenshot"), false);
			pair.obj_created = true;
		});
	}

	private void PositionCamera(screenshot_pair pair)
	{
		InventoryItem inventoryItem = Get3dRenderSourceItem(pair.item_adjusted_for_rendering);
		string text = Get3dLayoutSourceItem(pair.item_adjusted_for_rendering.item_name);
		float floatFromItemFile = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_camDist");
		float floatFromItemFile2 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_camHeight");
		float floatFromItemFile3 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_xRot");
		float floatFromItemFile4 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_yRot");
		float floatFromItemFile5 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_fov");
		float floatFromItemFile6 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_recenterX");
		float floatFromItemFile7 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_recenterY");
		float floatFromItemFile8 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_objRot");
		float floatFromItemFile9 = ResourceControl.Instance.GetFloatFromItemFile(text, "model3d_wep_tilt");
		bool flag = ResourceControl.Instance.GetStringFromItemFile(text, "dual_wield") == "true" && inventoryItem.item_name != "Painting";
		pair.obj.transform.position = Vector3.zero;
		if (inventoryItem.item_name == "Painting" || inventoryItem.item_name == "Blank Canvas")
		{
			pair.obj.transform.rotation = Quaternion.Euler(180f, 90f, 90f);
		}
		else
		{
			pair.obj.transform.rotation = Quaternion.identity;
		}
		pair.obj.transform.RotateAround(Vector3.left, floatFromItemFile9 * ((float)Math.PI / 180f));
		pair.obj.transform.RotateAround(Vector3.up, floatFromItemFile8 * 45f * ((float)Math.PI / 180f));
		if (flag)
		{
			Vector3 vector3FromItemFile = ResourceControl.Instance.GetVector3FromItemFile(text, "model3d_wep_dual_wield_offset");
			Vector3 vector3FromItemFile2 = ResourceControl.Instance.GetVector3FromItemFile(text, "model3d_wep_dual_wield_rotate");
			GameObject obj = pair.obj;
			GameObject gameObject = UnityEngine.Object.Instantiate(obj);
			PaintableObject component = gameObject.GetComponent<PaintableObject>();
			PaintableObject component2 = obj.GetComponent<PaintableObject>();
			if (component != null && component2 != null)
			{
				component.CopyLastRendererColorizationFrom(component2);
			}
			gameObject.transform.RotateAround(Vector3.right, vector3FromItemFile2.x * ((float)Math.PI / 180f));
			gameObject.transform.RotateAround(Vector3.forward, vector3FromItemFile2.y * ((float)Math.PI / 180f));
			gameObject.transform.RotateAround(Vector3.up, vector3FromItemFile2.z * ((float)Math.PI / 180f));
			gameObject.transform.position = gameObject.transform.position + vector3FromItemFile;
			gameObject.transform.SetParent(obj.transform);
			gameObject.SetActive(true);
		}
		pair.obj.transform.RotateAround(Vector3.up, 30f * ((float)Math.PI / 180f));
		inventory_ctr.inv_type_t itemType = inventory_ctr.Instance.GetItemType(inventoryItem);
		if (itemType == inventory_ctr.inv_type_t.armor || itemType == inventory_ctr.inv_type_t.helmet)
		{
			pair.obj.transform.localScale = Vector3.one * 0.333f;
		}
		else
		{
			pair.obj.transform.localScale = Vector3.one;
		}
		item_screenshots_cam.transform.rotation = Quaternion.identity;
		item_screenshots_cam.transform.position = new Vector3(0f, floatFromItemFile2, 0f - floatFromItemFile);
		item_screenshots_cam.transform.RotateAround(Vector3.zero, Vector3.up, floatFromItemFile3);
		item_screenshots_cam.transform.RotateAround(Vector3.zero, item_screenshots_cam.transform.right, floatFromItemFile4);
		item_screenshots_cam.fieldOfView = floatFromItemFile5;
		item_screenshots_cam.transform.position = item_screenshots_cam.transform.position + floatFromItemFile6 * item_screenshots_cam.transform.right * 0.02f + floatFromItemFile7 * item_screenshots_cam.transform.up * 0.02f;
		item_screenshots_cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
	}

	private void TakeParticlesScreenshot(screenshot_pair pair)
	{
		string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(Get3dRenderSourceItem(pair.item_adjusted_for_rendering.item_name), "model3d_override_particle_bg_col");
		Color color = ((stringFromItemFile != "") ? ParseRGBString(stringFromItemFile) : ((!pair.model_has_particles_by_default && !pair.paint_has_particles_and_model_supports_them) ? new Color(0f, 0f, 0f) : pair.glowCol));
		ShowLights(pair);
		item_screenshots_cam.backgroundColor = new Color(color.r, color.g, color.b, 0f);
		SetVisibleByTag(pair.obj.transform, "ItemScreenshotParticle", true);
		SetOtherVisibleByTag(pair.obj.transform, "ItemScreenshotParticle", false, true);
		SetVisibleByTag(pair.obj.transform, "ItemScreenshotHide", false);
		CaptureParticlesScreenshotWithAmbientOverride();
		HideLights(pair);
	}

	private Color AssignGlowCol(screenshot_pair pair)
	{
		string text = ResourceControl.Instance.GetStringFromItemFile(Get3dRenderSourceItem(pair.item_adjusted_for_rendering.item_name), "model3d_override_glow_col");
		if (text == "" && pair.paint_str != "")
		{
			text = ResourceControl.Instance.GetColorScheme(pair.paint_str).GetGlowCol();
		}
		switch (text)
		{
		case "faint_red":
			return RGBCol(217, 128, 128);
		case "faint_white":
			return RGBCol(185, 185, 185);
		case "lt_blue":
			return RGBCol(167, 230, 255);
		case "yellow":
			return RGBCol(242, 248, 130);
		case "lt_yellow":
			return RGBCol(242, 245, 190);
		case "blue":
			return RGBCol(110, 218, 252);
		case "lt_orange":
			return RGBCol(255, 215, 148);
		case "green":
			return RGBCol(90, 255, 24);
		case "purple":
			return RGBCol(208, 115, 255);
		default:
			return ParseRGBString(text);
		}
	}

	public void AddCachedGraphic(InventoryItem item, completed_item_screenshot tex)
	{
		cached_model3d_graphics.Add(item, tex);
	}

	private void DetectParticles(screenshot_pair pair)
	{
		if (HasTag(pair.obj.transform, "ItemScreenshotParticle"))
		{
			pair.model_has_particles_by_default = true;
			return;
		}
		string text = Get3dLayoutSourceItem(pair.item_adjusted_for_rendering.item_name);
		if (ResourceControl.Instance.GetStringFromItemFile(text, "ParticleTransform0") != "" && pair.paint_str != "" && ResourceControl.Instance.GetColorScheme(pair.paint_str).GetParticleBool("enabled"))
		{
			pair.paint_has_particles_and_model_supports_them = true;
		}
	}

	private void ApplyOutlineGlowWithoutParticles(screenshot_pair pair)
	{
		ScreenshotWithEffects.Instance.ApplyGlowOutlineWithoutParticles(pair.glowCol);
	}

	private void ApplyOutlineGlowWithParticles(screenshot_pair pair)
	{
		ScreenshotWithEffects.Instance.ApplyGlowOutlineWithParticles(pair.glowCol);
	}

	private void Finalize(screenshot_pair pair)
	{
		Texture2D texture2D = ScreenshotWithEffects.Instance.FinalizeTexture();
		completed_item_screenshot completed_item_screenshot = new completed_item_screenshot();
		completed_item_screenshot.texture = texture2D;
		if (pair.itemSprite != null)
		{
			pair.itemSprite.Model3DScreenshotComplete(completed_item_screenshot);
		}
		AddCachedGraphic(pair.item_unmodified_for_caching, completed_item_screenshot);
	}

	private void ShowLights(screenshot_pair pair)
	{
		pair.obj.SetActive(true);
		item_screenshots_light.SetActive(true);
	}

	private void HideLights(screenshot_pair pair)
	{
		pair.obj.SetActive(false);
		item_screenshots_light.SetActive(false);
	}

	public void CancelScreenshotByItemSprite(ItemSprite itemSprite)
	{
		for (int i = 0; i < screenshot_queue.Count; i++)
		{
			if (screenshot_queue[i].itemSprite == itemSprite)
			{
				screenshot_queue[i].cancelled = true;
				break;
			}
		}
	}

	private bool HasTag(Transform T, string tag)
	{
		if (T.gameObject.tag == tag)
		{
			return true;
		}
		for (int i = 0; i < T.childCount; i++)
		{
			if (HasTag(T.GetChild(i), tag))
			{
				return true;
			}
		}
		return false;
	}

	private void SetVisibility(GameObject G, bool state)
	{
		MeshRenderer component = G.GetComponent<MeshRenderer>();
		if (component != null)
		{
			component.enabled = state;
		}
		ParticleSystemRenderer component2 = G.GetComponent<ParticleSystemRenderer>();
		if (component2 != null)
		{
			ParticleSystem component3 = G.GetComponent<ParticleSystem>();
			if (state)
			{
				component3.Emit(3);
				component2.enabled = true;
			}
			else
			{
				component3.Clear();
				component2.enabled = false;
			}
		}
	}

	private void SetVisibleByTag(Transform T, string tag, bool state)
	{
		if (T.gameObject.tag == tag)
		{
			SetVisibility(T.gameObject, state);
		}
		for (int i = 0; i < T.childCount; i++)
		{
			SetVisibleByTag(T.GetChild(i), tag, state);
		}
	}

	private void SetOtherVisibleByTag(Transform T, string tag, bool state, bool ignore_root)
	{
		if (!ignore_root && T.gameObject.tag != tag)
		{
			SetVisibility(T.gameObject, state);
		}
		for (int i = 0; i < T.childCount; i++)
		{
			SetOtherVisibleByTag(T.GetChild(i), tag, state, false);
		}
	}

	public bool ShouldCancel(screenshot_pair pair)
	{
		if (pair.cancelled)
		{
			return true;
		}
		return pair.itemSprite == null;
	}

	private Color RGBCol(int r, int g, int b)
	{
		return new Color((float)r / 255f, (float)g / 255f, (float)b / 255f, 1f);
	}

	private Color ParseRGBString(string col_str)
	{
		int num = -1;
		int num2 = -1;
		for (int i = 0; i < col_str.Length; i++)
		{
			if (col_str[i] == ',')
			{
				if (num == -1)
				{
					num = i;
				}
				else if (num2 == -1)
				{
					num2 = i;
				}
			}
		}
		if (num2 == -1 || num == -1)
		{
			return Color.red;
		}
		int r = int.Parse(col_str.Substring(0, num), Startup.parse_culture);
		int g = int.Parse(col_str.Substring(num + 1, num2 - (num + 1)), Startup.parse_culture);
		int b = int.Parse(col_str.Substring(num2 + 1, col_str.Length - (num2 + 1)), Startup.parse_culture);
		return RGBCol(r, g, b);
	}


	private string Get3dRenderSourceItem(string item_name)
	{
		string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(item_name, "Copy3dModelEntirely");
		return Startup.StringNullOrWhitespace(stringFromItemFile) ? item_name : stringFromItemFile;
	}

	private string Get3dLayoutSourceItem(string item_name)
	{
		string stringFromItemFile = ResourceControl.Instance.GetStringFromItemFile(item_name, "Copy3dModelEntirely");
		if (!Startup.StringNullOrWhitespace(stringFromItemFile))
		{
			return stringFromItemFile;
		}
		string stringFromItemFile2 = ResourceControl.Instance.GetStringFromItemFile(item_name, "Copy3dModelPosition");
		return Startup.StringNullOrWhitespace(stringFromItemFile2) ? item_name : stringFromItemFile2;
	}

	private InventoryItem Get3dRenderSourceItem(InventoryItem item)
	{
		string text = Get3dRenderSourceItem(item.item_name);
		if (text == item.item_name)
		{
			return item;
		}
		return new InventoryItem(text, item.GetExtraDataCopy());
	}

	private void OnDestroy()
	{
		foreach (KeyValuePair<InventoryItem, completed_item_screenshot> cached_model3d_graphic in cached_model3d_graphics)
		{
			UnityEngine.Object.Destroy(cached_model3d_graphic.Value.texture);
		}
	}

	private void EnableObject(screenshot_pair pair)
	{
		ShowLights(pair);
		if (pair.model_has_particles_by_default || pair.paint_has_particles_and_model_supports_them)
		{
			SetVisibleByTag(pair.obj.transform, "ItemScreenshotParticle", false);
		}
		SetVisibleByTag(pair.obj.transform, "ItemScreenshotHide", false);
	}

	private void DisableObject(screenshot_pair pair)
	{
		pair.obj.SetActive(false);
		item_screenshots_light.SetActive(false);
	}

	private IEnumerator ClearUnusedItemSprites()
	{
		List<InventoryItem> itemsToRemove = new List<InventoryItem>();
		while (true)
		{
			yield return new WaitForSeconds(1f);
			itemsToRemove.Clear();
			foreach (KeyValuePair<InventoryItem, completed_item_screenshot> cached_model3d_graphic in cached_model3d_graphics)
			{
				if (cached_model3d_graphic.Value.num_item_sprites_using < 1)
				{
					itemsToRemove.Add(cached_model3d_graphic.Key);
				}
			}
			foreach (InventoryItem item in itemsToRemove)
			{
				if (cached_model3d_graphics.TryGetValue(item, out completed_item_screenshot value))
				{
					if (value.texture != null)
					{
						UnityEngine.Object.Destroy(value.texture);
					}
					cached_model3d_graphics.Remove(item);
				}
			}
		}
	}

	private void CaptureBaseScreenshotWithAmbientOverride()
	{
		Color ambientLight = RenderSettings.ambientLight;
		RenderSettings.ambientLight = item_screenshots_ambientCol;
		ScreenshotWithEffects.Instance.CaptureBaseScreenshot();
		RenderSettings.ambientLight = ambientLight;
	}

	private void CaptureParticlesScreenshotWithAmbientOverride()
	{
		Color ambientLight = RenderSettings.ambientLight;
		RenderSettings.ambientLight = item_screenshots_ambientCol;
		ScreenshotWithEffects.Instance.CaptureParticlesScreenshot();
		RenderSettings.ambientLight = ambientLight;
	}
}
