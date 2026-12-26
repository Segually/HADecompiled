using System.Collections;
using TMPro;
using UnityEngine;

public class YoutubeSubscribeCtr : MonoBehaviour
{
	public static YoutubeSubscribeCtr Instance;

	public GameObject main_screen;

	public GameObject loading_screen;

	public TextMeshProUGUI text_body;

	public TextMeshProUGUI text_subscribe;

	public TextMeshProUGUI text_no_thanks;

	public void Init()
	{
		main_screen.SetActive(true);
		loading_screen.SetActive(false);
		text_body.text = TranslationControl.Instance.TranslateGeneral("Subscribe for Hybrid Animals videos on Youtube, and receive 15 Gems!", "GUI");
		text_subscribe.text = TranslationControl.Instance.TranslateGeneral("SUBSCRIBE ON YOUTUBE", "GUI");
		text_no_thanks.text = TranslationControl.Instance.TranslateGeneral("No Thanks", "GUI");
	}

	public void PressSubscribe()
	{
		if (GlobalInitializer.OldEnoughForSocials())
		{
			GlobalInitializer.TryGotoYoutubeChannel();
			main_screen.SetActive(false);
			loading_screen.SetActive(true);
			StartCoroutine(DelayedGiveGems());
		}
		else
		{
			GlobalInitializer.ShowSocialsAgeDeny();
		}
	}

	private IEnumerator DelayedGiveGems()
	{
		yield return new WaitForSeconds(1.5f);
		WindowControl.Instance.ClickMiniwindowX();
		if (PlayerData.Instance.GetGlobalShort("got_youtube_gems") != 1)
		{
			PlayerData.Instance.SetGlobalShort("GEMS", (short)(PlayerData.Instance.GetGlobalShort("GEMS") + 15));
			string message = TranslationControl.Instance.TranslateGeneral("You have received 15 gems!", "GUI");
			PopupControl.Instance.ShowMessage(message, PopupControl.context.message, new InventoryItem("DEBUG-gem"));
			PlayerData.Instance.SetGlobalShort("got_youtube_gems", 1);
		}
	}

	public void PressNoThanks()
	{
		WindowControl.Instance.ClickMiniwindowX();
	}
}
