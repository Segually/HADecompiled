using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using GooglePlayGames;
using UnityEngine;

public class GameServicesControl : MonoBehaviour
{
	private enum SignInAttemptSource
	{
		None = 0,
		Startup = 1,
		FeatureRequest = 2
	}

	public class CloudSaveWriteResult
	{
		public bool success;

		public string error_message;
	}

	public sealed class CloudSaveReadResult : CloudSaveWriteResult
	{
		public bool no_save_found;

		public byte[] cloud_save_bytes;

		public DateTime last_modified_utc;
	}

	public static GameServicesControl Instance;

	private bool googlePlayGamesStartupAttemptStarted;

	private bool googlePlayGamesSignInInProgress;

	private bool googlePlayGamesPendingAchievementSyncRunning;

	private SignInAttemptSource googlePlayGamesSignInSource;

	private readonly List<Action<string>> googlePlayGamesSignInCallbacks = new List<Action<string>>();

	private const string googlePlayGamesAchievementSyncedPrefix = "gpgs_achievement_synced_";

	private const string googlePlayGamesAchievementPendingPrefix = "gpgs_achievement_pending_";

	private const string googlePlayGamesPendingAchievementCountKey = "gpgs_pending_achievement_count";

	private const string googlePlayGamesAchievementMigrationCompleteKey = "gpgs_achievement_migration_v1_complete";

	private static readonly Dictionary<string, string> googlePlayGamesAchievementIds = new Dictionary<string, string>
	{
		{ "Home Sweet Home", "CgkI7aPb66UWEAIQAQ" },
		{ "Living With Style!", "CgkI7aPb66UWEAIQAg" },
		{ "Your Royal Highness", "CgkI7aPb66UWEAIQDg" },
		{ "Better, Faster, Stronger", "CgkI7aPb66UWEAIQCA" },
		{ "Mighty Creature", "CgkI7aPb66UWEAIQAw" },
		{ "Survival of the Fittest", "CgkI7aPb66UWEAIQBQ" },
		{ "King of the Wild", "CgkI7aPb66UWEAIQBw" },
		{ "Ultimate Species", "CgkI7aPb66UWEAIQBg" },
		{ "You're A Wizard!", "CgkI7aPb66UWEAIQBA" },
		{ "Skillmaster", "CgkI7aPb66UWEAIQDQ" },
		{ "Jack of All Trades", "CgkI7aPb66UWEAIQCw" },
		{ "Carnivore", "CgkI7aPb66UWEAIQCQ" },
		{ "Apex Predator", "CgkI7aPb66UWEAIQCg" },
		{ "The Mighty Hunt", "CgkI7aPb66UWEAIQDA" },
		{ "Pure Precision", "CgkI7aPb66UWEAIQDw" },
		{ "Fast Tapper", "CgkI7aPb66UWEAIQEA" }
	};

	private bool initHasRun;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			UnityEngine.Object.Destroy(gameObject);
			return;
		}
		Instance = this;
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	public static GameServicesControl GetOrCreate()
	{
		if (Instance != null)
		{
			return Instance;
		}
		return new GameObject("GameServicesControl").AddComponent<GameServicesControl>();
	}

	public void Init()
	{
		if (!initHasRun)
		{
			initHasRun = true;
			StartGooglePlayGamesStartupAuthentication();
			if (NeedsGooglePlayGamesAchievementMigration())
			{
				BackfillUnsyncedGooglePlayGamesAchievements();
			}
		}
	}

	public bool IsCloudSaveServiceSignedIn()
	{
		// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
		// return PlayGamesPlatform.Instance.IsAuthenticated();
		return IsGooglePlayGamesSignedIn();
	}

	public void EnsureCloudSaveServiceSignedIn(Action<string> onComplete)
	{
		EnsureGooglePlayGamesSignedIn(onComplete);
	}

	public void TryUnlockPlatformAchievement(string localAchievementKey)
	{
		HandleLocalAchievementUnlockedForGooglePlayGames(localAchievementKey);
	}

	public bool ShouldSuppressLocalAchievementNotification(string localAchievementKey)
	{
		// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
		// return PlayGamesPlatform.Instance.IsAuthenticated();
		return IsGooglePlayGamesSignedIn();
	}

	public void TrySyncPendingPlatformAchievements()
	{
		TryStartGooglePlayGamesAchievementSync();
	}

	public void TryMigratePendingPlatformAchievementsAtStartup()
	{
		TryMigrateGooglePlayGamesAchievements();
	}

	public IEnumerator SaveCloudData(string saveFileName, byte[] cloudSaveBytes, string description, Action<CloudSaveWriteResult> onComplete)
	{
		CloudSaveWriteResult result = new CloudSaveWriteResult();
		ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
		ISavedGameMetadata openMetadata = null;
		bool openComplete = false;
		SavedGameRequestStatus openStatus = SavedGameRequestStatus.InternalError;
		savedGameClient.OpenWithAutomaticConflictResolution(saveFileName, DataSource.ReadNetworkOnly, ConflictResolutionStrategy.UseMostRecentlySaved, delegate(SavedGameRequestStatus status, ISavedGameMetadata metadata)
		{
			openMetadata = metadata;
			openStatus = status;
			openComplete = true;
		});
		while (!openComplete)
		{
			yield return null;
		}
		if (openStatus != SavedGameRequestStatus.Success || openMetadata == null)
		{
			result.error_message = openStatus.ToString();
			if (onComplete != null)
			{
				onComplete(result);
			}
			yield break;
		}
		bool commitComplete = false;
		SavedGameRequestStatus commitStatus = SavedGameRequestStatus.InternalError;
		SavedGameMetadataUpdate updateForMetadata = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription(description).Build();
		savedGameClient.CommitUpdate(openMetadata, updateForMetadata, cloudSaveBytes, delegate(SavedGameRequestStatus status, ISavedGameMetadata metadata)
		{
			commitStatus = status;
			commitComplete = true;
		});
		while (!commitComplete)
		{
			yield return null;
		}
		if (commitStatus == SavedGameRequestStatus.Success)
		{
			result.success = true;
		}
		else
		{
			result.error_message = commitStatus.ToString();
		}
		if (onComplete != null)
		{
			onComplete(result);
		}
	}

	public IEnumerator LoadCloudData(string saveFileName, Action<CloudSaveReadResult> onComplete)
	{
		CloudSaveReadResult result = new CloudSaveReadResult();
		ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
		List<ISavedGameMetadata> fetchedMetadata = null;
		bool fetchComplete = false;
		SavedGameRequestStatus fetchStatus = SavedGameRequestStatus.InternalError;
		savedGameClient.FetchAllSavedGames(DataSource.ReadNetworkOnly, delegate(SavedGameRequestStatus status, List<ISavedGameMetadata> metadata)
		{
			fetchedMetadata = metadata;
			fetchStatus = status;
			fetchComplete = true;
		});
		while (!fetchComplete)
		{
			yield return null;
		}
		if (fetchStatus != SavedGameRequestStatus.Success)
		{
			result.error_message = fetchStatus.ToString();
			if (onComplete != null)
			{
				onComplete(result);
			}
			yield break;
		}
		ISavedGameMetadata foundMetadata = null;
		for (int i = 0; i < fetchedMetadata.Count; i++)
		{
			if (fetchedMetadata[i] != null && string.Equals(fetchedMetadata[i].Filename, saveFileName, StringComparison.Ordinal))
			{
				foundMetadata = fetchedMetadata[i];
				break;
			}
		}
		if (foundMetadata == null)
		{
			result.no_save_found = true;
			if (onComplete != null)
			{
				onComplete(result);
			}
			yield break;
		}
		ISavedGameMetadata openMetadata = null;
		bool openComplete = false;
		SavedGameRequestStatus openStatus = SavedGameRequestStatus.InternalError;
		savedGameClient.OpenWithAutomaticConflictResolution(foundMetadata.Filename, DataSource.ReadNetworkOnly, ConflictResolutionStrategy.UseMostRecentlySaved, delegate(SavedGameRequestStatus status, ISavedGameMetadata metadata)
		{
			openMetadata = metadata;
			openStatus = status;
			openComplete = true;
		});
		while (!openComplete)
		{
			yield return null;
		}
		if (openStatus != SavedGameRequestStatus.Success || openMetadata == null)
		{
			result.error_message = openStatus.ToString();
			if (onComplete != null)
			{
				onComplete(result);
			}
			yield break;
		}
		byte[] cloudSaveBytes = null;
		bool readComplete = false;
		SavedGameRequestStatus readStatus = SavedGameRequestStatus.InternalError;
		savedGameClient.ReadBinaryData(openMetadata, delegate(SavedGameRequestStatus status, byte[] data)
		{
			cloudSaveBytes = data;
			readStatus = status;
			readComplete = true;
		});
		while (!readComplete)
		{
			yield return null;
		}
		if (readStatus != SavedGameRequestStatus.Success)
		{
			result.error_message = readStatus.ToString();
		}
		else if (cloudSaveBytes == null || cloudSaveBytes.Length == 0)
		{
			result.no_save_found = true;
		}
		else
		{
			result.cloud_save_bytes = cloudSaveBytes;
			result.success = true;
			result.last_modified_utc = openMetadata.LastModifiedTimestamp;
		}
		if (onComplete != null)
		{
			onComplete(result);
		}
	}

	private void AttemptStartupSignIn()
	{
		StartGooglePlayGamesStartupAuthentication();
	}

	private void HandleLocalAchievementUnlockedForGooglePlayGames(string localAchievementKey)
	{
		if (string.IsNullOrEmpty(localAchievementKey) || IsGooglePlayGamesAchievementSynced(localAchievementKey))
		{
			return;
		}
		// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
		// if (PlayGamesPlatform.Instance.IsAuthenticated())
		if (IsGooglePlayGamesSignedIn())
		{
			ReportGooglePlayGamesAchievementUnlock(localAchievementKey);
		}
		else
		{
			MarkGooglePlayGamesAchievementPending(localAchievementKey);
		}
	}

	private void ReportGooglePlayGamesAchievementUnlock(string localAchievementKey)
	{
		PlayGamesPlatform instance = PlayGamesPlatform.Instance;
		// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
		// if (!instance.IsAuthenticated())
		if (instance == null || !instance.IsAuthenticated())
		{
			MarkGooglePlayGamesAchievementPending(localAchievementKey);
			return;
		}
		string googlePlayGamesAchievementId;
		if (!googlePlayGamesAchievementIds.TryGetValue(localAchievementKey, out googlePlayGamesAchievementId))
		{
			Debug.LogWarning("No Google Play Games achievement mapping found for local achievement key: " + localAchievementKey);
			return;
		}
		instance.ReportProgress(googlePlayGamesAchievementId, 100.0, delegate(bool success)
		{
			if (success)
			{
				MarkGooglePlayGamesAchievementSynced(localAchievementKey);
				return;
			}
			MarkGooglePlayGamesAchievementPending(localAchievementKey);
			Debug.LogWarning("Google Play Games achievement unlock failed. Local key: " + localAchievementKey + ", GPGS ID: " + googlePlayGamesAchievementId);
		});
	}

	private bool IsGooglePlayGamesAchievementSynced(string localAchievementKey)
	{
		return PlayerPrefs.GetInt("gpgs_achievement_synced_" + localAchievementKey) == 1;
	}

	private bool IsGooglePlayGamesAchievementPending(string localAchievementKey)
	{
		return PlayerPrefs.GetInt("gpgs_achievement_pending_" + localAchievementKey) == 1;
	}

	private void MarkGooglePlayGamesAchievementPending(string localAchievementKey)
	{
		if (!string.IsNullOrEmpty(localAchievementKey) && !IsGooglePlayGamesAchievementSynced(localAchievementKey) && !IsGooglePlayGamesAchievementPending(localAchievementKey))
		{
			PlayerPrefs.SetInt("gpgs_achievement_pending_" + localAchievementKey, 1);
			PlayerPrefs.SetInt("gpgs_pending_achievement_count", PlayerPrefs.GetInt("gpgs_pending_achievement_count") + 1);
		}
	}

	private void MarkGooglePlayGamesAchievementSynced(string localAchievementKey)
	{
		if (!string.IsNullOrEmpty(localAchievementKey))
		{
			bool flag = IsGooglePlayGamesAchievementPending(localAchievementKey);
			PlayerPrefs.SetInt("gpgs_achievement_synced_" + localAchievementKey, 1);
			if (flag)
			{
				PlayerPrefs.DeleteKey("gpgs_achievement_pending_" + localAchievementKey);
				PlayerPrefs.SetInt("gpgs_pending_achievement_count", Mathf.Max(0, PlayerPrefs.GetInt("gpgs_pending_achievement_count") - 1));
			}
		}
	}

	private bool HasPendingGooglePlayGamesAchievementSync()
	{
		return PlayerPrefs.GetInt("gpgs_pending_achievement_count") > 0;
	}

	private bool NeedsGooglePlayGamesAchievementMigration()
	{
		return PlayerPrefs.GetInt("gpgs_achievement_migration_v1_complete") != 1;
	}

	private void TryMigrateGooglePlayGamesAchievements()
	{
		if (NeedsGooglePlayGamesAchievementMigration())
		{
			BackfillUnsyncedGooglePlayGamesAchievements();
		}
	}

	private void TryStartGooglePlayGamesAchievementSync()
	{
		// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
		// if (!googlePlayGamesPendingAchievementSyncRunning && PlayGamesPlatform.Instance.IsAuthenticated() && HasPendingGooglePlayGamesAchievementSync())
		if (!googlePlayGamesPendingAchievementSyncRunning && IsGooglePlayGamesSignedIn() && HasPendingGooglePlayGamesAchievementSync())
		{
			StartCoroutine(SyncPendingGooglePlayGamesAchievements());
		}
	}

	private void BackfillUnsyncedGooglePlayGamesAchievements()
	{
		if (AchievesControl.Instance == null || PlayerData.Instance == null)
		{
			return;
		}
		for (int i = 0; i < AchievesControl.Instance.all_achivements.Length; i++)
		{
			string name = AchievesControl.Instance.all_achivements[i].name;
			if (!string.IsNullOrEmpty(name) && PlayerData.Instance.GetGlobalShort("achieve_" + name) == 1 && !IsGooglePlayGamesAchievementSynced(name))
			{
				MarkGooglePlayGamesAchievementPending(name);
			}
		}
		PlayerPrefs.SetInt("gpgs_achievement_migration_v1_complete", 1);
	}

	private IEnumerator SyncPendingGooglePlayGamesAchievements()
	{
		googlePlayGamesPendingAchievementSyncRunning = true;
		if (AchievesControl.Instance == null)
		{
			googlePlayGamesPendingAchievementSyncRunning = false;
			yield break;
		}
		int queuedCount = 0;
		for (int i = 0; i < AchievesControl.Instance.all_achivements.Length; i++)
		{
			string name = AchievesControl.Instance.all_achivements[i].name;
			if (!string.IsNullOrEmpty(name) && IsGooglePlayGamesAchievementPending(name))
			{
				ReportGooglePlayGamesAchievementUnlock(name);
				queuedCount++;
				if ((queuedCount & 3) == 0)
				{
					yield return null;
				}
			}
		}
		googlePlayGamesPendingAchievementSyncRunning = false;
	}

	// Added because the placeholder Google.Play.Games.dll returns a null Instance, which crashed menu setup.
	// The shipped game has the real plugin and no such helper: it likely calls this directly wherever this is used.
	// PlayGamesPlatform.Instance.IsAuthenticated()
	private static bool IsGooglePlayGamesSignedIn()
	{
		return PlayGamesPlatform.Instance != null && PlayGamesPlatform.Instance.IsAuthenticated();
	}

	private void EnsureGooglePlayGamesSignedIn(Action<string> onComplete)
	{
		// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
		// if (PlayGamesPlatform.Instance.IsAuthenticated())
		if (IsGooglePlayGamesSignedIn())
		{
			if (onComplete != null)
			{
				onComplete("Success");
			}
			return;
		}
		if (onComplete != null)
		{
			googlePlayGamesSignInCallbacks.Add(onComplete);
		}
		if (!googlePlayGamesSignInInProgress)
		{
			StartGooglePlayGamesManualAuthentication();
		}
	}

	private void StartGooglePlayGamesStartupAuthentication()
	{
		if (!googlePlayGamesStartupAttemptStarted)
		{
			googlePlayGamesStartupAttemptStarted = true;
			PlayGamesPlatform instance = PlayGamesPlatform.Instance;
			// Changed to cope with the placeholder plugin's null Instance. The commented-out line below is how it likely looks in the shipped game.
			// if (!instance.IsAuthenticated())
			if (instance != null && !instance.IsAuthenticated())
			{
				googlePlayGamesSignInInProgress = true;
				googlePlayGamesSignInSource = SignInAttemptSource.Startup;
				instance.Authenticate(HandleGooglePlayGamesAuthenticationResult);
			}
		}
	}

	private void StartGooglePlayGamesManualAuthentication()
	{
		PlayGamesPlatform instance = PlayGamesPlatform.Instance;
		// Added: with the placeholder plugin there is nothing to sign in to, so report failure. The shipped game likely
		// has no such check and goes straight on, as the commented-out line below shows.
		// googlePlayGamesSignInInProgress = true;
		if (instance == null)
		{
			CompleteGooglePlayGamesAuthentication("InternalError");
			return;
		}
		googlePlayGamesSignInInProgress = true;
		googlePlayGamesSignInSource = SignInAttemptSource.FeatureRequest;
		instance.ManuallyAuthenticate(HandleGooglePlayGamesAuthenticationResult);
	}

	private void HandleGooglePlayGamesAuthenticationResult(SignInStatus status)
	{
		SignInAttemptSource signInAttemptSource = googlePlayGamesSignInSource;
		googlePlayGamesSignInInProgress = false;
		googlePlayGamesSignInSource = SignInAttemptSource.None;
		if (status == SignInStatus.Success)
		{
			CompleteGooglePlayGamesAuthentication("Success");
		}
		else if (signInAttemptSource == SignInAttemptSource.Startup && googlePlayGamesSignInCallbacks.Count > 0)
		{
			StartGooglePlayGamesManualAuthentication();
		}
		else
		{
			Debug.LogWarning("Google Play Games sign-in failed with status: " + status.ToString());
			CompleteGooglePlayGamesAuthentication(status.ToString());
		}
	}

	private void CompleteGooglePlayGamesAuthentication(string status)
	{
		List<Action<string>> list = new List<Action<string>>(googlePlayGamesSignInCallbacks);
		googlePlayGamesSignInCallbacks.Clear();
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
			{
				list[i](status);
			}
		}
	}

	private IEnumerator WaitForTaskCompletion(Task task)
	{
		while (!task.IsCompleted)
		{
			yield return null;
		}
	}

	private bool DidTaskFail(Task task)
	{
		if (task == null || task.IsCanceled)
		{
			return true;
		}
		return task.IsFaulted;
	}

	private string GetCloudSaveTaskError(Task task)
	{
		if (task != null)
		{
			if (task.IsCanceled)
			{
				return "Operation canceled";
			}
			if (task.Exception != null)
			{
				return GetCloudSaveExceptionMessage(task.Exception);
			}
		}
		return "Unknown error";
	}

	private string GetCloudSaveExceptionMessage(Exception exception)
	{
		if (exception == null)
		{
			return "Unknown error";
		}
		AggregateException ex = exception as AggregateException;
		if (ex != null)
		{
			AggregateException ex2 = ex.Flatten();
			if (ex2.InnerExceptions != null && ex2.InnerExceptions.Count > 0)
			{
				return GetCloudSaveExceptionMessage(ex2.InnerExceptions[0]);
			}
		}
		if (exception.InnerException != null)
		{
			return GetCloudSaveExceptionMessage(exception.InnerException);
		}
		if (!string.IsNullOrWhiteSpace(exception.Message))
		{
			return exception.Message;
		}
		return exception.GetType().Name;
	}
}
