using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;
using TMPro;
using UnityEngine;

public class BackupControl : MonoBehaviour
{
	private enum ScanStage
	{
		Lightweight = 0,
		LimitedHeavy = 1,
		ArbitraryHeavy = 2
	}

	private enum SaveKind
	{
		Unknown = 0,
		RootLight = 1,
		GeneralGlobal = 2,
		SlotLight = 3,
		ItemBearing = 4,
		ClumpedChunks = 5,
		ClumpedBaskets = 6,
		ClumpedZoneDatas = 7,
		BiomeMap = 8,
		BanditCampMap = 9,
		BanditCampInstance = 10,
		TeleGraphic = 11,
		CaveData = 12
	}

	private enum CloudArchiveKind
	{
		Lite = 0,
		Full = 1
	}

	private class SaveCandidate
	{
		public string fullPath;

		public string displayPath;

		public ScanStage stage;

		public SaveKind kind;

		public byte[] originalBytes;

		public long rawBytes;

		public long cloudPayloadBytes;

		public long preparedBytesNoPaintingData;

		public bool hasPaintingData;

		public bool containsInventoryItems;

		public bool generatedOnlyChunkFile;

		public bool isOrphanedWorldData;

		public float distanceFromOrigin;

		public string error;
	}

	private class ScanReport
	{
		public int totalFiles;

		public int scannedFiles;

		public int errorFiles;

		public List<string> errorSamples = new List<string>();

		public long rawBytes;

		public long cloudPayloadBytes;

		public int strippedPaintingItems;

		public int strippedRecordItems;

		public int playerPrefsSaved;

		public List<MediaStripCandidate> mediaStripCandidates = new List<MediaStripCandidate>();
	}

	private class MediaStripCandidate
	{
		public SaveCandidate file;

		public string segmentName;

		public string prefix;

		public string nestedPrefix;

		public string itemId;

		public string blankItemId;

		public long savedBytes;

		public bool selected;
	}

	private class CloudArchive
	{
		public DateTime savedAtUtc;

		public List<CloudArchiveFile> files = new List<CloudArchiveFile>();

		public List<CloudPlayerPrefEntry> playerPrefs = new List<CloudPlayerPrefEntry>();
	}

	private class CloudArchiveFile
	{
		public string relativePath;

		public byte[] bytes;
	}

	[Serializable]
	private class CloudPlayerPrefEntry
	{
		[NonSerialized]
		public string raw_k;

		[NonSerialized]
		public string raw_v;

		public string k;

		public string t;

		public string v;
	}

	public static BackupControl Instance;

	private const string cloudSaveFileName = "hybrid_animals_lite_cloud_save_v1";

	private const string fullCloudSaveFileName = "hybrid_animals_full_cloud_save_v1";

	private const int cloudPayloadVersion = 2;

	private const string cloudPayloadMagic = "HYBRID_LITE_CLOUD_SAVE";

	private const string fullCloudPayloadMagic = "HYBRID_FULL_CLOUD_SAVE";

	private const string lastCloudSaveUtcKey = "lite_cloud_save_utc";

	private const string lastCloudLoadSuccessUtcKey = "lite_cloud_load_success_utc";

	private const string lastCloudLoadFailureUtcKey = "lite_cloud_load_failure_utc";

	private const double cloudSaveCooldownHours = 24.0;

	private const double cloudLoadSuccessCooldownHours = 24.0;

	private const double cloudLoadFailureCooldownMinutes = 15.0;

	private const long googlePlaySavedGameLimitBytes = 3145728L;

	private const int liteCloudMaxFileCount = 128;

	private const int fullCloudMaxFileCount = 100000;

	private const int cloudMaxPlayerPrefCount = 4096;

	private const int cloudPrefKeyPercentDecodeMaxPasses = 2;

	private const int cloudPrefValuePercentDecodeMaxPasses = 2;

	public GameObject splashMessage;

	public GameObject splashYesNo;

	public GameObject splashLoading;

	public GameObject splashStyleChoice;

	public TextMeshProUGUI splashMessageText;

	public TextMeshProUGUI splashYesNoText;

	public TextMeshProUGUI splashLoadingText;

	public TextMeshProUGUI yesButtonText;

	public TextMeshProUGUI noButtonText;

	public GameObject messageOkayButton;

	public TextMeshProUGUI messageOkayButtonText;

	public TextMeshProUGUI styleQuestionText;

	public TextMeshProUGUI styleLiteChoiceHeaderText;

	public TextMeshProUGUI styleLiteChoiceText;

	public TextMeshProUGUI styleFullChoiceHeaderText;

	public TextMeshProUGUI styleFullChoiceText;

	public CanvasGroup styleFullChoiceCanvasGroup;

	private Coroutine activeRoutine;

	private bool cancelRequested;

	private bool messageOkReturnsToStyleChoice;

	private bool styleChoiceIsLoad;

	public bool noButtonMessageLock;

	private byte[] pendingCloudLoadBytes;

	private DateTime pendingCloudLoadModifiedUtc;

	private Action onPressOkay;

	private Action onPressBack;

	private Action onPressYes;

	private Action onPressNo;

	private readonly Dictionary<int, float> basketDistances = new Dictionary<int, float>();

	private readonly Dictionary<int, float> shackDistances = new Dictionary<int, float>();

	private void Awake()
	{
		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private string TranslateMenu(string text)
	{
		return TranslationControl.Instance.TranslateGeneral(text, "Menu");
	}

	public static BackupControl GetOrCreate()
	{
		if (Instance != null)
		{
			return Instance;
		}
		if (MenuController.Instance == null)
		{
			return null;
		}
		BackupControl control = MenuController.Instance.GetComponent<BackupControl>();
		if (control != null)
		{
			Instance = control;
		}
		else
		{
			Instance = MenuController.Instance.gameObject.AddComponent<BackupControl>();
		}
		return Instance;
	}

	public bool HasActiveOperation()
	{
		return activeRoutine != null;
	}

	public bool BlocksMenuBack()
	{
		return noButtonMessageLock;
	}

	public bool TryHandleMenuBack()
	{
		if (!noButtonMessageLock)
		{
			Action action = onPressBack;
			if (action == null)
			{
				return false;
			}
			ClearPromptActions();
			if (AudioControl.Instance != null)
			{
				AudioControl.Instance.PlayGenericClick();
			}
			action();
		}
		return true;
	}

	public void ClickedCloudMessageOkay()
	{
		PressOkay();
	}

	public void PressOkay()
	{
		if (noButtonMessageLock)
		{
			return;
		}
		if (onPressOkay != null)
		{
			Action action = onPressOkay;
			ClearPromptActions();
			if (AudioControl.Instance != null)
			{
				AudioControl.Instance.PlayGenericClick();
			}
			action();
			return;
		}
		if (messageOkReturnsToStyleChoice)
		{
			if (AudioControl.Instance != null)
			{
				AudioControl.Instance.PlayGenericClick();
			}
			messageOkReturnsToStyleChoice = false;
			ShowStyleChoice();
			return;
		}
		if (MenuController.Instance != null)
		{
			MenuController.Instance.PressBack();
		}
	}

	public void CancelCurrentOperation()
	{
		if (!noButtonMessageLock && activeRoutine != null)
		{
			cancelRequested = true;
			StopCoroutine(activeRoutine);
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save scan cancelled."));
		}
	}

	public void PressSaveToCloud()
	{
		EnsureUi();
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		HideAllSplashes();
		styleChoiceIsLoad = false;
		cancelRequested = false;
		if (activeRoutine != null)
		{
			StopCoroutine(activeRoutine);
			activeRoutine = null;
		}
		ShowStyleChoice();
	}

	public void PressLoadFromCloud()
	{
		EnsureUi();
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		HideAllSplashes();
		styleChoiceIsLoad = true;
		cancelRequested = false;
		if (activeRoutine != null)
		{
			StopCoroutine(activeRoutine);
			activeRoutine = null;
		}
		ShowStyleChoice();
	}

	private void StartLiteCloudSave()
	{
		EnsureUi();
		HideAllSplashes();
		cancelRequested = false;
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		string cooldown = GetCloudSaveCooldownMessage();
		if (!string.IsNullOrEmpty(cooldown))
		{
			ShowMessage(cooldown);
			return;
		}
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services != null && services.IsCloudSaveServiceSignedIn())
		{
			BeginLiteCloudSave();
			return;
		}
		ShowActionMessage(TranslateMenu("We use PROVIDER for cloud save. When you press 'Continue' it will sign you in to PROVIDER, and save your game to the cloud.").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), BeginLiteCloudSave, ShowStyleChoice);
	}

	private void BeginLiteCloudSave()
	{
		string cooldown = GetCloudSaveCooldownMessage();
		if (!string.IsNullOrEmpty(cooldown))
		{
			ShowMessage(cooldown);
			return;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Signing in to PROVIDER").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), 0f));
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			HandleLiteCloudSaveSignInResult("UnavailableOnThisPlatform");
			return;
		}
		services.EnsureCloudSaveServiceSignedIn(HandleLiteCloudSaveSignInResult);
	}

	private void HandleLiteCloudSaveSignInResult(string signInStatus)
	{
		if (signInStatus == "Success")
		{
			if (activeRoutine != null)
			{
				StopCoroutine(activeRoutine);
			}
			activeRoutine = StartCoroutine(PerformLiteCloudSaveCoroutine());
			return;
		}
		activeRoutine = null;
		ShowMessage(TranslateMenu("PROVIDER sign-in failed: STATUS").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("STATUS", signInStatus));
	}

	private IEnumerator PerformLiteCloudSaveCoroutine()
	{
		ScanReport report = new ScanReport();
		List<SaveCandidate> files = BuildCandidateList(report);
		if (files.Count == 0)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("No local save files were found to upload."));
			yield break;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Preparing cloud save"), 5f));
		yield return null;
		for (int i = 0; i < files.Count; i++)
		{
			ScanOneFile(files[i], report);
			ShowLoading(BuildPercentText(TranslateMenu("Preparing cloud save"), Mathf.Lerp(10f, 70f, (i + 1f) / files.Count)));
			yield return null;
			if (cancelRequested)
			{
				activeRoutine = null;
				yield break;
			}
		}
		ApplyMinimumMediaStripping(files, report);
		if (report.errorFiles > 0)
		{
			activeRoutine = null;
			ShowMessage(BuildScanErrorMessage(report));
			yield break;
		}
		if (report.cloudPayloadBytes > googlePlaySavedGameLimitBytes)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Lite cloud save is too large (SIZE). Please remove some inventory Paintings or Saved Records and try again.").Replace("SIZE", FormatBytes(report.cloudPayloadBytes)));
			yield break;
		}
		PlayerPrefs.Save();
		DateTime savedAtUtc = DateTime.UtcNow;
		byte[] payload;
		try
		{
			payload = BuildCloudArchive(files, report, savedAtUtc);
		}
		catch (Exception ex)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save failed: could not prepare the save data.") + "\n\n" + ex.Message);
			yield break;
		}
		if (payload.Length > googlePlaySavedGameLimitBytes)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Lite cloud save is too large (SIZE). Please remove some inventory Paintings or Saved Records and try again.").Replace("SIZE", FormatBytes(payload.Length)));
			yield break;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Uploading cloud save"), 85f));
		yield return null;
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
			yield break;
		}
		GameServicesControl.CloudSaveWriteResult result = null;
		yield return services.SaveCloudData(cloudSaveFileName, payload, BuildCloudSaveDescription(report, payload.Length, savedAtUtc), delegate(GameServicesControl.CloudSaveWriteResult r)
		{
			result = r;
		});
		if (result != null && result.error_message != "UnavailableOnThisPlatform" && result.success)
		{
			WriteLastCloudSaveTime(savedAtUtc);
			if (AdvertUtils.Instance != null)
			{
				AdvertUtils.Instance.ResetBackupReminderTimer();
			}
			ShowLoading(BuildPercentText(TranslateMenu("Cloud save complete"), 100f));
			yield return null;
			activeRoutine = null;
			int savedCount = report.scannedFiles + (report.playerPrefsSaved > 0 ? 1 : 0);
			ShowMessage(string.Concat(TranslateMenu("Lite Cloud Save Complete"), "\n", TranslateMenu("Cloud save size: SIZE").Replace("SIZE", FormatBytes(payload.Length)), "\n", TranslateMenu("Files saved: COUNT").Replace("COUNT", savedCount.ToString(CultureInfo.InvariantCulture))));
			yield break;
		}
		activeRoutine = null;
		if (result != null && result.error_message == "UnavailableOnThisPlatform")
		{
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
			yield break;
		}
		string error = result == null || string.IsNullOrEmpty(result.error_message) ? TranslateMenu("Unknown error") : result.error_message;
		ShowMessage(TranslateMenu("Cloud save failed while uploading to PROVIDER: ERROR").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("ERROR", error));
	}

	private void StartFullCloudSave()
	{
		EnsureUi();
		HideAllSplashes();
		cancelRequested = false;
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		if (!CanUseFullCloudSave())
		{
			ShowMessage(TranslateMenu("Full Upload is not available yet"), true);
			return;
		}
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services != null && services.IsCloudSaveServiceSignedIn())
		{
			BeginFullCloudSave();
			return;
		}
		ShowActionMessage(TranslateMenu("We use PROVIDER for cloud save. When you press 'Continue' it will sign you in to PROVIDER, and save your game to the cloud.").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), BeginFullCloudSave, ShowStyleChoice);
	}

	private void BeginFullCloudSave()
	{
		if (!CanUseFullCloudSave())
		{
			ShowMessage(TranslateMenu("Full Upload is not available yet"), true);
			return;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Signing in to PROVIDER").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), 0f));
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			HandleFullCloudSaveSignInResult("UnavailableOnThisPlatform");
			return;
		}
		services.EnsureCloudSaveServiceSignedIn(HandleFullCloudSaveSignInResult);
	}

	private void HandleFullCloudSaveSignInResult(string signInStatus)
	{
		if (signInStatus == "Success")
		{
			if (activeRoutine != null)
			{
				StopCoroutine(activeRoutine);
			}
			activeRoutine = StartCoroutine(PerformFullCloudSaveCoroutine());
			return;
		}
		activeRoutine = null;
		ShowMessage(TranslateMenu("PROVIDER sign-in failed: STATUS").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("STATUS", signInStatus));
	}

	private IEnumerator PerformFullCloudSaveCoroutine()
	{
		ScanReport report = new ScanReport();
		List<SaveCandidate> files = BuildFullCandidateList(report);
		if (files.Count == 0)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("No local save files were found to upload."));
			yield break;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Preparing cloud save"), 5f));
		yield return null;
		for (int i = 0; i < files.Count; i++)
		{
			ScanOneFullFile(files[i], report);
			ShowLoading(BuildPercentText(TranslateMenu("Preparing cloud save"), Mathf.Lerp(10f, 70f, (i + 1f) / files.Count)));
			yield return null;
			if (cancelRequested)
			{
				activeRoutine = null;
				yield break;
			}
		}
		if (report.errorFiles > 0)
		{
			activeRoutine = null;
			ShowMessage(BuildScanErrorMessage(report));
			yield break;
		}
		PlayerPrefs.Save();
		DateTime savedAtUtc = DateTime.UtcNow;
		byte[] payload;
		try
		{
			payload = BuildCloudArchive(files, report, savedAtUtc, CloudArchiveKind.Full);
		}
		catch (Exception ex)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save failed: could not prepare the save data.") + "\n\n" + ex.Message);
			yield break;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Uploading cloud save"), 85f));
		yield return null;
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
			yield break;
		}
		GameServicesControl.CloudSaveWriteResult result = null;
		yield return services.SaveCloudData(fullCloudSaveFileName, payload, BuildCloudSaveDescription(report, payload.Length, savedAtUtc, CloudArchiveKind.Full), delegate(GameServicesControl.CloudSaveWriteResult r)
		{
			result = r;
		});
		if (result != null && result.error_message != "UnavailableOnThisPlatform" && result.success)
		{
			WriteLastCloudSaveTime(savedAtUtc);
			if (AdvertUtils.Instance != null)
			{
				AdvertUtils.Instance.ResetBackupReminderTimer();
			}
			ShowLoading(BuildPercentText(TranslateMenu("Cloud save complete"), 100f));
			yield return null;
			activeRoutine = null;
			int savedCount = report.scannedFiles + (report.playerPrefsSaved > 0 ? 1 : 0);
			ShowMessage(string.Concat(TranslateMenu("Full Cloud Save Complete"), "\n", TranslateMenu("Cloud save size: SIZE").Replace("SIZE", FormatBytes(payload.Length)), "\n", TranslateMenu("Files saved: COUNT").Replace("COUNT", savedCount.ToString(CultureInfo.InvariantCulture))));
			yield break;
		}
		activeRoutine = null;
		if (result != null && result.error_message == "UnavailableOnThisPlatform")
		{
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
			yield break;
		}
		string error = result == null || string.IsNullOrEmpty(result.error_message) ? TranslateMenu("Unknown error") : result.error_message;
		ShowMessage(TranslateMenu("Cloud save failed while uploading to PROVIDER: ERROR").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("ERROR", error));
	}

	private void StartLiteCloudLoad()
	{
		EnsureUi();
		HideAllSplashes();
		cancelRequested = false;
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		string cooldown = GetCloudLoadCooldownMessage();
		if (!string.IsNullOrEmpty(cooldown))
		{
			ShowMessage(cooldown);
			return;
		}
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services != null && services.IsCloudSaveServiceSignedIn())
		{
			BeginLiteCloudLoad();
			return;
		}
		ShowActionMessage(TranslateMenu("We use PROVIDER for cloud save. When you press 'Continue' it will sign you in to PROVIDER, and load your game from the cloud.").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), BeginLiteCloudLoad, ShowStyleChoice);
	}

	private void BeginLiteCloudLoad()
	{
		string cooldown = GetCloudLoadCooldownMessage();
		if (!string.IsNullOrEmpty(cooldown))
		{
			ShowMessage(cooldown);
			return;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Signing in to PROVIDER").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), 0f));
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			HandleLiteCloudLoadSignInResult("UnavailableOnThisPlatform");
			return;
		}
		services.EnsureCloudSaveServiceSignedIn(HandleLiteCloudLoadSignInResult);
	}

	private void HandleLiteCloudLoadSignInResult(string signInStatus)
	{
		if (signInStatus == "Success")
		{
			if (activeRoutine != null)
			{
				StopCoroutine(activeRoutine);
			}
			activeRoutine = StartCoroutine(CheckForLiteCloudSaveCoroutine());
			return;
		}
		activeRoutine = null;
		ShowMessage(TranslateMenu("PROVIDER sign-in failed: STATUS").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("STATUS", signInStatus));
	}

	private IEnumerator CheckForLiteCloudSaveCoroutine()
	{
		ShowLoading(BuildPercentText(TranslateMenu("Checking for cloud save"), 15f));
		yield return null;
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
			yield break;
		}
		GameServicesControl.CloudSaveReadResult result = null;
		yield return services.LoadCloudData(cloudSaveFileName, delegate(GameServicesControl.CloudSaveReadResult r)
		{
			result = r;
		});
		if (result != null && !result.no_save_found && result.error_message != "UnavailableOnThisPlatform" && result.success)
		{
			pendingCloudLoadBytes = result.cloud_save_bytes;
			pendingCloudLoadModifiedUtc = result.last_modified_utc;
			ShowLoading(BuildPercentText(TranslateMenu("Cloud save found"), 100f));
			yield return null;
			activeRoutine = null;
			ShowActionMessage(string.Concat(TranslateMenu("You last made a lite-save to the cloud on:"), "\n", GetCloudSaveTimestampDisplay(pendingCloudLoadBytes, pendingCloudLoadModifiedUtc), "\n\n", TranslateMenu("Would you like to load this save?"), "\n\n", TranslateMenu("<color=#ff0000>WARNING: loading a cloud save will overwrite whatever is currently written on your device!</color>")), ConfirmLiteCloudLoad, ShowStyleChoice);
			yield break;
		}
		activeRoutine = null;
		if (result == null)
		{
			ShowMessage(TranslateMenu("Cloud load failed: unknown error"));
		}
		else if (result.no_save_found)
		{
			ShowMessage(TranslateMenu("You have not saved anything to the cloud"));
		}
		else if (result.error_message == "UnavailableOnThisPlatform")
		{
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
		}
		else
		{
			string error = string.IsNullOrEmpty(result.error_message) ? TranslateMenu("Unknown error") : result.error_message;
			ShowMessage(TranslateMenu("Cloud load failed while reading PROVIDER cloud save data: ERROR").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("ERROR", error));
		}
	}

	private void StartFullCloudLoad()
	{
		EnsureUi();
		HideAllSplashes();
		cancelRequested = false;
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		if (!CanUseFullCloudSave())
		{
			ShowMessage(TranslateMenu("Full Download is not available yet"), true);
			return;
		}
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services != null && services.IsCloudSaveServiceSignedIn())
		{
			BeginFullCloudLoad();
			return;
		}
		ShowActionMessage(TranslateMenu("We use PROVIDER for cloud save. When you press 'Continue' it will sign you in to PROVIDER, and load your game from the cloud.").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), BeginFullCloudLoad, ShowStyleChoice);
	}

	private void BeginFullCloudLoad()
	{
		if (!CanUseFullCloudSave())
		{
			ShowMessage(TranslateMenu("Full Download is not available yet"), true);
			return;
		}
		ShowLoading(BuildPercentText(TranslateMenu("Signing in to PROVIDER").Replace("PROVIDER", GetCloudSaveProviderDisplayName()), 0f));
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			HandleFullCloudLoadSignInResult("UnavailableOnThisPlatform");
			return;
		}
		services.EnsureCloudSaveServiceSignedIn(HandleFullCloudLoadSignInResult);
	}

	private void HandleFullCloudLoadSignInResult(string signInStatus)
	{
		if (signInStatus == "Success")
		{
			if (activeRoutine != null)
			{
				StopCoroutine(activeRoutine);
			}
			activeRoutine = StartCoroutine(CheckForFullCloudSaveCoroutine());
			return;
		}
		activeRoutine = null;
		ShowMessage(TranslateMenu("PROVIDER sign-in failed: STATUS").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("STATUS", signInStatus));
	}

	private IEnumerator CheckForFullCloudSaveCoroutine()
	{
		ShowLoading(BuildPercentText(TranslateMenu("Checking for cloud save"), 15f));
		yield return null;
		GameServicesControl services = GameServicesControl.GetOrCreate();
		if (services == null)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
			yield break;
		}
		GameServicesControl.CloudSaveReadResult result = null;
		yield return services.LoadCloudData(fullCloudSaveFileName, delegate(GameServicesControl.CloudSaveReadResult r)
		{
			result = r;
		});
		if (result != null && !result.no_save_found && result.error_message != "UnavailableOnThisPlatform" && result.success)
		{
			pendingCloudLoadBytes = result.cloud_save_bytes;
			pendingCloudLoadModifiedUtc = result.last_modified_utc;
			ShowLoading(BuildPercentText(TranslateMenu("Cloud save found"), 100f));
			yield return null;
			activeRoutine = null;
			ShowActionMessage(string.Concat(TranslateMenu("You last made a full-save to the cloud on:"), "\n", GetCloudSaveTimestampDisplay(pendingCloudLoadBytes, pendingCloudLoadModifiedUtc, CloudArchiveKind.Full), "\n\n", TranslateMenu("Would you like to load this save?"), "\n\n", TranslateMenu("<color=#ff0000>WARNING: loading a full cloud save will replace all local save files on this device!</color>")), ConfirmFullCloudLoad, ShowStyleChoice);
			yield break;
		}
		activeRoutine = null;
		if (result == null)
		{
			ShowMessage(TranslateMenu("Cloud load failed: unknown error"));
		}
		else if (result.no_save_found)
		{
			ShowMessage(TranslateMenu("You have not saved anything to the cloud"));
		}
		else if (result.error_message == "UnavailableOnThisPlatform")
		{
			ShowMessage(TranslateMenu("Cloud save is only available on a supported device build."));
		}
		else
		{
			string error = string.IsNullOrEmpty(result.error_message) ? TranslateMenu("Unknown error") : result.error_message;
			ShowMessage(TranslateMenu("Cloud load failed while reading PROVIDER cloud save data: ERROR").Replace("PROVIDER", GetCloudSaveProviderDisplayName()).Replace("ERROR", error));
		}
	}

	private void ConfirmLiteCloudLoad()
	{
		if (activeRoutine != null)
		{
			StopCoroutine(activeRoutine);
		}
		activeRoutine = StartCoroutine(PerformLiteCloudLoadCoroutine());
	}

	private void ConfirmFullCloudLoad()
	{
		if (activeRoutine != null)
		{
			StopCoroutine(activeRoutine);
		}
		activeRoutine = StartCoroutine(PerformFullCloudLoadCoroutine());
	}

	private IEnumerator PerformLiteCloudLoadCoroutine()
	{
		byte[] bytes = pendingCloudLoadBytes;
		pendingCloudLoadBytes = null;
		if (bytes == null || bytes.Length == 0)
		{
			WriteLastFailedCloudLoadTime(DateTime.UtcNow);
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud load failed: no cloud save data was available to restore."));
			yield break;
		}
		ShowLoading(BuildCloudLoadPercentText(TranslateMenu("Reading cloud save"), 0f));
		yield return null;
		CloudArchive archive;
		try
		{
			archive = ReadCloudArchive(bytes);
		}
		catch (Exception ex)
		{
			WriteLastFailedCloudLoadTime(DateTime.UtcNow);
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud load failed: could not read the cloud save data.") + "\n\n" + ex.Message);
			yield break;
		}
		ShowLoading(BuildCloudLoadPercentText(TranslateMenu("Removing current local save"), 40f));
		yield return null;
		try
		{
			RestoreCloudArchive(archive);
			RestoreCloudPlayerPrefs(archive.playerPrefs, true);
			WriteLastSuccessfulCloudLoadTime(DateTime.UtcNow);
		}
		catch (Exception ex)
		{
			WriteLastFailedCloudLoadTime(DateTime.UtcNow);
			activeRoutine = null;
			ShowNoButtonMessage(TranslateMenu("Cloud load did not fully complete.") + "\n" + TranslateMenu("Error: ERROR").Replace("ERROR", ex.Message) + "\n\n" + TranslateMenu("Please try to load your cloud save again. You must restart your game now."));
			yield break;
		}
		ShowLoading(BuildCloudLoadPercentText(TranslateMenu("Cloud load complete"), 100f));
		yield return null;
		activeRoutine = null;
		ShowNoButtonMessage(TranslateMenu("Cloud Load Succeeded.") + "\n" + TranslateMenu("Please Restart Your Game."));
	}

	private IEnumerator PerformFullCloudLoadCoroutine()
	{
		byte[] bytes = pendingCloudLoadBytes;
		pendingCloudLoadBytes = null;
		if (bytes == null || bytes.Length == 0)
		{
			WriteLastFailedCloudLoadTime(DateTime.UtcNow);
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud load failed: no cloud save data was available to restore."));
			yield break;
		}
		ShowLoading(BuildCloudLoadPercentText(TranslateMenu("Reading cloud save"), 0f));
		yield return null;
		CloudArchive archive;
		try
		{
			archive = ReadCloudArchive(bytes, CloudArchiveKind.Full);
		}
		catch (Exception ex)
		{
			WriteLastFailedCloudLoadTime(DateTime.UtcNow);
			activeRoutine = null;
			ShowMessage(TranslateMenu("Cloud load failed: could not read the cloud save data.") + "\n\n" + ex.Message);
			yield break;
		}
		ShowLoading(BuildCloudLoadPercentText(TranslateMenu("Removing current local save"), 40f));
		yield return null;
		try
		{
			RestoreFullCloudArchive(archive);
			RestoreCloudPlayerPrefs(archive.playerPrefs, false);
			WriteLastSuccessfulCloudLoadTime(DateTime.UtcNow);
		}
		catch (Exception ex)
		{
			WriteLastFailedCloudLoadTime(DateTime.UtcNow);
			activeRoutine = null;
			ShowNoButtonMessage(TranslateMenu("Cloud load did not fully complete.") + "\n" + TranslateMenu("Error: ERROR").Replace("ERROR", ex.Message) + "\n\n" + TranslateMenu("Please try to load your cloud save again. You must restart your game now."));
			yield break;
		}
		ShowLoading(BuildCloudLoadPercentText(TranslateMenu("Cloud load complete"), 100f));
		yield return null;
		activeRoutine = null;
		ShowNoButtonMessage(TranslateMenu("Cloud Load Succeeded.") + "\n" + TranslateMenu("Please Restart Your Game."));
	}

	private IEnumerator CloudSaveScanCoroutine()
	{
		ScanReport report = new ScanReport();
		List<SaveCandidate> files = BuildCandidateList(report);
		if (files.Count == 0)
		{
			activeRoutine = null;
			ShowMessage(TranslateMenu("No local save files were found to scan."));
			yield break;
		}
		ShowLoading(BuildProgressText(report, 0, files.Count, null));
		yield return null;
		for (int i = 0; i < files.Count; i++)
		{
			ScanOneFile(files[i], report);
			ShowLoading(BuildProgressText(report, report.scannedFiles, files.Count, files[i]));
			yield return null;
			if (cancelRequested)
			{
				break;
			}
		}
		ApplyMinimumMediaStripping(files, report);
		activeRoutine = null;
		HideAllSplashes();
		ShowMessage(BuildFinalReport(report, files));
	}

	private List<SaveCandidate> BuildCandidateList(ScanReport report)
	{
		List<SaveCandidate> files = new List<SaveCandidate>();
		string root = GetSaveRoot();
		AddIfExists(files, Path.Combine(root, "General", "general_"), ScanStage.Lightweight, SaveKind.GeneralGlobal);
		string[] slots = { "Slot_0", "Slot_1", "Slot_2" };
		for (int i = 0; i < slots.Length; i++)
		{
			string slot = Path.Combine(root, slots[i]);
			AddIfExists(files, Path.Combine(slot, "general"), ScanStage.Lightweight, SaveKind.SlotLight);
			AddIfExists(files, Path.Combine(slot, "perks"), ScanStage.Lightweight, SaveKind.SlotLight);
			AddIfExists(files, Path.Combine(slot, "the_inventory"), ScanStage.LimitedHeavy, SaveKind.ItemBearing);
			AddIfExists(files, Path.Combine(slot, "active_companions"), ScanStage.LimitedHeavy, SaveKind.ItemBearing);
		}
		report.totalFiles = files.Count;
		return files;
	}

	private List<SaveCandidate> BuildFullCandidateList(ScanReport report)
	{
		List<SaveCandidate> files = new List<SaveCandidate>();
		string root = GetSaveRoot();
		string[] folders = GetFullCloudSaveFolderNames();
		for (int i = 0; i < folders.Length; i++)
		{
			AddAllFilesInSaveFolder(files, root, folders[i]);
		}
		SortByStablePath(files);
		report.totalFiles = files.Count;
		return files;
	}

	private void AddAllFilesInSaveFolder(List<SaveCandidate> files, string root, string folderName)
	{
		string folder = Path.Combine(root, folderName);
		if (!Directory.Exists(folder))
		{
			return;
		}
		string[] paths = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
		for (int i = 0; i < paths.Length; i++)
		{
			files.Add(new SaveCandidate
			{
				fullPath = paths[i],
				displayPath = MakeDisplayPath(paths[i]),
				stage = ScanStage.ArbitraryHeavy,
				kind = SaveKind.Unknown
			});
		}
	}

	private void AddIfExists(List<SaveCandidate> files, string path, ScanStage stage, SaveKind kind)
	{
		if (File.Exists(path))
		{
			SaveCandidate candidate = new SaveCandidate
			{
				fullPath = path,
				displayPath = MakeDisplayPath(path),
				stage = stage,
				kind = kind
			};
			candidate.distanceFromOrigin = GetInitialDistance(candidate);
			files.Add(candidate);
		}
	}

	private void ScanOneFile(SaveCandidate file, ScanReport report)
	{
		try
		{
			byte[] bytes = File.ReadAllBytes(file.fullPath);
			file.rawBytes = bytes.Length;
			file.cloudPayloadBytes = bytes.Length;
			if (IsSlotGeneralCloudRelativePath(file.displayPath))
			{
				file.cloudPayloadBytes = BuildSlotGeneralCloudSaveBytes(bytes).Length;
			}
			report.cloudPayloadBytes += file.cloudPayloadBytes;
			report.rawBytes += file.rawBytes;
			if (CanStripInventoryMedia(file))
			{
				file.originalBytes = bytes;
				CollectMediaStripCandidates(file, bytes, report);
			}
		}
		catch (Exception ex)
		{
			report.errorFiles++;
			file.error = ex.Message;
			if (report.errorSamples.Count < 5)
			{
				report.errorSamples.Add(string.Concat(file.displayPath, ": ", ex.GetType().Name, " - ", ex.Message));
			}
		}
		report.scannedFiles++;
	}

	private void ScanOneFullFile(SaveCandidate file, ScanReport report)
	{
		try
		{
			long length = new FileInfo(file.fullPath).Length;
			file.rawBytes = length;
			file.cloudPayloadBytes = length;
			report.cloudPayloadBytes += length;
			report.rawBytes += file.rawBytes;
		}
		catch (Exception ex)
		{
			report.errorFiles++;
			file.error = ex.Message;
			if (report.errorSamples.Count < 5)
			{
				report.errorSamples.Add(string.Concat(file.displayPath, ": ", ex.GetType().Name, " - ", ex.Message));
			}
		}
		report.scannedFiles++;
	}

	private bool CanStripInventoryMedia(SaveCandidate file)
	{
		if (file.kind == SaveKind.RootLight || file.kind == SaveKind.TeleGraphic)
		{
			return false;
		}
		string name = Path.GetFileName(file.fullPath);
		return name == "the_inventory" || name == "active_companions";
	}

	private void CollectMediaStripCandidates(SaveCandidate file, byte[] bytes, ScanReport report)
	{
		SingleFile singleFile = new SingleFile();
		singleFile.LoadFromBytes(bytes);
		foreach (string segmentName in new List<string>(singleFile.file_segments.Keys))
		{
			Dictionary<string, object> values = singleFile.file_segments[segmentName];
			foreach (string prefix in FindEncodedItemPrefixes(values))
			{
				string itemId = GetEncodedItemId(values, prefix);
				string blankItemId = itemId == "Painting" ? "Blank Canvas" : itemId == "Saved Record" ? "Blank Record" : "";
				if (!string.IsNullOrEmpty(blankItemId))
				{
					AddMediaStripCandidate(file, bytes, report, segmentName, prefix, "", itemId, blankItemId);
				}
				CollectNestedMediaStripCandidates(file, bytes, report, segmentName, prefix, values);
			}
		}
	}

	private void CollectNestedMediaStripCandidates(SaveCandidate file, byte[] bytes, ScanReport report, string segmentName, string prefix, Dictionary<string, object> values)
	{
		int count = GetStoredSmallInt(values, prefix + "_n_strings");
		for (int i = 0; i < count; i++)
		{
			string key = GetStoredString(values, prefix + "_string" + i + "_key");
			string nestedPrefix;
			if (!TryGetNestedItemPrefix(key, out nestedPrefix))
			{
				continue;
			}
			string itemId = GetStoredString(values, prefix + "_string" + i + "_value");
			if (itemId == "Painting")
			{
				AddMediaStripCandidate(file, bytes, report, segmentName, prefix, nestedPrefix, itemId, "Blank Canvas");
			}
			else if (itemId == "Saved Record")
			{
				AddMediaStripCandidate(file, bytes, report, segmentName, prefix, nestedPrefix, itemId, "Blank Record");
			}
		}
	}

	private void AddMediaStripCandidate(SaveCandidate file, byte[] bytes, ScanReport report, string segmentName, string prefix, string nestedPrefix, string itemId, string blankItemId)
	{
		MediaStripCandidate candidate = new MediaStripCandidate
		{
			file = file,
			segmentName = segmentName,
			prefix = prefix,
			nestedPrefix = nestedPrefix,
			itemId = itemId,
			blankItemId = blankItemId
		};
		candidate.savedBytes = CalculateSingleMediaStripSavings(bytes, candidate);
		if (candidate.savedBytes >= 1L)
		{
			report.mediaStripCandidates.Add(candidate);
		}
	}

	private long CalculateSingleMediaStripSavings(byte[] bytes, MediaStripCandidate candidate)
	{
		SingleFile singleFile = new SingleFile();
		singleFile.LoadFromBytes(bytes);
		StripMediaCandidateForCloud(singleFile, candidate);
		return bytes.Length - singleFile.ToByteArray().Length;
	}

	private void ApplyMinimumMediaStripping(List<SaveCandidate> files, ScanReport report)
	{
		if (report == null || report.cloudPayloadBytes <= googlePlaySavedGameLimitBytes)
		{
			return;
		}
		if (report.mediaStripCandidates == null || report.mediaStripCandidates.Count == 0)
		{
			return;
		}
		report.mediaStripCandidates.Sort(CompareMediaStripSavings);
		foreach (MediaStripCandidate candidate in report.mediaStripCandidates)
		{
			candidate.selected = true;
			RecalculatePreparedPackageSize(files, report);
			if (report.cloudPayloadBytes <= googlePlaySavedGameLimitBytes)
			{
				break;
			}
		}
	}

	private static int CompareMediaStripSavings(MediaStripCandidate a, MediaStripCandidate b)
	{
		int result = b.savedBytes.CompareTo(a.savedBytes);
		if (result != 0)
		{
			return result;
		}
		result = string.Compare(a.file.displayPath, b.file.displayPath, StringComparison.Ordinal);
		if (result != 0)
		{
			return result;
		}
		result = string.Compare(a.segmentName, b.segmentName, StringComparison.Ordinal);
		if (result != 0)
		{
			return result;
		}
		return string.Compare(a.prefix, b.prefix, StringComparison.Ordinal);
	}

	private void RecalculatePreparedPackageSize(List<SaveCandidate> files, ScanReport report)
	{
		report.cloudPayloadBytes = 0L;
		report.strippedPaintingItems = 0;
		report.strippedRecordItems = 0;
		foreach (SaveCandidate file in files)
		{
			List<MediaStripCandidate> selected = GetSelectedMediaStripCandidates(report, file);
			if (selected.Count == 0)
			{
				file.cloudPayloadBytes = file.rawBytes;
				if (IsSlotGeneralCloudRelativePath(file.displayPath))
				{
					file.cloudPayloadBytes = BuildSlotGeneralCloudSaveBytes(File.ReadAllBytes(file.fullPath)).Length;
				}
			}
			else
			{
				SingleFile singleFile = new SingleFile();
				singleFile.LoadFromBytes(file.originalBytes);
				foreach (MediaStripCandidate candidate in selected)
				{
					StripMediaCandidateForCloud(singleFile, candidate);
					if (candidate.itemId == "Painting")
					{
						report.strippedPaintingItems++;
					}
					else if (candidate.itemId == "Saved Record")
					{
						report.strippedRecordItems++;
					}
				}
				byte[] bytes = singleFile.ToByteArray();
				file.cloudPayloadBytes = bytes.Length;
				if (IsSlotGeneralCloudRelativePath(file.displayPath))
				{
					file.cloudPayloadBytes = BuildSlotGeneralCloudSaveBytes(bytes).Length;
				}
			}
			report.cloudPayloadBytes += file.cloudPayloadBytes;
		}
	}

	private List<MediaStripCandidate> GetSelectedMediaStripCandidates(ScanReport report, SaveCandidate file)
	{
		List<MediaStripCandidate> selected = new List<MediaStripCandidate>();
		foreach (MediaStripCandidate candidate in report.mediaStripCandidates)
		{
			if (candidate.selected && candidate.file == file)
			{
				selected.Add(candidate);
			}
		}
		return selected;
	}

	private void ScanInventoryBearingFile(SaveCandidate file, byte[] bytes)
	{
		SingleFile singleFile = new SingleFile();
		singleFile.LoadFromBytes(bytes);
		bool painting = false;
		bool inventory = false;
		bool nonNatural = false;
		foreach (KeyValuePair<string, Dictionary<string, object>> segment in singleFile.file_segments)
		{
			foreach (KeyValuePair<string, object> pair in segment.Value)
			{
				painting |= IsPaintingByteStorageKey(pair.Key);
				if ((pair.Key.EndsWith("_string0_key", StringComparison.Ordinal) || pair.Key.Contains("_string")) && pair.Value as string == "item_id")
				{
					inventory = true;
				}
			}
			if (file.kind == SaveKind.ClumpedChunks)
			{
				nonNatural |= SegmentHasNonNaturalChunkItem(singleFile, segment.Key);
			}
		}
		file.hasPaintingData = painting;
		file.generatedOnlyChunkFile = file.kind == SaveKind.ClumpedChunks && !nonNatural;
		if (painting)
		{
			file.preparedBytesNoPaintingData = BuildSingleFileCloudTextBytes(singleFile, true).Length;
		}
		if (inventory)
		{
			file.containsInventoryItems = true;
		}
	}

	private void ReadChunkMetadata(SaveCandidate file, ScanReport report)
	{
		try
		{
			SingleFile singleFile = new SingleFile();
			singleFile.LoadFromBytes(File.ReadAllBytes(file.fullPath));
			foreach (string segment in singleFile.file_segments.Keys)
			{
				string zone;
				int x;
				int z;
				if (!TryParseChunkSegment(segment, out zone, out x, out z))
				{
					continue;
				}
				float distance = Distance(x, z);
				if (distance < file.distanceFromOrigin)
				{
					file.distanceFromOrigin = distance;
				}
				ReadChunkItemIds(singleFile, segment, distance);
			}
		}
		catch (Exception ex)
		{
			Debug.Log("Cloud save scan chunk metadata error: " + ex);
		}
	}

	private bool SegmentHasNonNaturalChunkItem(SingleFile file, string segment)
	{
		for (int x = 0; x < 10; x++)
		{
			for (int z = 0; z < 10; z++)
			{
				int count = file.GetShortValue(x + "," + z + "_numObjects", segment);
				for (int i = 0; i < count; i++)
				{
					InventoryItem item = InventoryItem.LoadFromFile(x + "," + z + "," + i, file, segment);
					if (item.item_name != "" && item.GetString("tag") != "natural")
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private void ReadChunkItemIds(SingleFile file, string segment, float distance)
	{
		for (int x = 0; x < 10; x++)
		{
			for (int z = 0; z < 10; z++)
			{
				int count = file.GetShortValue(x + "," + z + "_numObjects", segment);
				for (int i = 0; i < count; i++)
				{
					InventoryItem item = InventoryItem.LoadFromFile(x + "," + z + "," + i, file, segment);
					long basketId = item.GetLong("basket_id");
					if (basketId != 0)
					{
						SetNearestDistance(basketDistances, (int)basketId, distance);
					}
					long shackId = item.GetLong("shack_id");
					if (shackId != 0)
					{
						SetNearestDistance(shackDistances, (int)shackId, distance);
					}
				}
			}
		}
	}

	private void SetNearestDistance(Dictionary<int, float> lookup, int id, float distance)
	{
		if (!lookup.ContainsKey(id) || distance < lookup[id])
		{
			lookup[id] = distance;
		}
	}

	private SingleFile CloneWithoutPaintingBytes(SingleFile original)
	{
		SingleFile clone = new SingleFile();
		foreach (KeyValuePair<string, Dictionary<string, object>> segment in original.file_segments)
		{
			foreach (KeyValuePair<string, object> pair in segment.Value)
			{
				if (IsPaintingByteStorageKey(pair.Key))
				{
					continue;
				}
				if (pair.Value is short)
				{
					clone.SetShort(pair.Key, (short)pair.Value, segment.Key);
				}
				else if (pair.Value is int)
				{
					clone.SetLong(pair.Key, (int)pair.Value, segment.Key);
				}
				else if (pair.Value is string)
				{
					clone.SetString(pair.Key, (string)pair.Value, segment.Key);
				}
			}
		}
		clone.edited_since_load = false;
		return clone;
	}

	private byte[] BuildCloudPayloadBytes(SaveCandidate file, byte[] diskBytes, bool stripItemMedia, ScanReport report = null)
	{
		if (!stripItemMedia)
		{
			return diskBytes;
		}
		if (file != null && (file.kind == SaveKind.RootLight || file.kind == SaveKind.TeleGraphic))
		{
			return diskBytes;
		}
		SingleFile singleFile = new SingleFile();
		singleFile.LoadFromBytes(diskBytes);
		StripInventoryItemMediaForCloud(singleFile, report);
		return singleFile.ToByteArray();
	}

	private bool IsSingleFileKind(SaveKind kind)
	{
		return kind != SaveKind.TeleGraphic && kind != SaveKind.RootLight;
	}

	private byte[] BuildSingleFileCloudTextBytes(SingleFile file, bool stripPaintingBytes)
	{
		return Encoding.UTF8.GetBytes(BuildSingleFileCloudText(file, stripPaintingBytes, null));
	}

	private string BuildSingleFileCloudText(SingleFile file, bool stripItemMedia, ScanReport report)
	{
		if (stripItemMedia)
		{
			StripInventoryItemMediaForCloud(file, report);
		}
		StringBuilder builder = new StringBuilder();
		List<string> segments = new List<string>(file.file_segments.Keys);
		segments.Sort(StringComparer.Ordinal);
		foreach (string segment in segments)
		{
			builder.Append("segment\t").Append(EscapeCloudText(segment)).Append('\n');
			Dictionary<string, object> values = file.file_segments[segment];
			List<string> keys = new List<string>(values.Keys);
			keys.Sort(StringComparer.Ordinal);
			foreach (string key in keys)
			{
				object value = values[key];
				if (value == null)
				{
					continue;
				}
				if (value is short)
				{
					builder.Append("s\t").Append(EscapeCloudText(key)).Append('\t').Append(((short)value).ToString(CultureInfo.InvariantCulture)).Append('\n');
				}
				else if (value is int)
				{
					builder.Append("i\t").Append(EscapeCloudText(key)).Append('\t').Append(((int)value).ToString(CultureInfo.InvariantCulture)).Append('\n');
				}
				else
				{
					builder.Append("t\t").Append(EscapeCloudText(key)).Append('\t').Append(EscapeCloudText(value as string)).Append('\n');
				}
			}
		}
		return builder.ToString();
	}

	private void StripInventoryItemMediaForCloud(SingleFile file, ScanReport report)
	{
		foreach (string segment in new List<string>(file.file_segments.Keys))
		{
			Dictionary<string, object> values = file.file_segments[segment];
			foreach (string prefix in FindEncodedItemPrefixes(values))
			{
				string itemId = GetEncodedItemId(values, prefix);
				if (itemId == "Painting")
				{
					StripSingleInventoryItemMediaForCloud(file, segment, prefix, "Blank Canvas");
					if (report != null)
					{
						report.strippedPaintingItems++;
					}
				}
				else if (itemId == "Saved Record")
				{
					StripSingleInventoryItemMediaForCloud(file, segment, prefix, "Blank Record");
					if (report != null)
					{
						report.strippedRecordItems++;
					}
				}
			}
		}
	}

	private void StripSingleInventoryItemMediaForCloud(SingleFile file, string segmentName, string prefix, string blankItemId)
	{
		Dictionary<string, object> values;
		if (file.file_segments.TryGetValue(segmentName, out values))
		{
			ReplaceEncodedItemWithBlank(values, prefix, blankItemId);
		}
	}

	private void StripMediaCandidateForCloud(SingleFile file, MediaStripCandidate candidate)
	{
		if (string.IsNullOrEmpty(candidate.nestedPrefix))
		{
			StripSingleInventoryItemMediaForCloud(file, candidate.segmentName, candidate.prefix, candidate.blankItemId);
		}
		else
		{
			StripNestedInventoryItemMediaForCloud(file, candidate.segmentName, candidate.prefix, candidate.nestedPrefix, candidate.blankItemId);
		}
	}

	private void StripNestedInventoryItemMediaForCloud(SingleFile file, string segmentName, string prefix, string nestedPrefix, string blankItemId)
	{
		Dictionary<string, object> values;
		if (file.file_segments.TryGetValue(segmentName, out values))
		{
			RebuildNestedEncodedShorts(values, prefix, nestedPrefix);
			RebuildNestedEncodedStrings(values, prefix, nestedPrefix, blankItemId);
			RebuildNestedEncodedLongs(values, prefix, nestedPrefix);
		}
	}

	private void RebuildNestedEncodedShorts(Dictionary<string, object> values, string prefix, string nestedPrefix)
	{
		int count = GetStoredSmallInt(values, prefix + "_n_shorts");
		List<KeyValuePair<string, short>> kept = new List<KeyValuePair<string, short>>();
		for (int i = 0; i < count; i++)
		{
			string keyKey = prefix + "_short" + i + "_key";
			string valueKey = prefix + "_short" + i + "_value";
			string key = GetStoredString(values, keyKey);
			short value = GetStoredShort(values, valueKey);
			if (!key.StartsWith(nestedPrefix, StringComparison.Ordinal))
			{
				kept.Add(new KeyValuePair<string, short>(key, value));
			}
			values.Remove(keyKey);
			values.Remove(valueKey);
		}
		values[prefix + "_n_shorts"] = (short)kept.Count;
		for (int i = 0; i < kept.Count; i++)
		{
			values[prefix + "_short" + i + "_key"] = kept[i].Key;
			values[prefix + "_short" + i + "_value"] = kept[i].Value;
		}
	}

	private void RebuildNestedEncodedStrings(Dictionary<string, object> values, string prefix, string nestedPrefix, string blankItemId)
	{
		int count = GetStoredSmallInt(values, prefix + "_n_strings");
		List<KeyValuePair<string, string>> kept = new List<KeyValuePair<string, string>>();
		for (int i = 0; i < count; i++)
		{
			string keyKey = prefix + "_string" + i + "_key";
			string valueKey = prefix + "_string" + i + "_value";
			string key = GetStoredString(values, keyKey);
			string value = GetStoredString(values, valueKey);
			if (!key.StartsWith(nestedPrefix, StringComparison.Ordinal))
			{
				kept.Add(new KeyValuePair<string, string>(key, value));
			}
			values.Remove(keyKey);
			values.Remove(valueKey);
		}
		kept.Add(new KeyValuePair<string, string>(nestedPrefix + "item_id", blankItemId));
		values[prefix + "_n_strings"] = (short)kept.Count;
		for (int i = 0; i < kept.Count; i++)
		{
			values[prefix + "_string" + i + "_key"] = kept[i].Key;
			values[prefix + "_string" + i + "_value"] = kept[i].Value;
		}
	}

	private void RebuildNestedEncodedLongs(Dictionary<string, object> values, string prefix, string nestedPrefix)
	{
		int count = GetStoredSmallInt(values, prefix + "_n_longs");
		List<KeyValuePair<string, int>> kept = new List<KeyValuePair<string, int>>();
		for (int i = 0; i < count; i++)
		{
			string keyKey = prefix + "_long" + i + "_key";
			string valueKey = prefix + "_long" + i + "_value";
			string key = GetStoredString(values, keyKey);
			int value = GetStoredInt(values, valueKey);
			if (!key.StartsWith(nestedPrefix, StringComparison.Ordinal))
			{
				kept.Add(new KeyValuePair<string, int>(key, value));
			}
			values.Remove(keyKey);
			values.Remove(valueKey);
		}
		values[prefix + "_n_longs"] = (short)kept.Count;
		for (int i = 0; i < kept.Count; i++)
		{
			values[prefix + "_long" + i + "_key"] = kept[i].Key;
			values[prefix + "_long" + i + "_value"] = kept[i].Value;
		}
	}

	private List<string> FindEncodedItemPrefixes(Dictionary<string, object> values)
	{
		List<string> prefixes = new List<string>();
		foreach (string key in values.Keys)
		{
			if (key.EndsWith("_n_strings", StringComparison.Ordinal))
			{
				string prefix = key.Substring(0, key.Length - "_n_strings".Length);
				if (!string.IsNullOrEmpty(GetEncodedItemId(values, prefix)))
				{
					prefixes.Add(prefix);
				}
			}
		}
		prefixes.Sort(StringComparer.Ordinal);
		return prefixes;
	}

	private string GetEncodedItemId(Dictionary<string, object> values, string prefix)
	{
		int count = GetStoredSmallInt(values, prefix + "_n_strings");
		for (int i = 0; i < count; i++)
		{
			object key;
			object value;
			if (values.TryGetValue(prefix + "_string" + i + "_key", out key) && values.TryGetValue(prefix + "_string" + i + "_value", out value) && key as string == "item_id")
			{
				return value as string ?? "";
			}
		}
		return "";
	}

	private int GetStoredSmallInt(Dictionary<string, object> values, string key)
	{
		object value;
		if (!values.TryGetValue(key, out value) || value == null)
		{
			return 0;
		}
		if (value is short)
		{
			return (short)value;
		}
		if (value is int)
		{
			return (int)value;
		}
		return 0;
	}

	private short GetStoredShort(Dictionary<string, object> values, string key)
	{
		object value;
		if (!values.TryGetValue(key, out value) || value == null)
		{
			return 0;
		}
		if (value is short)
		{
			return (short)value;
		}
		if (value is int)
		{
			return (short)(int)value;
		}
		return 0;
	}

	private int GetStoredInt(Dictionary<string, object> values, string key)
	{
		object value;
		if (!values.TryGetValue(key, out value) || value == null)
		{
			return 0;
		}
		if (value is int)
		{
			return (int)value;
		}
		if (value is short)
		{
			return (short)value;
		}
		return 0;
	}

	private string GetStoredString(Dictionary<string, object> values, string key)
	{
		object value;
		if (!values.TryGetValue(key, out value))
		{
			return "";
		}
		return value as string ?? "";
	}

	private bool TryGetNestedItemPrefix(string key, out string nestedPrefix)
	{
		nestedPrefix = "";
		if (string.IsNullOrEmpty(key) || !key.StartsWith("item(", StringComparison.Ordinal))
		{
			return false;
		}
		int close = key.IndexOf(')');
		if (close < 0 || key.Substring(close + 1) != "item_id")
		{
			return false;
		}
		nestedPrefix = key.Substring(0, close + 1);
		return true;
	}

	private void ReplaceEncodedItemWithBlank(Dictionary<string, object> values, string prefix, string blankItemId)
	{
		List<string> remove = new List<string>();
		foreach (string key in values.Keys)
		{
			if (key == prefix + "_n_shorts" || key == prefix + "_n_strings" || key == prefix + "_n_longs" || key.StartsWith(prefix + "_short", StringComparison.Ordinal) || key.StartsWith(prefix + "_string", StringComparison.Ordinal) || key.StartsWith(prefix + "_long", StringComparison.Ordinal))
			{
				remove.Add(key);
			}
		}
		foreach (string key in remove)
		{
			values.Remove(key);
		}
		values[prefix + "_n_shorts"] = (short)0;
		values[prefix + "_n_strings"] = (short)1;
		values[prefix + "_string0_key"] = "item_id";
		values[prefix + "_string0_value"] = blankItemId;
		values[prefix + "_n_longs"] = (short)0;
	}

	private string EscapeCloudText(string value)
	{
		if (value == null)
		{
			return "";
		}
		return value.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");
	}

	private bool IsPaintingByteStorageKey(string key)
	{
		return key != null && (key.Contains("n_bytes_frame_") || key.Contains("b1-") || key.Contains("b2-"));
	}

	private void ApplyWorldDistance(SaveCandidate file)
	{
		string name = Path.GetFileName(file.fullPath);
		int id;
		if (file.kind == SaveKind.ClumpedBaskets && TryParseClumpedId(name, "ClumpedBaskets(", out id))
		{
			int start = id * 50;
			float nearest = float.MaxValue;
			foreach (KeyValuePair<int, float> pair in basketDistances)
			{
				if (pair.Key >= start && pair.Key <= start + 49)
				{
					nearest = Mathf.Min(nearest, pair.Value);
				}
			}
			file.distanceFromOrigin = nearest;
			file.isOrphanedWorldData = nearest == float.MaxValue;
		}
		else if (file.kind == SaveKind.ClumpedZoneDatas && TryParseClumpedId(name, "ClumpedZoneDatas(", out id))
		{
			int start = id * 50;
			float nearest = float.MaxValue;
			foreach (KeyValuePair<int, float> pair in shackDistances)
			{
				if (pair.Key >= start && pair.Key <= start + 49)
				{
					nearest = Mathf.Min(nearest, pair.Value);
				}
			}
			file.distanceFromOrigin = nearest;
			file.isOrphanedWorldData = nearest == float.MaxValue;
		}
		else if (file.kind == SaveKind.CaveData)
		{
			if (TryParseShackIdFromCaveData(name, out id) && shackDistances.ContainsKey(id))
			{
				file.distanceFromOrigin = shackDistances[id];
				return;
			}
			file.isOrphanedWorldData = true;
		}
	}

	private float GetInitialDistance(SaveCandidate file)
	{
		string name = Path.GetFileName(file.fullPath);
		int x;
		int z;
		if (file.kind == SaveKind.ClumpedChunks && TryParseClumpedChunkFile(name, out x, out z))
		{
			return Distance(x * 6, z * 6);
		}
		if ((file.kind == SaveKind.BiomeMap || file.kind == SaveKind.BanditCampMap) && TryParseMapCoordinates(name, out x, out z))
		{
			return Distance(x * 36, z * 36);
		}
		return 0f;
	}

	private string BuildProgressText(ScanReport report, int scanned, int total, SaveCandidate current)
	{
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(TranslateMenu("Preparing cloud save package..."));
		builder.AppendLine();
		builder.AppendLine(TranslateMenu("Files scanned: SCANNED / TOTAL").Replace("SCANNED", scanned.ToString(CultureInfo.InvariantCulture)).Replace("TOTAL", total.ToString(CultureInfo.InvariantCulture)));
		builder.AppendLine(TranslateMenu("Raw source data read: SIZE").Replace("SIZE", FormatBytes(report.rawBytes)));
		builder.AppendLine(TranslateMenu("Prepared binary package so far: SIZE").Replace("SIZE", FormatBytes(report.cloudPayloadBytes)));
		builder.AppendLine(TranslateMenu("Google Play target: SIZE").Replace("SIZE", FormatBytes(googlePlaySavedGameLimitBytes)));
		builder.AppendLine();
		builder.AppendLine(TranslateMenu("Painting items converted to Blank Canvas: COUNT").Replace("COUNT", report.strippedPaintingItems.ToString(CultureInfo.InvariantCulture)));
		builder.AppendLine(TranslateMenu("Saved Record items converted to Blank Record: COUNT").Replace("COUNT", report.strippedRecordItems.ToString(CultureInfo.InvariantCulture)));
		if (current != null)
		{
			builder.AppendLine();
			builder.AppendLine(TranslateMenu("Current:"));
			builder.AppendLine(current.displayPath);
		}
		return builder.ToString();
	}

	private string BuildFinalReport(ScanReport report, List<SaveCandidate> files)
	{
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(TranslateMenu("SCANNED/TOTAL files included (SIZE)").Replace("SCANNED", report.scannedFiles.ToString(CultureInfo.InvariantCulture)).Replace("TOTAL", report.totalFiles.ToString(CultureInfo.InvariantCulture)).Replace("SIZE", FormatBytes(report.cloudPayloadBytes)));
		builder.AppendLine(TranslateMenu("Fits in cloud save storage (SIZE): ANSWER").Replace("SIZE", FormatBytes(googlePlaySavedGameLimitBytes)).Replace("ANSWER", TranslateMenu(report.cloudPayloadBytes > googlePlaySavedGameLimitBytes ? "NO" : "YES")));
		if (report.errorFiles > 0)
		{
			builder.AppendLine();
			builder.AppendLine(TranslateMenu("Files with scan errors: COUNT").Replace("COUNT", report.errorFiles.ToString(CultureInfo.InvariantCulture)));
			foreach (string sample in report.errorSamples)
			{
				builder.AppendLine(" - " + sample);
			}
		}
		builder.AppendLine(TranslateMenu("Saved data: player levels, player perks, player inventory, following companions"));
		builder.AppendLine(TranslateMenu("Not saved: world chunks, baskets, teleporters, quest data, etc."));
		return builder.ToString();
	}

	private string BuildScanErrorMessage(ScanReport report)
	{
		StringBuilder builder = new StringBuilder();
		builder.AppendLine(TranslateMenu("Cloud save failed while reading local save files."));
		builder.AppendLine();
		builder.AppendLine(TranslateMenu("Files with scan errors: COUNT").Replace("COUNT", report.errorFiles.ToString(CultureInfo.InvariantCulture)));
		foreach (string sample in report.errorSamples)
		{
			builder.AppendLine(" - " + sample);
		}
		return builder.ToString();
	}

	private List<CloudPlayerPrefEntry> ReadPlayerPrefsForCloudSave(bool includeBlacklisted = false)
	{
		List<CloudPlayerPrefEntry> entries = new List<CloudPlayerPrefEntry>();
		try
		{
			string directory = GetAndroidSharedPrefsDirectory();
			if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
			{
				List<string> candidates = new List<string>(Directory.GetFiles(directory, "*playerprefs*.xml"));
				string packageName = GetAndroidPackageName();
				AddPlayerPrefsCandidatePath(candidates, directory, packageName + ".v2.playerprefs.xml");
				AddPlayerPrefsCandidatePath(candidates, directory, packageName + ".playerprefs.xml");
				entries = ReadMergedAndroidPlayerPrefsEntries(candidates, packageName, false);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError(ex.ToString());
		}
		NormalizeCloudPlayerPrefKeys(entries);
		if (!includeBlacklisted)
		{
			RemoveBlacklistedCloudPlayerPrefs(entries);
		}
		entries.Sort(ComparePlayerPrefEntries);
		return entries;
	}

	private void RemoveBlacklistedCloudPlayerPrefs(List<CloudPlayerPrefEntry> entries)
	{
		for (int i = entries.Count - 1; i >= 0; i--)
		{
			if (entries[i] == null || IsCloudPlayerPrefBlacklistedKey(entries[i].k))
			{
				entries.RemoveAt(i);
			}
		}
	}

	private List<CloudPlayerPrefEntry> GetBlacklistedCloudPlayerPrefs(List<CloudPlayerPrefEntry> entries)
	{
		List<CloudPlayerPrefEntry> blacklisted = new List<CloudPlayerPrefEntry>();
		foreach (CloudPlayerPrefEntry entry in entries)
		{
			if (entry != null && IsCloudPlayerPrefBlacklistedKey(entry.k))
			{
				blacklisted.Add(entry);
			}
		}
		return blacklisted;
	}

	private bool IsCloudPlayerPrefBlacklistedKey(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return false;
		}
		switch (key)
		{
		case "age_gate":
		case "age_gate_min_age":
		case "country_code":
		case "region":
		case "age_signal_decision":
		case "age_signal_source":
		case "age_signal_status":
		case "age_signal_range_source":
		case "age_signal_lower":
		case "age_signal_upper":
		case "age_signal_significant_change_status":
		case "age_signal_significant_change_approval_date":
		case "age_signal_install_id":
			return true;
		}
		return false;
	}

	private static int ComparePlayerPrefEntries(CloudPlayerPrefEntry left, CloudPlayerPrefEntry right)
	{
		return string.Compare(left?.k ?? "", right?.k ?? "", StringComparison.Ordinal);
	}

	private static void AddPlayerPrefsCandidatePath(List<string> candidateFiles, string sharedPrefsDirectory, string fileName)
	{
		if (string.IsNullOrEmpty(fileName))
		{
			return;
		}
		string path = Path.Combine(sharedPrefsDirectory, fileName);
		if (File.Exists(path) && !candidateFiles.Contains(path))
		{
			candidateFiles.Add(path);
		}
	}

	private static string GetAndroidSharedPrefsDirectory()
	{
		try
		{
			using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
			using (AndroidJavaObject applicationInfo = activity.Call<AndroidJavaObject>("getApplicationInfo"))
			{
				string dataDir = applicationInfo.Get<string>("dataDir");
				return string.IsNullOrEmpty(dataDir) ? "" : Path.Combine(dataDir, "shared_prefs");
			}
		}
		catch (Exception ex)
		{
			Debug.LogError(ex.ToString());
		}
		return "";
	}

	private static string GetAndroidPackageName()
	{
		try
		{
			using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
			{
				return activity.Call<string>("getPackageName");
			}
		}
		catch (Exception ex)
		{
			Debug.LogError(ex.ToString());
		}
		return "";
	}

	private static List<CloudPlayerPrefEntry> TryParseAndroidPlayerPrefsXml(string xmlPath)
	{
		List<CloudPlayerPrefEntry> entries = new List<CloudPlayerPrefEntry>();
		try
		{
			XDocument document = XDocument.Load(xmlPath);
			if (document.Root == null)
			{
				return entries;
			}
			foreach (XElement element in document.Root.Elements())
			{
				XAttribute name = element.Attribute("name");
				if (name == null || string.IsNullOrEmpty(name.Value))
				{
					continue;
				}
				CloudPlayerPrefEntry entry = new CloudPlayerPrefEntry();
				entry.raw_k = name.Value;
				entry.k = DecodePercentEncodedCloudPrefKey(name.Value);
				entry.t = element.Name.LocalName;
				XAttribute value = element.Attribute("value");
				entry.v = value != null ? value.Value : element.Value ?? "";
				entry.raw_v = entry.v;
				if (string.Equals(entry.t, "string", StringComparison.OrdinalIgnoreCase))
				{
					entry.v = DecodePercentEncodedCloudPrefValue(entry.v);
				}
				entries.Add(entry);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError(ex.ToString());
		}
		return entries;
	}

	private static List<CloudPlayerPrefEntry> ReadMergedAndroidPlayerPrefsEntries(List<string> candidateFiles, string packageName, bool mergeByRawKey)
	{
		List<string> preferred = new List<string>();
		foreach (string path in candidateFiles)
		{
			if (string.IsNullOrEmpty(path))
			{
				continue;
			}
			string name = Path.GetFileName(path);
			if (string.Equals(name, packageName + ".v2.playerprefs.xml", StringComparison.Ordinal) || string.Equals(name, packageName + ".playerprefs.xml", StringComparison.Ordinal))
			{
				preferred.Add(path);
			}
		}
		return MergeAndroidPlayerPrefsEntries(preferred.Count > 0 ? preferred : candidateFiles, mergeByRawKey);
	}

	private static List<CloudPlayerPrefEntry> MergeAndroidPlayerPrefsEntries(List<string> candidateFiles, bool mergeByRawKey)
	{
		if (candidateFiles == null || candidateFiles.Count == 0)
		{
			return new List<CloudPlayerPrefEntry>();
		}
		List<string> sorted = new List<string>(candidateFiles);
		sorted.Sort(delegate(string left, string right)
		{
			DateTime leftTime = File.Exists(left) ? File.GetLastWriteTimeUtc(left) : DateTime.MinValue;
			DateTime rightTime = File.Exists(right) ? File.GetLastWriteTimeUtc(right) : DateTime.MinValue;
			return rightTime.CompareTo(leftTime);
		});
		Dictionary<string, CloudPlayerPrefEntry> merged = new Dictionary<string, CloudPlayerPrefEntry>();
		foreach (string path in sorted)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				continue;
			}
			foreach (CloudPlayerPrefEntry entry in TryParseAndroidPlayerPrefsXml(path))
			{
				if (entry == null)
				{
					continue;
				}
				string key = mergeByRawKey && !string.IsNullOrEmpty(entry.raw_k) ? entry.raw_k : entry.k;
				if (!string.IsNullOrEmpty(key) && !merged.ContainsKey(key))
				{
					merged[key] = entry;
				}
			}
		}
		return new List<CloudPlayerPrefEntry>(merged.Values);
	}

	private static void EnsureRawCloudPlayerPrefFields(List<CloudPlayerPrefEntry> entries)
	{
		foreach (CloudPlayerPrefEntry entry in entries)
		{
			if (entry == null)
			{
				continue;
			}
			if (string.IsNullOrEmpty(entry.raw_k))
			{
				entry.raw_k = entry.k;
			}
			if (entry.raw_v == null)
			{
				entry.raw_v = entry.v;
			}
		}
	}

	private static void NormalizeCloudPlayerPrefKeys(List<CloudPlayerPrefEntry> entries)
	{
		EnsureRawCloudPlayerPrefFields(entries);
		foreach (CloudPlayerPrefEntry entry in entries)
		{
			if (entry != null && !string.IsNullOrEmpty(entry.k))
			{
				entry.k = DecodePercentEncodedCloudPrefKey(entry.k);
			}
		}
	}

	private static string DecodePercentEncodedCloudPrefKey(string key)
	{
		return DecodePercentEncodedCloudPrefText(key, "key", cloudPrefKeyPercentDecodeMaxPasses);
	}

	private static string DecodePercentEncodedCloudPrefValue(string value)
	{
		return DecodePercentEncodedCloudPrefText(value, "value", cloudPrefValuePercentDecodeMaxPasses);
	}

	private static string DecodePercentEncodedCloudPrefText(string value, string valueKind, int maxDecodePasses)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		try
		{
			while (maxDecodePasses > 0 && LooksPercentEncoded(value))
			{
				string decoded = Uri.UnescapeDataString(value);
				if (decoded == value)
				{
					return value;
				}
				value = decoded;
				maxDecodePasses--;
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("Failed to decode percent-encoded cloud pref " + valueKind + ": " + ex);
		}
		return value;
	}

	private static bool LooksPercentEncoded(string value)
	{
		if (value.Length <= 2)
		{
			return false;
		}
		for (int i = 0; i < value.Length - 2; i++)
		{
			if (value[i] == '%' && IsHexChar(value[i + 1]) && IsHexChar(value[i + 2]))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsHexChar(char c)
	{
		return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
	}

	private byte[] BuildCloudArchive(List<SaveCandidate> files, ScanReport report, DateTime savedAtUtc)
	{
		return BuildCloudArchive(files, report, savedAtUtc, CloudArchiveKind.Lite);
	}

	private byte[] BuildCloudArchive(List<SaveCandidate> files, ScanReport report, DateTime savedAtUtc, CloudArchiveKind archiveKind)
	{
		SortByStablePath(files);
		List<CloudPlayerPrefEntry> prefs = ReadPlayerPrefsForCloudSave(archiveKind == CloudArchiveKind.Full);
		report.playerPrefsSaved = prefs.Count;
		using (MemoryStream stream = new MemoryStream())
		using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
		{
			writer.Write(GetCloudPayloadMagic(archiveKind));
			writer.Write(cloudPayloadVersion);
			writer.Write(savedAtUtc.ToString("o", CultureInfo.InvariantCulture));
			writer.Write(files.Count);
			foreach (SaveCandidate file in files)
			{
				byte[] bytes = BuildPreparedFileBytes(file, report, archiveKind);
				writer.Write(file.displayPath.Replace('\\', '/'));
				writer.Write(bytes.Length);
				writer.Write(bytes);
			}
			writer.Write(prefs.Count);
			foreach (CloudPlayerPrefEntry pref in prefs)
			{
				writer.Write(pref.k ?? "");
				writer.Write(pref.t ?? "");
				writer.Write(pref.v ?? "");
			}
			return stream.ToArray();
		}
	}

	private byte[] BuildPreparedFileBytes(SaveCandidate file, ScanReport report)
	{
		return BuildPreparedFileBytes(file, report, CloudArchiveKind.Lite);
	}

	private byte[] BuildPreparedFileBytes(SaveCandidate file, ScanReport report, CloudArchiveKind archiveKind)
	{
		if (archiveKind == CloudArchiveKind.Full)
		{
			return File.ReadAllBytes(file.fullPath);
		}
		List<MediaStripCandidate> selected = GetSelectedMediaStripCandidates(report, file);
		byte[] bytes;
		if (selected.Count != 0 && file.originalBytes != null)
		{
			SingleFile singleFile = new SingleFile();
			singleFile.LoadFromBytes(file.originalBytes);
			foreach (MediaStripCandidate candidate in selected)
			{
				StripMediaCandidateForCloud(singleFile, candidate);
			}
			bytes = singleFile.ToByteArray();
		}
		else
		{
			bytes = File.ReadAllBytes(file.fullPath);
		}
		if (IsSlotGeneralCloudRelativePath(file.displayPath))
		{
			bytes = BuildSlotGeneralCloudSaveBytes(bytes);
		}
		return bytes;
	}

	private byte[] BuildSlotGeneralCloudSaveBytes(byte[] bytes)
	{
		SingleFile singleFile = new SingleFile();
		singleFile.LoadFromBytes(bytes);
		RemoveCloudSlotGeneralBlacklistedValues(singleFile);
		return singleFile.ToByteArray();
	}

	private byte[] BuildSlotGeneralCloudRestoreBytes(byte[] cloudBytes, byte[] localBytes)
	{
		SingleFile cloud = new SingleFile();
		cloud.LoadFromBytes(cloudBytes);
		RemoveCloudSlotGeneralBlacklistedValues(cloud);
		if (localBytes != null && localBytes.Length != 0)
		{
			SingleFile local = new SingleFile();
			local.LoadFromBytes(localBytes);
			CopyCloudSlotGeneralBlacklistedValues(local, cloud);
		}
		return cloud.ToByteArray();
	}

	private void RemoveCloudSlotGeneralBlacklistedValues(SingleFile file)
	{
		foreach (KeyValuePair<string, Dictionary<string, object>> segment in file.file_segments)
		{
			if (segment.Value == null)
			{
				continue;
			}
			List<string> remove = new List<string>();
			foreach (string key in segment.Value.Keys)
			{
				if (IsCloudSlotGeneralBlacklistedKey(key))
				{
					remove.Add(key);
				}
			}
			foreach (string key in remove)
			{
				segment.Value.Remove(key);
			}
		}
	}

	private void CopyCloudSlotGeneralBlacklistedValues(SingleFile source, SingleFile destination)
	{
		foreach (KeyValuePair<string, Dictionary<string, object>> segment in source.file_segments)
		{
			if (segment.Value == null)
			{
				continue;
			}
			Dictionary<string, object> values;
			if (!destination.file_segments.TryGetValue(segment.Key, out values))
			{
				values = new Dictionary<string, object>(StringComparer.Ordinal);
				destination.file_segments[segment.Key] = values;
			}
			foreach (KeyValuePair<string, object> pair in segment.Value)
			{
				if (IsCloudSlotGeneralBlacklistedKey(pair.Key))
				{
					values[pair.Key] = pair.Value;
				}
			}
		}
	}

	private bool IsCloudSlotGeneralBlacklistedKey(string key)
	{
		return !string.IsNullOrEmpty(key) && (key == "unique_id_iterator_new" || key == "n_recycled_unique_ids" || key == "bandit_camp_id_iterator" || key.StartsWith("recycled_unique_id_", StringComparison.Ordinal));
	}

	private bool IsSlotGeneralCloudRelativePath(string relativePath)
	{
		string path = (relativePath ?? "").Replace('\\', '/');
		return path == "Slot_0/general" || path == "Slot_1/general" || path == "Slot_2/general";
	}

	private string GetCloudPayloadMagic(CloudArchiveKind archiveKind)
	{
		return archiveKind == CloudArchiveKind.Full ? fullCloudPayloadMagic : cloudPayloadMagic;
	}

	private string BuildCloudSaveDescription(ScanReport report, int payloadBytes, DateTime savedAtUtc)
	{
		return BuildCloudSaveDescription(report, payloadBytes, savedAtUtc, CloudArchiveKind.Lite);
	}

	private string BuildCloudSaveDescription(ScanReport report, int payloadBytes, DateTime savedAtUtc, CloudArchiveKind archiveKind)
	{
		return TranslateMenu(archiveKind == CloudArchiveKind.Full ? "Full Save, Files SCANNED/TOTAL, Payload SIZE, Saved DATE" : "Lite Save, Files SCANNED/TOTAL, Payload SIZE, Saved DATE")
			.Replace("SCANNED", report.scannedFiles.ToString(CultureInfo.InvariantCulture))
			.Replace("TOTAL", report.totalFiles.ToString(CultureInfo.InvariantCulture))
			.Replace("SIZE", FormatBytes(payloadBytes))
			.Replace("DATE", savedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
	}

	private CloudArchive ReadCloudArchive(byte[] bytes)
	{
		return ReadCloudArchive(bytes, CloudArchiveKind.Lite);
	}

	private CloudArchive ReadCloudArchive(byte[] bytes, CloudArchiveKind archiveKind)
	{
		CloudArchive archive = new CloudArchive();
		using (MemoryStream stream = new MemoryStream(bytes))
		using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8))
		{
			if (reader.ReadString() != GetCloudPayloadMagic(archiveKind))
			{
				throw new InvalidDataException(TranslateMenu(archiveKind == CloudArchiveKind.Full ? "This is not a Hybrid Animals full cloud save." : "This is not a Hybrid Animals lite cloud save."));
			}
			int version = reader.ReadInt32();
			if (version < 1 || version > cloudPayloadVersion)
			{
				throw new InvalidDataException(TranslateMenu("Unsupported cloud save version: VERSION").Replace("VERSION", version.ToString(CultureInfo.InvariantCulture)));
			}
			DateTime savedAtUtc;
			if (DateTime.TryParse(reader.ReadString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out savedAtUtc))
			{
				archive.savedAtUtc = savedAtUtc;
			}
			int fileCount = reader.ReadInt32();
			if (fileCount < 0 || fileCount > GetMaxCloudArchiveFileCount(archiveKind))
			{
				throw new InvalidDataException(TranslateMenu("Invalid cloud save file count."));
			}
			for (int i = 0; i < fileCount; i++)
			{
				string relativePath = reader.ReadString();
				if (!IsSafeCloudRelativePath(relativePath, archiveKind))
				{
					throw new InvalidDataException(TranslateMenu("Invalid cloud save path: PATH").Replace("PATH", relativePath));
				}
				int length = reader.ReadInt32();
				if (!IsValidCloudArchiveFileLength(length, archiveKind))
				{
					throw new InvalidDataException(TranslateMenu("Invalid cloud save file size."));
				}
				CloudArchiveFile file = new CloudArchiveFile();
				file.relativePath = relativePath.Replace('/', Path.DirectorySeparatorChar);
				file.bytes = reader.ReadBytes(length);
				if (length != file.bytes.Length)
				{
					throw new EndOfStreamException(TranslateMenu("Cloud save ended while reading PATH").Replace("PATH", relativePath));
				}
				archive.files.Add(file);
			}
			if (version > 1)
			{
				int prefCount = reader.ReadInt32();
				if (prefCount < 0 || prefCount > cloudMaxPlayerPrefCount)
				{
					throw new InvalidDataException(TranslateMenu("Invalid cloud save PlayerPrefs count."));
				}
				for (int i = 0; i < prefCount; i++)
				{
					CloudPlayerPrefEntry entry = new CloudPlayerPrefEntry();
					entry.k = reader.ReadString();
					entry.t = reader.ReadString();
					entry.v = reader.ReadString();
					archive.playerPrefs.Add(entry);
				}
			}
		}
		if (archive.files.Count == 0)
		{
			throw new InvalidDataException(TranslateMenu("The cloud save did not contain any files."));
		}
		return archive;
	}

	private bool IsSafeCloudRelativePath(string relativePath)
	{
		return IsSafeCloudRelativePath(relativePath, CloudArchiveKind.Lite);
	}

	private bool IsSafeCloudRelativePath(string relativePath, CloudArchiveKind archiveKind)
	{
		if (string.IsNullOrEmpty(relativePath))
		{
			return false;
		}
		string path = relativePath.Replace('\\', '/');
		if (path.StartsWith("/", StringComparison.Ordinal) || path.Contains(".."))
		{
			return false;
		}
		if (archiveKind == CloudArchiveKind.Full)
		{
			return IsFullCloudRelativePath(path);
		}
		string[] allowed = GetLiteCloudSaveRelativePaths();
		for (int i = 0; i < allowed.Length; i++)
		{
			if (string.Equals(path, allowed[i].Replace('\\', '/'), StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private int GetMaxCloudArchiveFileCount(CloudArchiveKind archiveKind)
	{
		return archiveKind == CloudArchiveKind.Full ? fullCloudMaxFileCount : liteCloudMaxFileCount;
	}

	private bool IsValidCloudArchiveFileLength(int length, CloudArchiveKind archiveKind)
	{
		return length >= 0 && (length <= googlePlaySavedGameLimitBytes || archiveKind == CloudArchiveKind.Full);
	}

	private bool IsFullCloudRelativePath(string normalizedRelativePath)
	{
		string[] folders = GetFullCloudSaveFolderNames();
		for (int i = 0; i < folders.Length; i++)
		{
			if (normalizedRelativePath.StartsWith(folders[i].Replace('\\', '/') + "/", StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private void RestoreCloudArchive(CloudArchive archive)
	{
		string root = GetSaveRoot();
		string stageRoot = Path.Combine(root, "cloud_lite_restore_stage");
		string backupRoot = Path.Combine(root, "cloud_lite_restore_backup");
		DeleteDirectoryIfExists(stageRoot);
		DeleteDirectoryIfExists(backupRoot);
		Directory.CreateDirectory(stageRoot);
		for (int i = 0; i < archive.files.Count; i++)
		{
			string staged = Path.Combine(stageRoot, archive.files[i].relativePath);
			string stagedDirectory = Path.GetDirectoryName(staged);
			if (!string.IsNullOrEmpty(stagedDirectory) && !Directory.Exists(stagedDirectory))
			{
				Directory.CreateDirectory(stagedDirectory);
			}
			File.WriteAllBytes(staged, archive.files[i].bytes);
		}
		Directory.CreateDirectory(backupRoot);
		List<string> restorePaths = new List<string>();
		for (int i = 0; i < archive.files.Count; i++)
		{
			string relativePath = archive.files[i].relativePath;
			if (!restorePaths.Contains(relativePath))
			{
				restorePaths.Add(relativePath);
			}
			string current = Path.Combine(root, relativePath);
			if (File.Exists(current))
			{
				string backup = Path.Combine(backupRoot, relativePath);
				string backupDirectory = Path.GetDirectoryName(backup);
				if (!string.IsNullOrEmpty(backupDirectory) && !Directory.Exists(backupDirectory))
				{
					Directory.CreateDirectory(backupDirectory);
				}
				File.Copy(current, backup, true);
			}
		}
		try
		{
			for (int i = 0; i < archive.files.Count; i++)
			{
				string relativePath = archive.files[i].relativePath;
				string destination = Path.Combine(root, relativePath);
				string destinationDirectory = Path.GetDirectoryName(destination);
				if (!string.IsNullOrEmpty(destinationDirectory) && !Directory.Exists(destinationDirectory))
				{
					Directory.CreateDirectory(destinationDirectory);
				}
				string staged = Path.Combine(stageRoot, relativePath);
				if (IsSlotGeneralCloudRelativePath(relativePath))
				{
					string backup = Path.Combine(backupRoot, relativePath);
					byte[] localBytes = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
					byte[] cloudBytes = File.ReadAllBytes(staged);
					File.WriteAllBytes(destination, BuildSlotGeneralCloudRestoreBytes(cloudBytes, localBytes));
				}
				else
				{
					File.Copy(staged, destination, true);
				}
			}
		}
		catch
		{
			RestoreBackupFiles(root, backupRoot, restorePaths);
			throw;
		}
		finally
		{
			DeleteDirectoryIfExists(stageRoot);
			DeleteDirectoryIfExists(backupRoot);
		}
	}

	private void RestoreFullCloudArchive(CloudArchive archive)
	{
		string root = GetSaveRoot();
		string stageRoot = Path.Combine(root, "cloud_full_restore_stage");
		string backupRoot = Path.Combine(root, "cloud_full_restore_backup");
		string[] folders = GetFullCloudSaveFolderNames();
		DeleteDirectoryIfExists(stageRoot);
		DeleteDirectoryIfExists(backupRoot);
		Directory.CreateDirectory(stageRoot);
		for (int i = 0; i < archive.files.Count; i++)
		{
			string staged = Path.Combine(stageRoot, archive.files[i].relativePath);
			string stagedDirectory = Path.GetDirectoryName(staged);
			if (!string.IsNullOrEmpty(stagedDirectory) && !Directory.Exists(stagedDirectory))
			{
				Directory.CreateDirectory(stagedDirectory);
			}
			File.WriteAllBytes(staged, archive.files[i].bytes);
		}
		Directory.CreateDirectory(backupRoot);
		for (int i = 0; i < folders.Length; i++)
		{
			string current = Path.Combine(root, folders[i]);
			if (Directory.Exists(current))
			{
				CopyDirectory(current, Path.Combine(backupRoot, folders[i]));
			}
		}
		try
		{
			for (int i = 0; i < folders.Length; i++)
			{
				DeleteDirectoryIfExists(Path.Combine(root, folders[i]));
			}
			for (int i = 0; i < folders.Length; i++)
			{
				string staged = Path.Combine(stageRoot, folders[i]);
				if (Directory.Exists(staged))
				{
					CopyDirectory(staged, Path.Combine(root, folders[i]));
				}
			}
		}
		catch
		{
			for (int i = 0; i < folders.Length; i++)
			{
				DeleteDirectoryIfExists(Path.Combine(root, folders[i]));
			}
			for (int i = 0; i < folders.Length; i++)
			{
				string backup = Path.Combine(backupRoot, folders[i]);
				if (Directory.Exists(backup))
				{
					CopyDirectory(backup, Path.Combine(root, folders[i]));
				}
			}
			throw;
		}
		finally
		{
			DeleteDirectoryIfExists(stageRoot);
			DeleteDirectoryIfExists(backupRoot);
		}
	}

	private void RestoreBackupFiles(string root, string backupRoot, List<string> restorePaths)
	{
		for (int i = 0; i < restorePaths.Count; i++)
		{
			string destination = Path.Combine(root, restorePaths[i]);
			if (File.Exists(destination))
			{
				File.Delete(destination);
			}
			string backup = Path.Combine(backupRoot, restorePaths[i]);
			if (File.Exists(backup))
			{
				string destinationDirectory = Path.GetDirectoryName(destination);
				if (!string.IsNullOrEmpty(destinationDirectory) && !Directory.Exists(destinationDirectory))
				{
					Directory.CreateDirectory(destinationDirectory);
				}
				File.Copy(backup, destination, true);
			}
		}
	}

	private void RestoreCloudPlayerPrefs(List<CloudPlayerPrefEntry> prefs, bool preserveBlacklistedPrefs)
	{
		if (prefs == null || prefs.Count == 0)
		{
			if (!preserveBlacklistedPrefs)
			{
				PlayerPrefs.DeleteAll();
			}
			PlayerPrefs.Save();
			return;
		}
		List<CloudPlayerPrefEntry> preserved = preserveBlacklistedPrefs ? GetBlacklistedCloudPlayerPrefs(ReadPlayerPrefsForCloudSave(true)) : new List<CloudPlayerPrefEntry>();
		PlayerPrefs.DeleteAll();
		foreach (CloudPlayerPrefEntry entry in prefs)
		{
			if (entry == null || string.IsNullOrEmpty(entry.k))
			{
				continue;
			}
			string key = DecodePercentEncodedCloudPrefKey(entry.k);
			if (!string.IsNullOrEmpty(key) && !(preserveBlacklistedPrefs && IsCloudPlayerPrefBlacklistedKey(key)))
			{
				RestoreCloudPlayerPrefEntry(entry, key);
			}
		}
		foreach (CloudPlayerPrefEntry entry in preserved)
		{
			if (entry == null || string.IsNullOrEmpty(entry.k))
			{
				continue;
			}
			string key = DecodePercentEncodedCloudPrefKey(entry.k);
			if (!string.IsNullOrEmpty(key) && IsCloudPlayerPrefBlacklistedKey(key))
			{
				RestoreCloudPlayerPrefEntry(entry, key);
			}
		}
		PlayerPrefs.Save();
	}

	private void RestoreCloudPlayerPrefEntry(CloudPlayerPrefEntry entry, string restoredKey)
	{
		string type = (entry.t ?? "").ToLowerInvariant();
		switch (type)
		{
		case "int":
			PlayerPrefs.SetInt(restoredKey, ParseCloudPrefIntSafe(entry.v));
			break;
		case "float":
		{
			float floatValue;
			if (float.TryParse(entry.v, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out floatValue))
			{
				PlayerPrefs.SetFloat(restoredKey, floatValue);
			}
			break;
		}
		case "long":
		{
			long longValue;
			if (long.TryParse(entry.v, NumberStyles.Integer, CultureInfo.InvariantCulture, out longValue) && longValue == (int)longValue)
			{
				PlayerPrefs.SetInt(restoredKey, (int)longValue);
			}
			else
			{
				PlayerPrefs.SetString(restoredKey, entry.v ?? "");
			}
			break;
		}
		case "bool":
		case "boolean":
			PlayerPrefs.SetInt(restoredKey, IsCloudPrefTruthy(entry.v) ? 1 : 0);
			break;
		default:
			PlayerPrefs.SetString(restoredKey, DecodePercentEncodedCloudPrefValue(entry.v));
			break;
		}
	}

	private static bool IsCloudPrefTruthy(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return ParseCloudPrefIntSafe(value) != 0;
	}

	private static int ParseCloudPrefIntSafe(string value)
	{
		int result;
		int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
		return result;
	}

	private void DeleteDirectoryIfExists(string path)
	{
		if (Directory.Exists(path))
		{
			Directory.Delete(path, true);
		}
	}

	private void CopyDirectory(string sourceDirectory, string destinationDirectory)
	{
		Directory.CreateDirectory(destinationDirectory);
		string[] files = Directory.GetFiles(sourceDirectory);
		for (int i = 0; i < files.Length; i++)
		{
			File.Copy(files[i], Path.Combine(destinationDirectory, Path.GetFileName(files[i])), true);
		}
		string[] directories = Directory.GetDirectories(sourceDirectory);
		for (int i = 0; i < directories.Length; i++)
		{
			CopyDirectory(directories[i], Path.Combine(destinationDirectory, Path.GetFileName(directories[i])));
		}
	}

	private string[] GetLiteCloudSaveRelativePaths()
	{
		return new string[]
		{
			Path.Combine("General", "general_"),
			Path.Combine("Slot_0", "general"),
			Path.Combine("Slot_0", "perks"),
			Path.Combine("Slot_0", "the_inventory"),
			Path.Combine("Slot_0", "active_companions"),
			Path.Combine("Slot_1", "general"),
			Path.Combine("Slot_1", "perks"),
			Path.Combine("Slot_1", "the_inventory"),
			Path.Combine("Slot_1", "active_companions"),
			Path.Combine("Slot_2", "general"),
			Path.Combine("Slot_2", "perks"),
			Path.Combine("Slot_2", "the_inventory"),
			Path.Combine("Slot_2", "active_companions")
		};
	}

	private string[] GetFullCloudSaveFolderNames()
	{
		return new string[] { "General", "Slot_0", "Slot_1", "Slot_2" };
	}

	private string GetSaveRoot()
	{
		return !string.IsNullOrEmpty(Startup.persistentDataPath) ? Startup.persistentDataPath : Application.persistentDataPath;
	}

	private string GetCloudSaveTimestampDisplay(byte[] cloudSaveBytes, DateTime fallbackUtc)
	{
		return GetCloudSaveTimestampDisplay(cloudSaveBytes, fallbackUtc, CloudArchiveKind.Lite);
	}

	private string GetCloudSaveTimestampDisplay(byte[] cloudSaveBytes, DateTime fallbackUtc, CloudArchiveKind archiveKind)
	{
		try
		{
			CloudArchive archive = ReadCloudArchive(cloudSaveBytes, archiveKind);
			if (archive.savedAtUtc != default(DateTime))
			{
				return archive.savedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
			}
		}
		catch (Exception)
		{
		}
		if (fallbackUtc != default(DateTime))
		{
			return fallbackUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
		}
		return TranslateMenu("Unknown");
	}

	private string BuildPercentText(string message, float percent)
	{
		return message + " (" + Mathf.Clamp(Mathf.RoundToInt(percent), 0, 100).ToString(CultureInfo.InvariantCulture) + "%)";
	}

	private string BuildCloudLoadPercentText(string message, float percent)
	{
		return BuildPercentText(message, percent) + "\n\n" + TranslateMenu("Do not close your game until this is complete");
	}

	private string GetCloudSaveProviderDisplayName()
	{
		return "Google Play";
	}

	private string GetCloudSaveCooldownMessage()
	{
		TimeSpan remaining = GetRemainingCooldown(lastCloudSaveUtcKey, TimeSpan.FromHours(cloudSaveCooldownHours));
		if (remaining <= TimeSpan.Zero)
		{
			return "";
		}
		int minutes = Mathf.Max(1, Mathf.CeilToInt((float)remaining.TotalMinutes));
		return TranslateMenu("Please wait for MINUTES minute(s) before using Lite Cloud Save again").Replace("MINUTES", minutes.ToString(CultureInfo.InvariantCulture));
	}

	private string GetCloudLoadCooldownMessage()
	{
		TimeSpan remaining = GetRemainingCooldown(lastCloudLoadSuccessUtcKey, TimeSpan.FromHours(cloudLoadSuccessCooldownHours));
		TimeSpan failureRemaining = GetRemainingCooldown(lastCloudLoadFailureUtcKey, TimeSpan.FromMinutes(cloudLoadFailureCooldownMinutes));
		if (!(remaining >= failureRemaining))
		{
			remaining = failureRemaining;
		}
		if (remaining <= TimeSpan.Zero)
		{
			return "";
		}
		if (remaining.TotalHours >= 1.0)
		{
			int hours = Mathf.Max(1, Mathf.CeilToInt((float)remaining.TotalHours));
			return TranslateMenu("Please wait for HOURS hour(s) until trying to load from the cloud again").Replace("HOURS", hours.ToString(CultureInfo.InvariantCulture));
		}
		int minutes = Mathf.Max(1, Mathf.CeilToInt((float)remaining.TotalMinutes));
		return TranslateMenu("Please wait for MINUTES minute(s) until trying to load from the cloud again").Replace("MINUTES", minutes.ToString(CultureInfo.InvariantCulture));
	}

	private TimeSpan GetRemainingCooldown(string key, TimeSpan duration)
	{
		string stored = PlayerPrefs.GetString(key, "");
		if (string.IsNullOrEmpty(stored))
		{
			return TimeSpan.Zero;
		}
		DateTime time;
		if (!DateTime.TryParse(stored, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time))
		{
			return TimeSpan.Zero;
		}
		TimeSpan elapsed = DateTime.UtcNow - time;
		if (elapsed >= duration)
		{
			return TimeSpan.Zero;
		}
		return duration - elapsed;
	}

	private void WriteLastCloudSaveTime(DateTime utc)
	{
		PlayerPrefs.SetString(lastCloudSaveUtcKey, utc.ToString("o", CultureInfo.InvariantCulture));
		PlayerPrefs.Save();
	}

	private void WriteLastSuccessfulCloudLoadTime(DateTime utc)
	{
		PlayerPrefs.SetString(lastCloudLoadSuccessUtcKey, utc.ToString("o", CultureInfo.InvariantCulture));
		PlayerPrefs.DeleteKey(lastCloudLoadFailureUtcKey);
		PlayerPrefs.Save();
	}

	private void WriteLastFailedCloudLoadTime(DateTime utc)
	{
		PlayerPrefs.SetString(lastCloudLoadFailureUtcKey, utc.ToString("o", CultureInfo.InvariantCulture));
		PlayerPrefs.Save();
	}

	private void EnsureUi()
	{
		if (splashMessage == null || splashYesNo == null || splashLoading == null || splashStyleChoice == null || splashMessageText == null || splashYesNoText == null || splashLoadingText == null || yesButtonText == null || noButtonText == null || messageOkayButton == null || styleQuestionText == null || styleLiteChoiceHeaderText == null || styleLiteChoiceText == null || styleFullChoiceHeaderText == null || styleFullChoiceText == null || styleFullChoiceCanvasGroup == null)
		{
			Debug.LogError("BackupControl cloud UI references are not fully assigned in the scene.");
		}
	}

	private void HideAllSplashes()
	{
		if (noButtonMessageLock)
		{
			return;
		}
		if (splashMessage != null)
		{
			splashMessage.SetActive(false);
		}
		if (splashYesNo != null)
		{
			splashYesNo.SetActive(false);
		}
		if (splashLoading != null)
		{
			splashLoading.SetActive(false);
		}
		if (splashStyleChoice != null)
		{
			splashStyleChoice.SetActive(false);
		}
	}

	private void ShowStyleChoice()
	{
		messageOkReturnsToStyleChoice = false;
		HideAllSplashes();
		SetStyleChoiceText();
		if (splashStyleChoice != null)
		{
			splashStyleChoice.SetActive(true);
		}
	}

	private void SetStyleChoiceText()
	{
		bool iPhone = Application.platform == RuntimePlatform.IPhonePlayer;
		ApplyFullChoiceAvailability();
		bool load = styleChoiceIsLoad;
		if (styleQuestionText != null)
		{
			styleQuestionText.text = TranslationControl.Instance.TranslateGeneral("Options:", "Menu");
		}
		if (styleLiteChoiceHeaderText != null)
		{
			styleLiteChoiceHeaderText.text = TranslationControl.Instance.TranslateGeneral(load ? "Lite Download" : "Lite Upload", "Menu");
		}
		if (styleFullChoiceHeaderText != null)
		{
			styleFullChoiceHeaderText.text = TranslationControl.Instance.TranslateGeneral(load ? "Full Download" : "Full Upload", "Menu");
		}
		if (load)
		{
			if (styleLiteChoiceText != null)
			{
				styleLiteChoiceText.text = TranslationControl.Instance.TranslateGeneral(iPhone ? "Downloads lite-saves from your iCloud account. This uses less iCloud space, and only contains your levels, perks, inventory, gems, purchases, and companions that are currently following you. This <color=#ff0000>does not</color> contain generated worlds, things you built, baskets, teleporters, quest data, etc." : "Uses Google Play Games. Since storage is limited, this only contains your levels, perks, inventory, gems, purchases, and companions that are currently following you. This <color=#ff0000>does not</color> contain generated worlds, things you built, baskets, teleporters, quest data, etc.", "Menu");
			}
			if (styleFullChoiceText != null)
			{
				styleFullChoiceText.text = TranslationControl.Instance.TranslateGeneral(iPhone ? "Downloads full saves from your iCloud account." : "Uses Google Drive. Downloads full saves, but requires a Google Drive account.", "Menu");
			}
		}
		else
		{
			if (styleLiteChoiceText != null)
			{
				styleLiteChoiceText.text = TranslationControl.Instance.TranslateGeneral(iPhone ? "Uploads part of your saves to your iCloud account. This option uses less iCloud space, since it only uploads your levels, perks, inventory, gems, purchases, and companions that are currently following you. It <color=#ff0000>does not</color> upload generated worlds, things you have built, your baskets, teleporters, quest data, etc." : "Uses Google Play Games. Storage is limited, so it can only upload your levels, perks, inventory, gems, purchases, and companions that are currently following you. It <color=#ff0000>does not</color> have enough space to upload generated worlds, things you have built, your baskets, teleporters, quest data, etc.", "Menu");
			}
			if (styleFullChoiceText != null)
			{
				styleFullChoiceText.text = TranslationControl.Instance.TranslateGeneral(iPhone ? "Uploads full saves to your iCloud account. Uses more space in your iCloud storage." : "Uses Google Drive. Uploads everything, but requires a Google Drive account.", "Menu");
			}
		}
	}

	private void ApplyFullChoiceAvailability()
	{
		if (styleFullChoiceCanvasGroup == null)
		{
			return;
		}
		styleFullChoiceCanvasGroup.alpha = CanUseFullCloudSave() ? 1f : 0.2f;
		styleFullChoiceCanvasGroup.interactable = true;
		styleFullChoiceCanvasGroup.blocksRaycasts = true;
	}

	private bool CanUseFullCloudSave()
	{
		return Application.platform == RuntimePlatform.IPhonePlayer;
	}

	private void ShowLoading(string text)
	{
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		ClearPromptActions();
		HideAllSplashes();
		if (splashLoadingText != null)
		{
			splashLoadingText.text = text;
		}
		if (splashLoading != null)
		{
			splashLoading.SetActive(true);
		}
	}

	private void ShowMessage(string text, bool returnToStyleChoice = false)
	{
		EnsureUi();
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		HideAllSplashes();
		messageOkReturnsToStyleChoice = returnToStyleChoice;
		ClearPromptActions();
		if (messageOkayButton != null)
		{
			messageOkayButton.SetActive(true);
		}
		SetMessageOkayButtonText("OKAY");
		if (splashMessageText != null)
		{
			splashMessageText.text = text;
		}
		if (splashMessage != null)
		{
			splashMessage.SetActive(true);
		}
	}

	private void ShowActionMessage(string text, Action okayAction, Action backAction)
	{
		EnsureUi();
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		HideAllSplashes();
		messageOkReturnsToStyleChoice = false;
		ClearPromptActions();
		onPressOkay = okayAction;
		onPressBack = backAction;
		if (messageOkayButton != null)
		{
			messageOkayButton.SetActive(true);
		}
		SetMessageOkayButtonText("CONTINUE");
		if (splashMessageText != null)
		{
			splashMessageText.text = text;
		}
		if (splashMessage != null)
		{
			splashMessage.SetActive(true);
		}
	}

	private void ShowNoButtonMessage(string text)
	{
		EnsureUi();
		SetMenuBackButtonVisible(false);
		if (splashStyleChoice != null)
		{
			splashStyleChoice.SetActive(false);
		}
		if (splashYesNo != null)
		{
			splashYesNo.SetActive(false);
		}
		if (splashLoading != null)
		{
			splashLoading.SetActive(false);
		}
		messageOkReturnsToStyleChoice = false;
		ClearPromptActions();
		if (splashMessageText != null)
		{
			splashMessageText.text = text;
		}
		if (messageOkayButton != null)
		{
			messageOkayButton.SetActive(false);
		}
		if (splashMessage != null)
		{
			splashMessage.SetActive(true);
		}
		noButtonMessageLock = true;
	}

	private void ShowYesNo(string text, Action yesAction, Action noAction, string yesText = "YES", string noText = "NO")
	{
		EnsureUi();
		noButtonMessageLock = false;
		SetMenuBackButtonVisible(true);
		HideAllSplashes();
		messageOkReturnsToStyleChoice = false;
		ClearPromptActions();
		onPressYes = yesAction;
		onPressNo = noAction;
		if (splashYesNoText != null)
		{
			splashYesNoText.text = text;
		}
		if (yesButtonText != null)
		{
			yesButtonText.text = TranslateMenu(yesText);
		}
		if (noButtonText != null)
		{
			noButtonText.text = TranslateMenu(noText);
		}
		if (splashYesNo != null)
		{
			splashYesNo.SetActive(true);
		}
	}

	private void SetMenuBackButtonVisible(bool visible)
	{
		if (MenuController.Instance != null && MenuController.Instance.back_button != null)
		{
			MenuController.Instance.back_button.SetActive(visible);
		}
	}

	private void SetMessageOkayButtonText(string text)
	{
		if (messageOkayButtonText != null)
		{
			messageOkayButtonText.text = TranslateMenu(text);
		}
	}

	private void ClearPromptActions()
	{
		onPressOkay = null;
		onPressBack = null;
		onPressYes = null;
		onPressNo = null;
	}

	private static string FormatBytes(long bytes)
	{
		return (bytes / 1048576.0).ToString("0.00", CultureInfo.InvariantCulture) + " MB";
	}

	private static string MakeDisplayPath(string path)
	{
		string root = !string.IsNullOrEmpty(Startup.persistentDataPath) ? Startup.persistentDataPath : Application.persistentDataPath;
		if (!string.IsNullOrEmpty(root) && path != null && path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
		{
			return path.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		}
		return path;
	}

	private bool CanContainInventoryItems(SaveKind kind)
	{
		return kind >= SaveKind.ItemBearing && kind <= SaveKind.ClumpedZoneDatas;
	}

	private bool IsKnownFixedName(string name, string[] lightFixed, string[] limitedHeavy)
	{
		for (int i = 0; i < lightFixed.Length; i++)
		{
			if (name == lightFixed[i])
			{
				return true;
			}
		}
		for (int i = 0; i < limitedHeavy.Length; i++)
		{
			if (name == limitedHeavy[i])
			{
				return true;
			}
		}
		return false;
	}

	private SaveKind GetDynamicKind(string name)
	{
		if (name.StartsWith("ClumpedChunks(", StringComparison.Ordinal))
		{
			return SaveKind.ClumpedChunks;
		}
		if (name.StartsWith("ClumpedBaskets(", StringComparison.Ordinal))
		{
			return SaveKind.ClumpedBaskets;
		}
		if (name.StartsWith("ClumpedZoneDatas(", StringComparison.Ordinal))
		{
			return SaveKind.ClumpedZoneDatas;
		}
		if (name.StartsWith("biome-map(", StringComparison.Ordinal))
		{
			return SaveKind.BiomeMap;
		}
		if (name.StartsWith("bandit-camp-map(", StringComparison.Ordinal))
		{
			return SaveKind.BanditCampMap;
		}
		if (name.StartsWith("bandit-camp-instance(", StringComparison.Ordinal))
		{
			return SaveKind.BanditCampInstance;
		}
		if (name.StartsWith("tele_graphic_", StringComparison.Ordinal))
		{
			return SaveKind.TeleGraphic;
		}
		return name.EndsWith("-cavedata", StringComparison.Ordinal) ? SaveKind.CaveData : SaveKind.Unknown;
	}

	private bool TryParseClumpedChunkFile(string name, out int clumpX, out int clumpZ)
	{
		clumpX = 0;
		clumpZ = 0;
		int open = name.LastIndexOf('(');
		int close = name.LastIndexOf(')');
		if (open < 0 || close <= open)
		{
			return false;
		}
		string[] parts = name.Substring(open + 1, close - open - 1).Split(',');
		return parts.Length == 2 && TryDecodeIntChars(parts[0], out clumpX) && TryDecodeIntChars(parts[1], out clumpZ);
	}

	private bool TryParseClumpedId(string name, string prefix, out int id)
	{
		id = 0;
		if (!name.StartsWith(prefix, StringComparison.Ordinal))
		{
			return false;
		}
		int close = name.IndexOf(')', prefix.Length);
		return close >= 0 && TryDecodeIntChars(name.Substring(prefix.Length, close - prefix.Length), out id);
	}

	private bool TryParseMapCoordinates(string name, out int x, out int z)
	{
		x = 0;
		z = 0;
		int open = name.IndexOf('(');
		int close = name.LastIndexOf(')');
		if (open < 0 || close <= open)
		{
			return false;
		}
		string[] parts = name.Substring(open + 1, close - open - 1).Split(',');
		return parts.Length == 2 && int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x) && int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out z);
	}

	private bool TryParseShackIdFromCaveData(string name, out int shackId)
	{
		shackId = 0;
		if (!name.StartsWith("shack", StringComparison.Ordinal) || !name.EndsWith("-cavedata", StringComparison.Ordinal))
		{
			return false;
		}
		return int.TryParse(name.Substring("shack".Length, name.Length - "-cavedata".Length - "shack".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out shackId);
	}

	private bool TryParseChunkSegment(string segment, out string zone, out int x, out int z)
	{
		zone = "";
		x = 0;
		z = 0;
		if (string.IsNullOrEmpty(segment) || !segment.StartsWith("chunk(", StringComparison.Ordinal) || !segment.EndsWith(")", StringComparison.Ordinal))
		{
			return false;
		}
		string[] parts = segment.Substring("chunk(".Length, segment.Length - "chunk(".Length - 1).Split(',');
		if (parts.Length != 3)
		{
			return false;
		}
		zone = parts[0];
		return int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x) && int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out z);
	}

	private bool TryDecodeIntChars(string encoded, out int result)
	{
		result = 0;
		if (string.IsNullOrEmpty(encoded))
		{
			return false;
		}
		StringBuilder builder = new StringBuilder();
		foreach (char c in encoded.Trim())
		{
			if (c >= 'a' && c <= 'j')
			{
				builder.Append((char)('0' + (c - 'a')));
			}
			else if (c == '-')
			{
				builder.Append(c);
			}
			else
			{
				return false;
			}
		}
		return int.TryParse(builder.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
	}

	private static float Distance(int x, int z)
	{
		return Mathf.Sqrt(x * x + z * z);
	}

	private static void SortByStablePath(List<SaveCandidate> files)
	{
		files.Sort(ComparePath);
	}

	private static int ComparePath(SaveCandidate a, SaveCandidate b)
	{
		return string.Compare(a.displayPath, b.displayPath, StringComparison.Ordinal);
	}

	private static int CompareDistanceThenPath(SaveCandidate a, SaveCandidate b)
	{
		int result = a.distanceFromOrigin.CompareTo(b.distanceFromOrigin);
		return result != 0 ? result : ComparePath(a, b);
	}

	private static int CompareStageThenDistanceThenPath(SaveCandidate a, SaveCandidate b)
	{
		int result = a.stage.CompareTo(b.stage);
		return result != 0 ? result : CompareDistanceThenPath(a, b);
	}

	public void ClickedLiteSave()
	{
		if (styleChoiceIsLoad)
		{
			StartLiteCloudLoad();
			return;
		}
		if (activeRoutine != null)
		{
			StopCoroutine(activeRoutine);
			activeRoutine = null;
		}
		StartLiteCloudSave();
	}

	public void ClickedFullSave()
	{
		if (styleChoiceIsLoad)
		{
			ClickedFullLoad();
			return;
		}
		if (CanUseFullCloudSave())
		{
			if (activeRoutine != null)
			{
				StopCoroutine(activeRoutine);
				activeRoutine = null;
			}
			StartFullCloudSave();
			return;
		}
		EnsureUi();
		HideAllSplashes();
		ShowMessage(TranslateMenu("Full Upload is not available yet"), true);
	}

	private void ClickedLiteLoad()
	{
		StartLiteCloudLoad();
	}

	private void ClickedFullLoad()
	{
		if (CanUseFullCloudSave())
		{
			StartFullCloudLoad();
			return;
		}
		EnsureUi();
		HideAllSplashes();
		ShowMessage(TranslateMenu("Full Download is not available yet"), true);
	}

	public void PressYes()
	{
		if (noButtonMessageLock)
		{
			return;
		}
		Action action = onPressYes;
		ClearPromptActions();
		if (action != null)
		{
			action();
		}
		else if (MenuController.Instance != null)
		{
			MenuController.Instance.PressBack();
		}
	}

	public void PressNo()
	{
		if (noButtonMessageLock)
		{
			return;
		}
		Action action = onPressNo;
		ClearPromptActions();
		if (action != null)
		{
			action();
		}
		else if (MenuController.Instance != null)
		{
			MenuController.Instance.PressBack();
		}
	}
}
