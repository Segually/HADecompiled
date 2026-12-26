using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class AdvertUtils : MonoBehaviour
{
	public static AdvertUtils Instance;

	private int reward_seconds_remaining;

	private IEnumerator reward_ad_timer;

	public TextMeshProUGUI[] mystery_box_text_to_translate;

	public void ResetRewardSeconds()
	{
		reward_seconds_remaining = 210;
	}

	private IEnumerator RewardAdTimer()
	{
		int interval = 3;
		reward_seconds_remaining = 210;
		while (true)
		{
			yield return new WaitForSeconds(interval);
			if (!(SceneManager.GetActiveScene().name == "Game"))
			{
				continue;
			}
			if (BreedControl.Instance.state_t == BreedControl.state.none && (!PopupControl.Instance.popup_open || (uint)(PopupControl.Instance.curr_popup - 3) >= 2u))
			{
				reward_seconds_remaining = Mathf.Max(0, reward_seconds_remaining - interval);
			}
			if (DontShowRewardPopupRightNow() || reward_seconds_remaining >= 1)
			{
				continue;
			}
			yield return new WaitForSeconds(1.5f);
			if (!DontShowRewardPopupRightNow())
			{
				if (!(RateAppControl.Instance != null) || !RateAppControl.Instance.TryOpenRatingWindow())
				{
					InAppPurchaseControl.subscription_status curr_subscription_status = InAppPurchaseControl.Instance.curr_subscription_status;
					if (curr_subscription_status == InAppPurchaseControl.subscription_status.undetermined)
					{
						continue;
					}
					if (curr_subscription_status == InAppPurchaseControl.subscription_status.NOT_SUBSCRIBED)
					{
						PopupControl.Instance.ShowRewardAskPopup(reward_ad_type.on_popup);
					}
				}
				reward_seconds_remaining = 210;
			}
		}
	}

	public bool DontShowRewardPopupRightNow()
	{
		if (SceneManager.GetActiveScene().name == "Menu")
		{
			return true;
		}
		if (WindowControl.Instance.ImportantWindowIsOpen())
		{
			return true;
		}
		if (PlayerData.Instance.GetGlobalShort("dev_mode") == 1)
		{
			return true;
		}
		if (!(GameController.Instance.player != null))
		{
			return true;
		}
		if (GameController.Instance.player.GetComponent<CreatureBrain>().main_target != null && GameController.Instance.player.GetComponent<CreatureBrain>().main_target.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature)
		{
			return true;
		}
		foreach (KeyValuePair<string, GameObject> active_combatant in MobControl.Instance.active_combatants)
		{
			GameObject value = active_combatant.Value;
			if (value != null && value != null && value.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature && value.GetComponent<SharedCreature>().IsTargettingPlayerOrMyCompanions(true, false))
			{
				return true;
			}
		}
		return false;
	}

	public void TranslateMysteryBoxText()
	{
		for (int i = 0; i < mystery_box_text_to_translate.Length; i++)
		{
			TMP_Text text = mystery_box_text_to_translate[i];
			text.text = TranslationControl.Instance.TranslateGeneral(text.text, "Market");
		}
	}

	public void InvertedTranslateMysteryBoxText()
	{
		for (int i = 0; i < mystery_box_text_to_translate.Length; i++)
		{
			TMP_Text text = mystery_box_text_to_translate[i];
			text.text = TranslationControl.Instance.TranslateGeneralBackwards(text.text, "Market");
		}
	}

	public enum reward_ad_type
	{
		none = 0,
		on_popup = 1,
		on_free_gems_button = 2
	}


	public reward_ad_type reward_ad_type_t;


	private const string backupReminderSecondsRemainingKey = "backup_reminder_seconds_remaining";


	private const int backupReminderIntervalSeconds = 7200;


	private const int backupReminderPersistIntervalSeconds = 60;


	private int backup_reminder_seconds_remaining;


	private int backup_reminder_seconds_since_persist;


	private bool backup_reminder_timer_loaded;


	private IEnumerator backup_reminder_timer;


	public void Init()
	{
		reward_ad_timer = RewardAdTimer();
		StartCoroutine(reward_ad_timer);
		backup_reminder_timer = BackupReminderTimer();
		StartCoroutine(backup_reminder_timer);
	}


	public void ResetBackupReminderTimer()
	{
		backup_reminder_timer_loaded = true;
		backup_reminder_seconds_remaining = backupReminderIntervalSeconds;
		backup_reminder_seconds_since_persist = 0;
		PersistBackupReminderTimer();
	}


	private void PersistBackupReminderTimer()
	{
		if (backup_reminder_timer_loaded)
		{
			PlayerPrefs.SetInt(backupReminderSecondsRemainingKey, backup_reminder_seconds_remaining);
			PlayerPrefs.Save();
		}
	}


	private void OnApplicationPause(bool pause)
	{
		if (pause)
		{
			PersistBackupReminderTimer();
		}
	}


	private void OnApplicationQuit()
	{
		PersistBackupReminderTimer();
	}


	private IEnumerator BackupReminderTimer()
	{
		int interval = 3;
		backup_reminder_seconds_remaining = PlayerPrefs.GetInt(backupReminderSecondsRemainingKey, backupReminderIntervalSeconds);
		backup_reminder_timer_loaded = true;
		while (true)
		{
			yield return new WaitForSeconds(interval);
			if (!ShouldCountBackupReminderGameplayTime())
			{
				continue;
			}
			backup_reminder_seconds_remaining = Mathf.Max(0, backup_reminder_seconds_remaining - interval);
			backup_reminder_seconds_since_persist += interval;
			if (backup_reminder_seconds_since_persist >= backupReminderPersistIntervalSeconds)
			{
				PersistBackupReminderTimer();
				backup_reminder_seconds_since_persist = 0;
			}
			if (backup_reminder_seconds_remaining > 0)
			{
				continue;
			}
			yield return new WaitForSeconds(1.5f);
			if (ShouldCountBackupReminderGameplayTime())
			{
				PopupControl.Instance.ShowBackupReminder();
				ResetBackupReminderTimer();
			}
		}
	}


	private bool ShouldCountBackupReminderGameplayTime()
	{
		if (SceneManager.GetActiveScene().name != "Game")
		{
			return false;
		}
		if (PopupControl.Instance == null || PopupControl.Instance.popup_open)
		{
			return false;
		}
		if (GameController.Instance == null || GameController.Instance.pause)
		{
			return false;
		}
		if (BreedControl.Instance != null && BreedControl.Instance.state_t != BreedControl.state.none)
		{
			return false;
		}
		return !DontShowRewardPopupRightNow();
	}
}
