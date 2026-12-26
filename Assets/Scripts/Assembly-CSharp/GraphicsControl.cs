using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class GraphicsControl : MonoBehaviour
{
	public static GraphicsControl Instance;

	public bool initial_pixel_cap;

	public bool ShowLightingEffects()
	{
		return (uint)(GraphicsLevel_() - graphics_level.potato) > 2u;
	}

	public int HowMuchGrassToSpawn(int regular_num)
	{
		if (regular_num == 0)
		{
			return 0;
		}
		graphics_level graphics_level2 = GraphicsLevel_();
		if ((uint)(graphics_level2 - graphics_level.normal) < 3u)
		{
			return regular_num;
		}
		float num;
		if ((uint)(graphics_level2 - graphics_level.potato) < 2u)
		{
			num = 0.333f;
		}
		else
		{
			if (graphics_level2 != graphics_level.low)
			{
				return 1;
			}
			num = 0.666f;
		}
		int num2 = (int)((float)regular_num * num);
		if (num2 == 0)
		{
			return 1;
		}
		return num2;
	}

	public int GetNumFloorParticles(ModularObjectControl.segment segment)
	{
		graphics_level graphics_level2 = GraphicsLevel_();
		if ((uint)(graphics_level2 - graphics_level.normal) < 3u)
		{
			if (segment < ModularObjectControl.segment.topLeft_corner)
			{
				return 2;
			}
			if (segment <= ModularObjectControl.segment.bottomRight_corner)
			{
				return 1;
			}
			return 3;
		}
		if (graphics_level2 == graphics_level.low)
		{
			if (segment < ModularObjectControl.segment.topLeft_corner)
			{
				return 1;
			}
			if (segment <= ModularObjectControl.segment.bottomRight_corner)
			{
				return 0;
			}
			return 2;
		}
		return 0;
	}

	public bool ShowNonPlayerSplashes()
	{
		graphics_level graphics_level2 = GraphicsLevel_();
		if ((uint)(graphics_level2 - graphics_level.potato) < 3u)
		{
			return false;
		}
		return (uint)(graphics_level2 - graphics_level.normal) < 3u;
	}

	public bool ShouldDestroyParticle(QualityDestroyer.level _level)
	{
		switch (_level)
		{
		case QualityDestroyer.level._100_percent:
			return (uint)(GraphicsLevel_() - graphics_level.potato) <= 2u;
		case QualityDestroyer.level._66_percent:
			return (uint)(GraphicsLevel_() - graphics_level.potato) <= 1u;
		default:
			return false;
		}
	}

	public float GetResolutionMod()
	{
		switch (GraphicsLevel_())
		{
		case graphics_level.potato:
			return 0.625f;
		case graphics_level.very_low:
			return 0.7f;
		case graphics_level.low:
			return 0.775f;
		case graphics_level.normal:
			return 0.85f;
		case graphics_level.high:
			return 0.925f;
		default:
			return 1f;
		}
	}

	public void CapPixels()
	{
		float resolutionMod = GetResolutionMod();
		Screen.SetResolution((int)(resolutionMod * (float)original_screen_width), (int)(resolutionMod * (float)original_screen_height), FullScreenMode.FullScreenWindow);
	}

	public enum graphics_level
	{
		potato = 1,
		very_low = 2,
		low = 3,
		normal = 4,
		high = 5,
		very_high = 6
	}


	public bool fog_showing;


	public bool shadows_are_enabled;


	private int original_screen_width;


	private int original_screen_height;


	public void Init()
	{
		TrySetDefaults();
	}

	public void TrySetDefaults()
	{
		if (PlayerPrefs.GetInt("graphics_defaults_set") == 0)
		{
			PlayerPrefs.SetInt("GraphicsLevel", 4);
			PlayerPrefs.SetInt("graphics_defaults_set", 1);
		}
		else if (IsAndroid11OrLower() && (uint)(GraphicsLevel_() - graphics_level.high) <= 1u)
		{
			PlayerPrefs.SetInt("GraphicsLevel", 4);
		}
	}

	public static bool IsAndroid11OrLower()
	{
		// Added because the Java lookup only exists on Android and fails in the editor. The shipped game has no
		// platform check: the commented-out line below is how the method likely starts there.
		// using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("android.os.Build$VERSION"))
		if (Application.platform != RuntimePlatform.Android)
		{
			return false;
		}
		using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("android.os.Build$VERSION"))
		{
			return androidJavaClass.GetStatic<int>("SDK_INT") < 31;
		}
	}

	public graphics_level GraphicsLevel_()
	{
		return (graphics_level)PlayerPrefs.GetInt("GraphicsLevel");
	}

	public int SpecialAnimationFPS()
	{
		return ((uint)(GraphicsLevel_() - graphics_level.normal) <= 2u) ? 60 : 30;
	}

	public int DefaultAnimationFPS()
	{
		switch (GraphicsLevel_())
		{
		case graphics_level.potato:
		case graphics_level.very_low:
		case graphics_level.low:
			return 20;
		case graphics_level.very_high:
			return 60;
		default:
			return 30;
		}
	}

	public void TryEnableFog()
	{
		if (fog_showing || (uint)(GraphicsLevel_() - graphics_level.potato) < 3u)
		{
			return;
		}
		if ((int)CameraAnglesControl.Instance.curr_camera_mode_ == 1)
		{
			graphics_level graphics_level2 = GraphicsLevel_();
			if ((uint)(graphics_level2 - graphics_level.high) < 2u)
			{
				EnableFog(15f, 30f);
			}
			else if (graphics_level2 == graphics_level.normal)
			{
				EnableFog(10f, 20f);
			}
		}
		else if ((int)CameraAnglesControl.Instance.curr_camera_mode_ == 0 && DialogueControl.Instance.focus_type != 0)
		{
			graphics_level graphics_level3 = GraphicsLevel_();
			if ((uint)(graphics_level3 - graphics_level.high) <= 1u)
			{
				EnableFog(7.5f, 20f);
			}
			else if (graphics_level3 == graphics_level.normal)
			{
				EnableFog(5f, 15f);
			}
		}
	}

	private void EnableFog(float min_dist, float max_dist)
	{
		fog_showing = true;
		RenderSettings.fog = true;
		RenderSettings.fogMode = FogMode.Linear;
		RenderSettings.fogColor = Camera.main.backgroundColor;
		RenderSettings.fogStartDistance = min_dist;
		RenderSettings.fogEndDistance = max_dist;
	}

	public void TryDisableFog()
	{
		if (!fog_showing)
		{
			return;
		}
		string name = SceneManager.GetActiveScene().name;
		if (name == "Game")
		{
			if ((int)CameraAnglesControl.Instance.curr_camera_mode_ == 1)
			{
				if (!ShopControl.Instance.is_shop_window_open)
				{
					return;
				}
			}
			else if ((int)CameraAnglesControl.Instance.curr_camera_mode_ != 0)
			{
				return;
			}
		}
		else if (name != "Menu")
		{
			return;
		}
		DisableFog();
	}

	private void DisableFog()
	{
		fog_showing = false;
		RenderSettings.fog = false;
	}

	public bool CanHandleFog()
	{
		return (uint)(GraphicsLevel_() - graphics_level.potato) > 2u;
	}

	public void SetShadowsOnGameplay()
	{
		graphics_level graphics_level2 = GraphicsLevel_();
		if ((uint)(graphics_level2 - graphics_level.potato) < 3u)
		{
			QualitySettings.shadows = ShadowQuality.Disable;
			shadows_are_enabled = false;
		}
		else if ((uint)(graphics_level2 - graphics_level.normal) < 2u)
		{
			QualitySettings.shadows = ShadowQuality.HardOnly;
			QualitySettings.shadowResolution = ShadowResolution.Low;
			shadows_are_enabled = true;
		}
		else if (graphics_level2 == graphics_level.very_high)
		{
			QualitySettings.shadows = ShadowQuality.HardOnly;
			QualitySettings.shadowResolution = ShadowResolution.Medium;
			shadows_are_enabled = true;
		}
	}

	public void SetShadowsOnBreeder()
	{
		QualitySettings.shadows = ShadowQuality.HardOnly;
		QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
		shadows_are_enabled = true;
	}

	public void DelayedInitialCap()
	{
		StartCoroutine(DelayedInitialCapRoutine());
	}

	private IEnumerator DelayedInitialCapRoutine()
	{
		yield return new WaitForSeconds(1f);
		original_screen_width = Screen.currentResolution.width;
		original_screen_height = Screen.currentResolution.height;
		CapPixels();
	}
}
