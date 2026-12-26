using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using GooglePlayGames.BasicApi;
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

	private readonly List<Action<string>> googlePlayGamesSignInCallbacks;

	private const string googlePlayGamesAchievementSyncedPrefix = "gpgs_achievement_synced_";

	private const string googlePlayGamesAchievementPendingPrefix = "gpgs_achievement_pending_";

	private const string googlePlayGamesPendingAchievementCountKey = "gpgs_pending_achievement_count";

	private const string googlePlayGamesAchievementMigrationCompleteKey = "gpgs_achievement_migration_v1_complete";

	private static readonly Dictionary<string, string> googlePlayGamesAchievementIds;

	private bool initHasRun;

	private void Awake()
	{
	}

	private void OnDestroy()
	{
	}

	public static GameServicesControl GetOrCreate()
	{
		return null;
	}

	public void Init()
	{
	}

	public bool IsCloudSaveServiceSignedIn()
	{
		return false;
	}

	public void EnsureCloudSaveServiceSignedIn(Action<string> onComplete)
	{
	}

	public void TryUnlockPlatformAchievement(string localAchievementKey)
	{
	}

	public bool ShouldSuppressLocalAchievementNotification(string localAchievementKey)
	{
		return false;
	}

	public void TrySyncPendingPlatformAchievements()
	{
	}

	public void TryMigratePendingPlatformAchievementsAtStartup()
	{
	}

	public IEnumerator SaveCloudData(string saveFileName, byte[] cloudSaveBytes, string description, Action<CloudSaveWriteResult> onComplete)
	{
		return null;
	}

	public IEnumerator LoadCloudData(string saveFileName, Action<CloudSaveReadResult> onComplete)
	{
		return null;
	}

	private void AttemptStartupSignIn()
	{
	}

	private void HandleLocalAchievementUnlockedForGooglePlayGames(string localAchievementKey)
	{
	}

	private void ReportGooglePlayGamesAchievementUnlock(string localAchievementKey)
	{
	}

	private bool IsGooglePlayGamesAchievementSynced(string localAchievementKey)
	{
		return false;
	}

	private bool IsGooglePlayGamesAchievementPending(string localAchievementKey)
	{
		return false;
	}

	private void MarkGooglePlayGamesAchievementPending(string localAchievementKey)
	{
	}

	private void MarkGooglePlayGamesAchievementSynced(string localAchievementKey)
	{
	}

	private bool HasPendingGooglePlayGamesAchievementSync()
	{
		return false;
	}

	private bool NeedsGooglePlayGamesAchievementMigration()
	{
		return false;
	}

	private void TryMigrateGooglePlayGamesAchievements()
	{
	}

	private void TryStartGooglePlayGamesAchievementSync()
	{
	}

	private void BackfillUnsyncedGooglePlayGamesAchievements()
	{
	}

	private IEnumerator SyncPendingGooglePlayGamesAchievements()
	{
		return null;
	}

	private void EnsureGooglePlayGamesSignedIn(Action<string> onComplete)
	{
	}

	private void StartGooglePlayGamesStartupAuthentication()
	{
	}

	private void StartGooglePlayGamesManualAuthentication()
	{
	}

	private void HandleGooglePlayGamesAuthenticationResult(SignInStatus status)
	{
	}

	private void CompleteGooglePlayGamesAuthentication(string status)
	{
	}

	private IEnumerator WaitForTaskCompletion(Task task)
	{
		return null;
	}

	private bool DidTaskFail(Task task)
	{
		return false;
	}

	private string GetCloudSaveTaskError(Task task)
	{
		return null;
	}

	private string GetCloudSaveExceptionMessage(Exception exception)
	{
		return null;
	}
}
