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

		public bool HasUsableAgeRange => ageLower.HasValue || ageUpper.HasValue;
	}

	private class OnCompleteListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject> onCompleteAction;

		public OnCompleteListenerProxy(Action<AndroidJavaObject> onComplete)
			: base("com.google.android.gms.tasks.OnCompleteListener")
		{
			onCompleteAction = onComplete;
		}

		private void onComplete(AndroidJavaObject task)
		{
			if (onCompleteAction != null)
			{
				onCompleteAction(task);
			}
		}
	}

	public static float RequestTimeoutSeconds => 120f;

	public static void RequestAgeSignals(Action<Result> done)
	{
		AgeSignalsCallbackDispatcher.EnsureExists();
		RequestAndroidAgeSignals(delegate(Result result)
		{
			AgeSignalsCallbackDispatcher.RunNextUpdate(delegate
			{
				if (done != null)
				{
					done(result);
				}
			});
		});
	}

	public static age_signal_decision ResolveAgainstMinimumAge(Result result, int minimumAge)
	{
		if (result == null || !result.completed)
		{
			return age_signal_decision.fallback_to_self_declaration;
		}
		if (string.Equals(result.userStatus, "VERIFICATION_REQUIRED", StringComparison.OrdinalIgnoreCase))
		{
			return age_signal_decision.verification_required;
		}
		if (string.Equals(result.userStatus, "SUPERVISED_APPROVAL_DENIED", StringComparison.OrdinalIgnoreCase))
		{
			return age_signal_decision.child;
		}
		if (!result.HasUsableAgeRange)
		{
			return age_signal_decision.fallback_to_self_declaration;
		}
		if (result.ageLower.HasValue && result.ageLower.Value >= minimumAge)
		{
			return age_signal_decision.adult;
		}
		return age_signal_decision.child;
	}

	public static void SaveResultToPlayerPrefs(Result result, age_signal_decision decision)
	{
		PlayerPrefs.SetString("age_signal_decision", decision.ToString());
		if (result == null)
		{
			PlayerPrefs.SetString("age_signal_source", "null");
			PlayerPrefs.SetString("age_signal_status", "null");
			PlayerPrefs.DeleteKey("age_signal_range_source");
			PlayerPrefs.DeleteKey("age_signal_lower");
			PlayerPrefs.DeleteKey("age_signal_upper");
			PlayerPrefs.DeleteKey("age_signal_significant_change_status");
			PlayerPrefs.DeleteKey("age_signal_significant_change_approval_date");
			PlayerPrefs.DeleteKey("age_signal_install_id");
		}
		else
		{
			PlayerPrefs.SetString("age_signal_source", result.source.ToString());
			PlayerPrefs.SetString("age_signal_status", string.IsNullOrEmpty(result.userStatus) ? "null" : result.userStatus);
			SetOrDeleteString("age_signal_range_source", result.ageRangeSource);
			if (result.ageLower.HasValue)
			{
				PlayerPrefs.SetInt("age_signal_lower", result.ageLower.Value);
			}
			else
			{
				PlayerPrefs.DeleteKey("age_signal_lower");
			}
			if (result.ageUpper.HasValue)
			{
				PlayerPrefs.SetInt("age_signal_upper", result.ageUpper.Value);
			}
			else
			{
				PlayerPrefs.DeleteKey("age_signal_upper");
			}
			SetOrDeleteString("age_signal_significant_change_status", result.significantChangeStatus);
			SetOrDeleteString("age_signal_significant_change_approval_date", result.significantChangeApprovalDate);
			SetOrDeleteString("age_signal_install_id", result.installId);
		}
		PlayerPrefs.Save();
	}

	private static void SetOrDeleteString(string key, string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			PlayerPrefs.DeleteKey(key);
		}
		else
		{
			PlayerPrefs.SetString(key, value);
		}
	}

	private static Result Failure(string error, string userStatus = null)
	{
		Result result = new Result();
		result.completed = false;
		result.source = age_signal_source.android_play_age_signals;
		result.userStatus = userStatus;
		result.error = error;
		return result;
	}

	private static void RequestAndroidAgeSignals(Action<Result> done)
	{
		AndroidJavaObject activity;
		if (!TryGetActivity(out activity))
		{
			if (done != null)
			{
				done(Failure("Unable to get UnityPlayer.currentActivity."));
			}
			return;
		}
		try
		{
			activity.Call("runOnUiThread", new object[1]
			{
				new AndroidJavaRunnable(delegate
				{
					AndroidJavaObject manager = null;
					try
					{
						using (AndroidJavaObject androidJavaObject = activity.Call<AndroidJavaObject>("getApplicationContext", new object[0]))
						{
							using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.google.android.play.agesignals.AgeSignalsManagerFactory"))
							{
								manager = androidJavaClass.CallStatic<AndroidJavaObject>("create", new object[1] { androidJavaObject });
							}
						}
						using (AndroidJavaClass androidJavaClass2 = new AndroidJavaClass("com.google.android.play.agesignals.AgeSignalsAccessRequest"))
						{
							using (AndroidJavaObject androidJavaObject2 = androidJavaClass2.CallStatic<AndroidJavaObject>("builder", new object[0]))
							{
								using (androidJavaObject2.Call<AndroidJavaObject>("setActivity", new object[1] { activity }))
								{
								}
								using (AndroidJavaObject androidJavaObject3 = androidJavaObject2.Call<AndroidJavaObject>("build", new object[0]))
								{
									AndroidJavaObject androidJavaObject4 = manager.Call<AndroidJavaObject>("requestAgeSignalsAccess", new object[1] { androidJavaObject3 });
									androidJavaObject4.Call<AndroidJavaObject>("addOnCompleteListener", new object[1]
									{
										new OnCompleteListenerProxy(delegate(AndroidJavaObject taskResult)
										{
											HandleAndroidAccessResult(manager, taskResult, done);
										})
									});
								}
							}
						}
					}
					catch (Exception ex2)
					{
						CompleteAndroidRequest(manager, done, Failure("Exception starting Android access request: " + ex2.Message));
					}
				})
			});
		}
		catch (Exception ex)
		{
			if (done != null)
			{
				done(Failure("Unhandled Android exception: " + ex.Message));
			}
		}
	}

	private static void HandleAndroidAccessResult(AndroidJavaObject manager, AndroidJavaObject taskResult, Action<Result> done)
	{
		try
		{
			if (!taskResult.Call<bool>("isSuccessful", new object[0]))
			{
				using (AndroidJavaObject ex = taskResult.Call<AndroidJavaObject>("getException", new object[0]))
				{
					CompleteAndroidRequest(manager, done, Failure(JavaExceptionToString(ex)));
					return;
				}
			}
			using (AndroidJavaObject androidJavaObject = taskResult.Call<AndroidJavaObject>("getResult", new object[0]))
			{
				int? value = TryCallNullableInt(androidJavaObject, "ageSignalsStatus");
				string text = AndroidAgeSignalsStatusName(value);
				if (value == 1)
				{
					RequestAndroidAgeSignalDetails(manager, text, done);
				}
				else if (value == 2 || value == 3)
				{
					Result result = new Result();
					result.completed = true;
					result.source = age_signal_source.android_play_age_signals;
					result.userStatus = text;
					CompleteAndroidRequest(manager, done, result);
				}
				else
				{
					CompleteAndroidRequest(manager, done, Failure("Google Play returned an unknown ageSignalsStatus value: " + (value.HasValue ? value.Value.ToString() : "null"), text));
				}
			}
		}
		catch (Exception ex2)
		{
			CompleteAndroidRequest(manager, done, Failure("Exception while handling Android access result: " + ex2.Message));
		}
	}

	private static void RequestAndroidAgeSignalDetails(AndroidJavaObject manager, string ageSignalsStatus, Action<Result> done)
	{
		try
		{
			using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.google.android.play.agesignals.AgeSignalsRequest"))
			{
				using (AndroidJavaObject androidJavaObject = androidJavaClass.CallStatic<AndroidJavaObject>("builder", new object[0]))
				{
					using (AndroidJavaObject androidJavaObject2 = androidJavaObject.Call<AndroidJavaObject>("build", new object[0]))
					{
						AndroidJavaObject androidJavaObject3 = manager.Call<AndroidJavaObject>("checkAgeSignals", new object[1] { androidJavaObject2 });
						androidJavaObject3.Call<AndroidJavaObject>("addOnCompleteListener", new object[1]
						{
							new OnCompleteListenerProxy(delegate(AndroidJavaObject taskResult)
							{
								HandleAndroidAgeSignalDetailsResult(manager, ageSignalsStatus, taskResult, done);
							})
						});
					}
				}
			}
		}
		catch (Exception ex)
		{
			CompleteAndroidRequest(manager, done, Failure("Exception starting Android age signal details request: " + ex.Message, ageSignalsStatus));
		}
	}

	private static void HandleAndroidAgeSignalDetailsResult(AndroidJavaObject manager, string ageSignalsStatus, AndroidJavaObject taskResult, Action<Result> done)
	{
		try
		{
			if (!taskResult.Call<bool>("isSuccessful", new object[0]))
			{
				using (AndroidJavaObject ex = taskResult.Call<AndroidJavaObject>("getException", new object[0]))
				{
					CompleteAndroidRequest(manager, done, Failure(JavaExceptionToString(ex), ageSignalsStatus));
					return;
				}
			}
			using (AndroidJavaObject ageSignalsResult = taskResult.Call<AndroidJavaObject>("getResult", new object[0]))
			{
				CompleteAndroidRequest(manager, done, ReadAndroidResult(ageSignalsResult, ageSignalsStatus));
			}
		}
		catch (Exception ex2)
		{
			CompleteAndroidRequest(manager, done, Failure("Exception while handling Android age signal details result: " + ex2.Message, ageSignalsStatus));
		}
	}

	private static Result ReadAndroidResult(AndroidJavaObject ageSignalsResult, string ageSignalsStatus)
	{
		if (ageSignalsResult == null)
		{
			return Failure("AgeSignalsResult was null.", ageSignalsStatus);
		}
		Result result = new Result();
		result.completed = true;
		result.source = age_signal_source.android_play_age_signals;
		result.userStatus = ageSignalsStatus;
		result.ageRangeSource = AndroidAgeRangeSourceName(TryCallNullableInt(ageSignalsResult, "ageRangeSource"));
		result.ageLower = TryCallNullableInt(ageSignalsResult, "ageLower");
		result.ageUpper = TryCallNullableInt(ageSignalsResult, "ageUpper");
		result.significantChangeStatus = AndroidSignificantChangeStatusName(TryCallNullableInt(ageSignalsResult, "significantChangeStatus"));
		result.significantChangeApprovalDate = TryCallJavaDateIso8601(ageSignalsResult, "significantChangeApprovalDate");
		result.installId = TryCallString(ageSignalsResult, "installId");
		return result;
	}

	private static void CompleteAndroidRequest(AndroidJavaObject manager, Action<Result> done, Result result)
	{
		if (manager != null)
		{
			manager.Dispose();
		}
		if (done != null)
		{
			done(result);
		}
	}

	private static string AndroidAgeSignalsStatusName(int? value)
	{
		if (value.HasValue)
		{
			switch (value.Value)
			{
			case 0:
				return "UNSPECIFIED";
			case 1:
				return "SHARED";
			case 2:
				return "NOT_SHARED";
			case 3:
				return "VERIFICATION_REQUIRED";
			}
		}
		return null;
	}

	private static string AndroidAgeRangeSourceName(int? value)
	{
		if (value.HasValue)
		{
			switch (value.Value)
			{
			case 0:
				return "UNSPECIFIED";
			case 1:
				return "TIER_A";
			case 2:
				return "TIER_B";
			case 3:
				return "TIER_C";
			case 4:
				return "TIER_D";
			}
		}
		return null;
	}

	private static string AndroidSignificantChangeStatusName(int? value)
	{
		if (value.HasValue)
		{
			switch (value.Value)
			{
			case 0:
				return "UNSPECIFIED";
			case 1:
				return "APPROVED";
			case 2:
				return "PENDING";
			case 3:
				return "DECLINED";
			}
		}
		return null;
	}

	private static string TryCallJavaDateIso8601(AndroidJavaObject obj, string method)
	{
		try
		{
			using (AndroidJavaObject androidJavaObject = obj.Call<AndroidJavaObject>(method, new object[0]))
			{
				if (androidJavaObject == null)
				{
					return null;
				}
				long milliseconds = androidJavaObject.Call<long>("getTime", new object[0]);
				return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime.ToString("yyyy-MM-dd");
			}
		}
		catch (Exception)
		{
			return null;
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
			}
			return activity != null;
		}
		catch (Exception ex)
		{
			Debug.Log("[AgeSignals] Failed to get Android activity: " + ex.Message);
			return false;
		}
	}

	private static string TryCallString(AndroidJavaObject obj, string method)
	{
		try
		{
			using (AndroidJavaObject androidJavaObject = obj.Call<AndroidJavaObject>(method, new object[0]))
			{
				return (androidJavaObject == null) ? null : androidJavaObject.Call<string>("toString", new object[0]);
			}
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static int? TryCallNullableInt(AndroidJavaObject obj, string method)
	{
		try
		{
			using (AndroidJavaObject androidJavaObject = obj.Call<AndroidJavaObject>(method, new object[0]))
			{
				if (androidJavaObject == null)
				{
					return null;
				}
				return androidJavaObject.Call<int>("intValue", new object[0]);
			}
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string JavaExceptionToString(AndroidJavaObject ex)
	{
		if (ex == null)
		{
			return "No Java exception details were provided.";
		}
		try
		{
			using (AndroidJavaObject androidJavaObject = ex.Call<AndroidJavaObject>("getClass", new object[0]))
			{
				string text = androidJavaObject.Call<string>("getName", new object[0]);
				string text2 = ex.Call<string>("getMessage", new object[0]);
				string text3 = TryCallErrorCode(ex);
				if (string.IsNullOrEmpty(text3))
				{
					return "[" + text + "] " + text2;
				}
				return "[" + text + "] errorCode=" + text3 + " " + text2;
			}
		}
		catch (Exception)
		{
			return "Java exception occurred, but details could not be read.";
		}
	}

	private static string TryCallErrorCode(AndroidJavaObject ex)
	{
		try
		{
			return ex.Call<int>("getErrorCode", new object[0]).ToString();
		}
		catch (Exception)
		{
			return null;
		}
	}
}
