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
			: base((string)null)
		{
		}

		private void onComplete(AndroidJavaObject task)
		{
		}
	}

	public static Verbosity LogVerbosity;

	private static void Log(string msg)
	{
	}

	private static void LogV(string msg)
	{
	}

	private static void Warn(string msg)
	{
	}

	private static void ErrorLog(string msg)
	{
	}

	public static void RequestReview(Action<bool, string> done = null)
	{
	}

	private static bool TryGetActivity(out AndroidJavaObject activity)
	{
		activity = null;
		return false;
	}

	private static bool HasPlayStore(AndroidJavaObject activity)
	{
		return false;
	}

	private static string GetInstallerPackageName(AndroidJavaObject activity, string packageName)
	{
		return null;
	}

	private static bool IsLikelyFromPlay(string installer)
	{
		return false;
	}

	private static string JavaExceptionToString(AndroidJavaObject ex)
	{
		return null;
	}
}
