using System.Collections;
using UnityEngine;

public class GlobalInitializer : MonoBehaviour
{
	public static GlobalInitializer Instance;

	public GameObject menu_obj;

	public GameObject reward_obj;

	private static int curr_n_sessions_cached;

	public static int curr_n_sessions => 0;

	private void Start()
	{
	}

	private IEnumerator DelayedStart()
	{
		return null;
	}

	public static bool OldEnoughForSocials()
	{
		return false;
	}

	public static void TryGotoYoutubeChannel()
	{
	}

	public static void TryGotoTikTokChannel()
	{
	}

	public static void ShowSocialsAgeDeny()
	{
	}
}
