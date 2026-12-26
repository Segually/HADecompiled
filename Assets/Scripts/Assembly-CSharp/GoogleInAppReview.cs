using System;
using UnityEngine;

public static class GoogleInAppReview
{
	public enum Verbosity
	{
		Silent = 0,
		Normal = 1,
		Verbose = 2
	}

	private class OnCompleteListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject> _onComplete;

		public OnCompleteListenerProxy(Action<AndroidJavaObject> onComplete)
			: base("com.google.android.gms.tasks.OnCompleteListener")
		{
			_onComplete = onComplete;
		}

		private void onComplete(AndroidJavaObject task)
		{
			if (_onComplete != null)
			{
				_onComplete(task);
			}
		}
	}

	public static Verbosity LogVerbosity = Verbosity.Normal;

	private static void Log(string msg)
	{
		Debug.Log("[InAppReview] " + msg);
	}

	private static void LogV(string msg)
	{
		Debug.Log("[InAppReview] " + msg);
	}

	private static void Warn(string msg)
	{
		Debug.Log("[InAppReview] " + msg);
	}

	private static void ErrorLog(string msg)
	{
		Debug.Log("[InAppReview] " + msg);
	}

	public static void RequestReview(Action<bool, string> done = null)
	{
		try
		{
			if (Application.platform != RuntimePlatform.Android)
			{
				Warn("Not running on Android. No-op.");
				if (done != null)
				{
					done(false, "Not Android");
				}
				return;
			}
			AndroidJavaObject activity;
			if (!TryGetActivity(out activity))
			{
				ErrorLog("Unable to get UnityPlayer.currentActivity.");
				if (done != null)
				{
					done(false, "No activity");
				}
				return;
			}
			string text = activity.Call<string>("getPackageName", new object[0]);
			bool flag = HasPlayStore(activity);
			string installerPackageName = GetInstallerPackageName(activity, text);
			Log(string.Format("Starting review flow. pkg={0}, installer={1}, hasPlayStore={2}", text, installerPackageName, flag));
			if (!flag)
			{
				Warn("Google Play Store not detected. Review UI cannot be shown on non-Play devices.");
			}
			if (!IsLikelyFromPlay(installerPackageName))
			{
				Log("App does not appear to be installed from Play. Review UI is unlikely to be offered.");
			}
			activity.Call("runOnUiThread", new object[1]
			{
				new AndroidJavaRunnable(delegate
				{
					try
					{
						AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory");
						AndroidJavaObject reviewManager = androidJavaClass.CallStatic<AndroidJavaObject>("create", new object[1] { activity });
						LogV("Calling requestReviewFlow()\u2026");
						AndroidJavaObject androidJavaObject = reviewManager.Call<AndroidJavaObject>("requestReviewFlow", new object[0]);
						androidJavaObject.Call<AndroidJavaObject>("addOnCompleteListener", new object[1]
						{
							new OnCompleteListenerProxy(delegate(AndroidJavaObject task)
							{
								OnRequestReviewFlowDone(task, activity, reviewManager, done);
							})
						});
					}
					catch (Exception ex)
					{
						ErrorLog("Failed to create ReviewManager: " + ex);
						if (done != null)
						{
							done(false, "ReviewManagerFactory error");
						}
					}
				})
			});
		}
		catch (Exception ex2)
		{
			ErrorLog("Unhandled exception starting review flow: " + ex2);
			if (done != null)
			{
				done(false, "Unhandled exception");
			}
		}
	}

	private static void OnRequestReviewFlowDone(AndroidJavaObject task, AndroidJavaObject activity, AndroidJavaObject reviewManager, Action<bool, string> done)
	{
		try
		{
			if (!task.Call<bool>("isSuccessful", new object[0]))
			{
				string text = JavaExceptionToString(task.Call<AndroidJavaObject>("getException", new object[0]));
				Warn("requestReviewFlow failed. " + text);
				if (done != null)
				{
					done(false, "requestReviewFlow: " + text);
				}
				return;
			}
			LogV("requestReviewFlow succeeded. Getting ReviewInfo\u2026");
			AndroidJavaObject androidJavaObject = task.Call<AndroidJavaObject>("getResult", new object[0]);
			if (androidJavaObject == null)
			{
				Warn("ReviewInfo was null after success (unexpected).");
				if (done != null)
				{
					done(false, "ReviewInfo null");
				}
				return;
			}
			LogV("Launching review flow\u2026");
			AndroidJavaObject androidJavaObject2 = reviewManager.Call<AndroidJavaObject>("launchReviewFlow", new object[2] { activity, androidJavaObject });
			androidJavaObject2.Call<AndroidJavaObject>("addOnCompleteListener", new object[1]
			{
				new OnCompleteListenerProxy(delegate(AndroidJavaObject launch)
				{
					OnLaunchReviewFlowDone(launch, done);
				})
			});
		}
		catch (Exception ex)
		{
			ErrorLog("Exception while handling requestReviewFlow completion: " + ex);
			if (done != null)
			{
				done(false, "requestReviewFlow handler exception");
			}
		}
	}

	private static void OnLaunchReviewFlowDone(AndroidJavaObject launch, Action<bool, string> done)
	{
		try
		{
			if (!launch.Call<bool>("isSuccessful", new object[0]))
			{
				string text = JavaExceptionToString(launch.Call<AndroidJavaObject>("getException", new object[0]));
				Warn("launchReviewFlow completed with failure. " + text);
				if (done != null)
				{
					done(false, "launchReviewFlow: " + text);
				}
				return;
			}
			Log("Review flow finished. (Google may have shown nothing due to throttling/eligibility.)");
			if (done != null)
			{
				done(true, null);
			}
		}
		catch (Exception ex)
		{
			ErrorLog("Exception while handling launchReviewFlow completion: " + ex);
			if (done != null)
			{
				done(false, "launchReviewFlow handler exception");
			}
		}
	}

	private static bool TryGetActivity(out AndroidJavaObject activity)
	{
		activity = null;
		try
		{
			using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			{
				activity = androidJavaClass.GetStatic<AndroidJavaObject>("currentActivity");
				if (activity == null)
				{
					ErrorLog("UnityPlayer.currentActivity returned null.");
					return false;
				}
				return true;
			}
		}
		catch (Exception ex)
		{
			ErrorLog("Failed to obtain currentActivity: " + ex);
			return false;
		}
	}

	private static bool HasPlayStore(AndroidJavaObject activity)
	{
		try
		{
			using (AndroidJavaObject androidJavaObject = activity.Call<AndroidJavaObject>("getPackageManager", new object[0]))
			{
				using (AndroidJavaObject androidJavaObject2 = androidJavaObject.Call<AndroidJavaObject>("getLaunchIntentForPackage", new object[1] { "com.android.vending" }))
				{
					return androidJavaObject2 != null;
				}
			}
		}
		catch (Exception ex)
		{
			Warn("HasPlayStore check failed: " + ex);
			return false;
		}
	}

	private static string GetInstallerPackageName(AndroidJavaObject activity, string packageName)
	{
		try
		{
			using (AndroidJavaObject androidJavaObject = activity.Call<AndroidJavaObject>("getPackageManager", new object[0]))
			{
				return androidJavaObject.Call<string>("getInstallerPackageName", new object[1] { packageName });
			}
		}
		catch (Exception ex)
		{
			Warn("getInstallerPackageName failed (likely sideload or API quirk): " + ex.Message);
			return null;
		}
	}

	private static bool IsLikelyFromPlay(string installer)
	{
		return installer == "com.android.vending" || installer == "com.google.android.feedback";
	}

	private static string JavaExceptionToString(AndroidJavaObject ex)
	{
		if (ex == null)
		{
			return "no exception provided";
		}
		AndroidJavaObject androidJavaObject = ex.Call<AndroidJavaObject>("getClass", new object[0]);
		string text = androidJavaObject.Call<string>("getName", new object[0]);
		string text2 = ex.Call<string>("getMessage", new object[0]);
		return "[" + text + "] " + text2;
	}
}
