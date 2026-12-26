using System;
using System.Collections;
using System.Collections.Generic;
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

		public List<string> errorSamples;

		public long rawBytes;

		public long cloudPayloadBytes;

		public int strippedPaintingItems;

		public int strippedRecordItems;

		public int playerPrefsSaved;

		public List<MediaStripCandidate> mediaStripCandidates;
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

		public List<CloudArchiveFile> files;

		public List<CloudPlayerPrefEntry> playerPrefs;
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

	private bool noButtonMessageLock;

	private byte[] pendingCloudLoadBytes;

	private DateTime pendingCloudLoadModifiedUtc;

	private Action onPressOkay;

	private Action onPressBack;

	private Action onPressYes;

	private Action onPressNo;

	private readonly Dictionary<int, float> basketDistances;

	private readonly Dictionary<int, float> shackDistances;

	private void Awake()
	{
	}

	private void OnDestroy()
	{
	}

	private string TranslateMenu(string text)
	{
		return null;
	}

	public static BackupControl GetOrCreate()
	{
		return null;
	}

	public bool HasActiveOperation()
	{
		return false;
	}

	public bool BlocksMenuBack()
	{
		return false;
	}

	public bool TryHandleMenuBack()
	{
		return false;
	}

	public void ClickedCloudMessageOkay()
	{
	}

	public void PressOkay()
	{
	}

	public void CancelCurrentOperation()
	{
	}

	public void PressSaveToCloud()
	{
	}

	public void PressLoadFromCloud()
	{
	}

	private void StartLiteCloudSave()
	{
	}

	private void BeginLiteCloudSave()
	{
	}

	private void HandleLiteCloudSaveSignInResult(string signInStatus)
	{
	}

	private IEnumerator PerformLiteCloudSaveCoroutine()
	{
		return null;
	}

	private void StartFullCloudSave()
	{
	}

	private void BeginFullCloudSave()
	{
	}

	private void HandleFullCloudSaveSignInResult(string signInStatus)
	{
	}

	private IEnumerator PerformFullCloudSaveCoroutine()
	{
		return null;
	}

	private void StartLiteCloudLoad()
	{
	}

	private void BeginLiteCloudLoad()
	{
	}

	private void HandleLiteCloudLoadSignInResult(string signInStatus)
	{
	}

	private IEnumerator CheckForLiteCloudSaveCoroutine()
	{
		return null;
	}

	private void StartFullCloudLoad()
	{
	}

	private void BeginFullCloudLoad()
	{
	}

	private void HandleFullCloudLoadSignInResult(string signInStatus)
	{
	}

	private IEnumerator CheckForFullCloudSaveCoroutine()
	{
		return null;
	}

	private void ConfirmLiteCloudLoad()
	{
	}

	private void ConfirmFullCloudLoad()
	{
	}

	private IEnumerator PerformLiteCloudLoadCoroutine()
	{
		return null;
	}

	private IEnumerator PerformFullCloudLoadCoroutine()
	{
		return null;
	}

	private IEnumerator CloudSaveScanCoroutine()
	{
		return null;
	}

	private List<SaveCandidate> BuildCandidateList(ScanReport report)
	{
		return null;
	}

	private List<SaveCandidate> BuildFullCandidateList(ScanReport report)
	{
		return null;
	}

	private void AddAllFilesInSaveFolder(List<SaveCandidate> files, string root, string folderName)
	{
	}

	private void AddIfExists(List<SaveCandidate> files, string path, ScanStage stage, SaveKind kind)
	{
	}

	private void ScanOneFile(SaveCandidate file, ScanReport report)
	{
	}

	private void ScanOneFullFile(SaveCandidate file, ScanReport report)
	{
	}

	private bool CanStripInventoryMedia(SaveCandidate file)
	{
		return false;
	}

	private void CollectMediaStripCandidates(SaveCandidate file, byte[] bytes, ScanReport report)
	{
	}

	private void CollectNestedMediaStripCandidates(SaveCandidate file, byte[] bytes, ScanReport report, string segmentName, string prefix, Dictionary<string, object> values)
	{
	}

	private void AddMediaStripCandidate(SaveCandidate file, byte[] bytes, ScanReport report, string segmentName, string prefix, string nestedPrefix, string itemId, string blankItemId)
	{
	}

	private long CalculateSingleMediaStripSavings(byte[] bytes, MediaStripCandidate candidate)
	{
		return 0L;
	}

	private void ApplyMinimumMediaStripping(List<SaveCandidate> files, ScanReport report)
	{
	}

	private static int CompareMediaStripSavings(MediaStripCandidate a, MediaStripCandidate b)
	{
		return 0;
	}

	private void RecalculatePreparedPackageSize(List<SaveCandidate> files, ScanReport report)
	{
	}

	private List<MediaStripCandidate> GetSelectedMediaStripCandidates(ScanReport report, SaveCandidate file)
	{
		return null;
	}

	private void ScanInventoryBearingFile(SaveCandidate file, byte[] bytes)
	{
	}

	private void ReadChunkMetadata(SaveCandidate file, ScanReport report)
	{
	}

	private bool SegmentHasNonNaturalChunkItem(SingleFile file, string segment)
	{
		return false;
	}

	private void ReadChunkItemIds(SingleFile file, string segment, float distance)
	{
	}

	private void SetNearestDistance(Dictionary<int, float> lookup, int id, float distance)
	{
	}

	private SingleFile CloneWithoutPaintingBytes(SingleFile original)
	{
		return null;
	}

	private byte[] BuildCloudPayloadBytes(SaveCandidate file, byte[] diskBytes, bool stripItemMedia, ScanReport report = null)
	{
		return null;
	}

	private bool IsSingleFileKind(SaveKind kind)
	{
		return false;
	}

	private byte[] BuildSingleFileCloudTextBytes(SingleFile file, bool stripPaintingBytes)
	{
		return null;
	}

	private string BuildSingleFileCloudText(SingleFile file, bool stripItemMedia, ScanReport report)
	{
		return null;
	}

	private void StripInventoryItemMediaForCloud(SingleFile file, ScanReport report)
	{
	}

	private void StripSingleInventoryItemMediaForCloud(SingleFile file, string segmentName, string prefix, string blankItemId)
	{
	}

	private void StripMediaCandidateForCloud(SingleFile file, MediaStripCandidate candidate)
	{
	}

	private void StripNestedInventoryItemMediaForCloud(SingleFile file, string segmentName, string prefix, string nestedPrefix, string blankItemId)
	{
	}

	private void RebuildNestedEncodedShorts(Dictionary<string, object> values, string prefix, string nestedPrefix)
	{
	}

	private void RebuildNestedEncodedStrings(Dictionary<string, object> values, string prefix, string nestedPrefix, string blankItemId)
	{
	}

	private void RebuildNestedEncodedLongs(Dictionary<string, object> values, string prefix, string nestedPrefix)
	{
	}

	private List<string> FindEncodedItemPrefixes(Dictionary<string, object> values)
	{
		return null;
	}

	private string GetEncodedItemId(Dictionary<string, object> values, string prefix)
	{
		return null;
	}

	private int GetStoredSmallInt(Dictionary<string, object> values, string key)
	{
		return 0;
	}

	private short GetStoredShort(Dictionary<string, object> values, string key)
	{
		return 0;
	}

	private int GetStoredInt(Dictionary<string, object> values, string key)
	{
		return 0;
	}

	private string GetStoredString(Dictionary<string, object> values, string key)
	{
		return null;
	}

	private bool TryGetNestedItemPrefix(string key, out string nestedPrefix)
	{
		nestedPrefix = null;
		return false;
	}

	private void ReplaceEncodedItemWithBlank(Dictionary<string, object> values, string prefix, string blankItemId)
	{
	}

	private string EscapeCloudText(string value)
	{
		return null;
	}

	private bool IsPaintingByteStorageKey(string key)
	{
		return false;
	}

	private void ApplyWorldDistance(SaveCandidate file)
	{
	}

	private float GetInitialDistance(SaveCandidate file)
	{
		return 0f;
	}

	private string BuildProgressText(ScanReport report, int scanned, int total, SaveCandidate current)
	{
		return null;
	}

	private string BuildFinalReport(ScanReport report, List<SaveCandidate> files)
	{
		return null;
	}

	private string BuildScanErrorMessage(ScanReport report)
	{
		return null;
	}

	private List<CloudPlayerPrefEntry> ReadPlayerPrefsForCloudSave(bool includeBlacklisted = false)
	{
		return null;
	}

	private void RemoveBlacklistedCloudPlayerPrefs(List<CloudPlayerPrefEntry> entries)
	{
	}

	private List<CloudPlayerPrefEntry> GetBlacklistedCloudPlayerPrefs(List<CloudPlayerPrefEntry> entries)
	{
		return null;
	}

	private bool IsCloudPlayerPrefBlacklistedKey(string key)
	{
		return false;
	}

	private static int ComparePlayerPrefEntries(CloudPlayerPrefEntry left, CloudPlayerPrefEntry right)
	{
		return 0;
	}

	private static void AddPlayerPrefsCandidatePath(List<string> candidateFiles, string sharedPrefsDirectory, string fileName)
	{
	}

	private static string GetAndroidSharedPrefsDirectory()
	{
		return null;
	}

	private static string GetAndroidPackageName()
	{
		return null;
	}

	private static List<CloudPlayerPrefEntry> TryParseAndroidPlayerPrefsXml(string xmlPath)
	{
		return null;
	}

	private static List<CloudPlayerPrefEntry> ReadMergedAndroidPlayerPrefsEntries(List<string> candidateFiles, string packageName, bool mergeByRawKey)
	{
		return null;
	}

	private static List<CloudPlayerPrefEntry> MergeAndroidPlayerPrefsEntries(List<string> candidateFiles, bool mergeByRawKey)
	{
		return null;
	}

	private static void EnsureRawCloudPlayerPrefFields(List<CloudPlayerPrefEntry> entries)
	{
	}

	private static void NormalizeCloudPlayerPrefKeys(List<CloudPlayerPrefEntry> entries)
	{
	}

	private static string DecodePercentEncodedCloudPrefKey(string key)
	{
		return null;
	}

	private static string DecodePercentEncodedCloudPrefValue(string value)
	{
		return null;
	}

	private static string DecodePercentEncodedCloudPrefText(string value, string valueKind, int maxDecodePasses)
	{
		return null;
	}

	private static bool LooksPercentEncoded(string value)
	{
		return false;
	}

	private static bool IsHexChar(char c)
	{
		return false;
	}

	private byte[] BuildCloudArchive(List<SaveCandidate> files, ScanReport report, DateTime savedAtUtc)
	{
		return null;
	}

	private byte[] BuildCloudArchive(List<SaveCandidate> files, ScanReport report, DateTime savedAtUtc, CloudArchiveKind archiveKind)
	{
		return null;
	}

	private byte[] BuildPreparedFileBytes(SaveCandidate file, ScanReport report)
	{
		return null;
	}

	private byte[] BuildPreparedFileBytes(SaveCandidate file, ScanReport report, CloudArchiveKind archiveKind)
	{
		return null;
	}

	private byte[] BuildSlotGeneralCloudSaveBytes(byte[] bytes)
	{
		return null;
	}

	private byte[] BuildSlotGeneralCloudRestoreBytes(byte[] cloudBytes, byte[] localBytes)
	{
		return null;
	}

	private void RemoveCloudSlotGeneralBlacklistedValues(SingleFile file)
	{
	}

	private void CopyCloudSlotGeneralBlacklistedValues(SingleFile source, SingleFile destination)
	{
	}

	private bool IsCloudSlotGeneralBlacklistedKey(string key)
	{
		return false;
	}

	private bool IsSlotGeneralCloudRelativePath(string relativePath)
	{
		return false;
	}

	private string GetCloudPayloadMagic(CloudArchiveKind archiveKind)
	{
		return null;
	}

	private string BuildCloudSaveDescription(ScanReport report, int payloadBytes, DateTime savedAtUtc)
	{
		return null;
	}

	private string BuildCloudSaveDescription(ScanReport report, int payloadBytes, DateTime savedAtUtc, CloudArchiveKind archiveKind)
	{
		return null;
	}

	private CloudArchive ReadCloudArchive(byte[] bytes)
	{
		return null;
	}

	private CloudArchive ReadCloudArchive(byte[] bytes, CloudArchiveKind archiveKind)
	{
		return null;
	}

	private bool IsSafeCloudRelativePath(string relativePath)
	{
		return false;
	}

	private bool IsSafeCloudRelativePath(string relativePath, CloudArchiveKind archiveKind)
	{
		return false;
	}

	private int GetMaxCloudArchiveFileCount(CloudArchiveKind archiveKind)
	{
		return 0;
	}

	private bool IsValidCloudArchiveFileLength(int length, CloudArchiveKind archiveKind)
	{
		return false;
	}

	private bool IsFullCloudRelativePath(string normalizedRelativePath)
	{
		return false;
	}

	private void RestoreCloudArchive(CloudArchive archive)
	{
	}

	private void RestoreFullCloudArchive(CloudArchive archive)
	{
	}

	private void RestoreBackupFiles(string root, string backupRoot, List<string> restorePaths)
	{
	}

	private void RestoreCloudPlayerPrefs(List<CloudPlayerPrefEntry> prefs, bool preserveBlacklistedPrefs)
	{
	}

	private void RestoreCloudPlayerPrefEntry(CloudPlayerPrefEntry entry, string restoredKey)
	{
	}

	private static bool IsCloudPrefTruthy(string value)
	{
		return false;
	}

	private static int ParseCloudPrefIntSafe(string value)
	{
		return 0;
	}

	private void DeleteDirectoryIfExists(string path)
	{
	}

	private void CopyDirectory(string sourceDirectory, string destinationDirectory)
	{
	}

	private string[] GetLiteCloudSaveRelativePaths()
	{
		return null;
	}

	private string[] GetFullCloudSaveFolderNames()
	{
		return null;
	}

	private string GetSaveRoot()
	{
		return null;
	}

	private string GetCloudSaveTimestampDisplay(byte[] cloudSaveBytes, DateTime fallbackUtc)
	{
		return null;
	}

	private string GetCloudSaveTimestampDisplay(byte[] cloudSaveBytes, DateTime fallbackUtc, CloudArchiveKind archiveKind)
	{
		return null;
	}

	private string BuildPercentText(string message, float percent)
	{
		return null;
	}

	private string BuildCloudLoadPercentText(string message, float percent)
	{
		return null;
	}

	private string GetCloudSaveProviderDisplayName()
	{
		return null;
	}

	private string GetCloudSaveCooldownMessage()
	{
		return null;
	}

	private string GetCloudLoadCooldownMessage()
	{
		return null;
	}

	private TimeSpan GetRemainingCooldown(string key, TimeSpan duration)
	{
		return default;
	}

	private void WriteLastCloudSaveTime(DateTime utc)
	{
	}

	private void WriteLastSuccessfulCloudLoadTime(DateTime utc)
	{
	}

	private void WriteLastFailedCloudLoadTime(DateTime utc)
	{
	}

	private void EnsureUi()
	{
	}

	private void HideAllSplashes()
	{
	}

	private void ShowStyleChoice()
	{
	}

	private void SetStyleChoiceText()
	{
	}

	private void ApplyFullChoiceAvailability()
	{
	}

	private bool CanUseFullCloudSave()
	{
		return false;
	}

	private void ShowLoading(string text)
	{
	}

	private void ShowMessage(string text, bool returnToStyleChoice = false)
	{
	}

	private void ShowActionMessage(string text, Action okayAction, Action backAction)
	{
	}

	private void ShowNoButtonMessage(string text)
	{
	}

	private void ShowYesNo(string text, Action yesAction, Action noAction, string yesText = "YES", string noText = "NO")
	{
	}

	private void SetMenuBackButtonVisible(bool visible)
	{
	}

	private void SetMessageOkayButtonText(string text)
	{
	}

	private void ClearPromptActions()
	{
	}

	private static string FormatBytes(long bytes)
	{
		return null;
	}

	private static string MakeDisplayPath(string path)
	{
		return null;
	}

	private bool CanContainInventoryItems(SaveKind kind)
	{
		return false;
	}

	private bool IsKnownFixedName(string name, string[] lightFixed, string[] limitedHeavy)
	{
		return false;
	}

	private SaveKind GetDynamicKind(string name)
	{
		return SaveKind.Unknown;
	}

	private bool TryParseClumpedChunkFile(string name, out int clumpX, out int clumpZ)
	{
		clumpX = default;
		clumpZ = default;
		return false;
	}

	private bool TryParseClumpedId(string name, string prefix, out int id)
	{
		id = default;
		return false;
	}

	private bool TryParseMapCoordinates(string name, out int x, out int z)
	{
		x = default;
		z = default;
		return false;
	}

	private bool TryParseShackIdFromCaveData(string name, out int shackId)
	{
		shackId = default;
		return false;
	}

	private bool TryParseChunkSegment(string segment, out string zone, out int x, out int z)
	{
		zone = null;
		x = default;
		z = default;
		return false;
	}

	private bool TryDecodeIntChars(string encoded, out int result)
	{
		result = default;
		return false;
	}

	private static float Distance(int x, int z)
	{
		return 0f;
	}

	private static void SortByStablePath(List<SaveCandidate> files)
	{
	}

	private static int ComparePath(SaveCandidate a, SaveCandidate b)
	{
		return 0;
	}

	private static int CompareDistanceThenPath(SaveCandidate a, SaveCandidate b)
	{
		return 0;
	}

	private static int CompareStageThenDistanceThenPath(SaveCandidate a, SaveCandidate b)
	{
		return 0;
	}

	public void ClickedLiteSave()
	{
	}

	public void ClickedFullSave()
	{
	}

	private void ClickedLiteLoad()
	{
	}

	private void ClickedFullLoad()
	{
	}

	public void PressYes()
	{
	}

	public void PressNo()
	{
	}
}
