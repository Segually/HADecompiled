using System;
using UnityEngine;

public static class AgeSignals
{
	public enum age_signal_mode
	{
		use_age_signals = 0,
		use_self_declaration = 1
	}

	public enum age_signal_decision
	{
		adult = 0,
		child = 1,
		verification_required = 2,
		fallback_to_self_declaration = 3
	}

	public enum age_signal_source
	{
		none = 0,
		android_play_age_signals = 1,
		ios_declared_age_range = 2,
		editor = 3,
		unsupported_platform = 4
	}

	public class Result
	{
		public bool completed;

		public age_signal_source source;

		public string userStatus;

		public string ageRangeSource;

		public int? ageLower;

		public int? ageUpper;

		public string significantChangeStatus;

		public string significantChangeApprovalDate;

		public string installId;

		public string error;

		public bool HasUsableAgeRange => false;
	}

	private class OnCompleteListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject> onCompleteAction;

		public OnCompleteListenerProxy(Action<AndroidJavaObject> onComplete)
			: base((string)null)
		{
		}

		private void onComplete(AndroidJavaObject task)
		{
		}
	}

	public static float RequestTimeoutSeconds => 0f;

	public static void RequestAgeSignals(Action<Result> done)
	{
	}

	public static age_signal_decision ResolveAgainstMinimumAge(Result result, int minimumAge)
	{
		return age_signal_decision.adult;
	}

	public static void SaveResultToPlayerPrefs(Result result, age_signal_decision decision)
	{
	}

	private static void SetOrDeleteString(string key, string value)
	{
	}

	private static void RequestAndroidAgeSignals(Action<Result> done)
	{
	}

	private static void HandleAndroidAccessResult(AndroidJavaObject manager, AndroidJavaObject taskResult, Action<Result> done)
	{
	}

	private static void RequestAndroidAgeSignalDetails(AndroidJavaObject manager, string ageSignalsStatus, Action<Result> done)
	{
	}

	private static void HandleAndroidAgeSignalDetailsResult(AndroidJavaObject manager, string ageSignalsStatus, AndroidJavaObject taskResult, Action<Result> done)
	{
	}

	private static Result ReadAndroidResult(AndroidJavaObject ageSignalsResult, string ageSignalsStatus)
	{
		return null;
	}

	private static void CompleteAndroidRequest(AndroidJavaObject manager, Action<Result> done, Result result)
	{
	}

	private static string AndroidAgeSignalsStatusName(int? value)
	{
		return null;
	}

	private static string AndroidAgeRangeSourceName(int? value)
	{
		return null;
	}

	private static string AndroidSignificantChangeStatusName(int? value)
	{
		return null;
	}

	private static string TryCallJavaDateIso8601(AndroidJavaObject obj, string method)
	{
		return null;
	}

	private static bool TryGetActivity(out AndroidJavaObject activity)
	{
		activity = null;
		return false;
	}

	private static string TryCallString(AndroidJavaObject obj, string method)
	{
		return null;
	}

	private static int? TryCallNullableInt(AndroidJavaObject obj, string method)
	{
		return null;
	}

	private static string JavaExceptionToString(AndroidJavaObject ex)
	{
		return null;
	}

	private static string TryCallErrorCode(AndroidJavaObject ex)
	{
		return null;
	}
}
