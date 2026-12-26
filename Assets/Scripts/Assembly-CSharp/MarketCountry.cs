using System;
using System.Collections.Generic;
using UnityEngine;

public static class MarketCountry
{
	public enum market_country_source
	{
		none = 0,
		android_play_billing_config = 1,
		ios_storekit_storefront = 2,
		editor = 3,
		unsupported_platform = 4
	}

	public class CountrySignal
	{
		public bool completed;

		public market_country_source source;

		public string countryCodeAlpha2;

		public string rawCountryCode;

		public string codeFormat;

		public string error;
	}

	private class AndroidBillingCountryRequest
	{
		private readonly AndroidJavaObject activity;

		private readonly Action<CountrySignal> done;

		private AndroidJavaObject billingClient;

		private bool completed;

		public AndroidBillingCountryRequest(AndroidJavaObject activity, Action<CountrySignal> done)
		{
			this.activity = activity;
			this.done = done;
		}

		public void Start()
		{
			try
			{
				activity.Call("runOnUiThread", new object[1]
				{
					new AndroidJavaRunnable(StartOnUiThread)
				});
			}
			catch (Exception ex)
			{
				CompleteFailure("Unhandled Android exception: " + ex.Message);
			}
		}

		private void StartOnUiThread()
		{
			try
			{
				using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.android.billingclient.api.BillingClient"))
				{
					using (AndroidJavaObject androidJavaObject = androidJavaClass.CallStatic<AndroidJavaObject>("newBuilder", new object[1] { activity }))
					{
						androidJavaObject.Call<AndroidJavaObject>("setListener", new object[1] { new PurchasesUpdatedListenerProxy() });
						if (TryEnablePendingPurchases(androidJavaObject))
						{
							billingClient = androidJavaObject.Call<AndroidJavaObject>("build", new object[0]);
							billingClient.Call("startConnection", new object[1]
							{
								new BillingClientStateListenerProxy(OnBillingSetupFinished, OnBillingServiceDisconnected)
							});
						}
					}
				}
			}
			catch (Exception ex)
			{
				CompleteFailure("Exception starting Android BillingClient request: " + ex.Message);
			}
		}

		private bool TryEnablePendingPurchases(AndroidJavaObject builder)
		{
			try
			{
				using (builder.Call<AndroidJavaObject>("enablePendingPurchases", new object[0]))
				{
					return true;
				}
			}
			catch (Exception ex)
			{
				try
				{
					using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.android.billingclient.api.PendingPurchasesParams"))
					{
						using (AndroidJavaObject androidJavaObject = androidJavaClass.CallStatic<AndroidJavaObject>("newBuilder", new object[0]))
						{
							androidJavaObject.Call<AndroidJavaObject>("enableOneTimeProducts", new object[0]);
							using (AndroidJavaObject androidJavaObject2 = androidJavaObject.Call<AndroidJavaObject>("build", new object[0]))
							{
								builder.Call<AndroidJavaObject>("enablePendingPurchases", new object[1] { androidJavaObject2 });
								return true;
							}
						}
					}
				}
				catch (Exception ex2)
				{
					CompleteFailure("Unable to enable pending purchases: " + ex.Message + " / " + ex2.Message);
					return false;
				}
			}
		}

		private void OnBillingSetupFinished(AndroidJavaObject billingResult)
		{
			try
			{
				int num = TryGetBillingResponseCode(billingResult);
				if (num != 0)
				{
					CompleteFailure("BillingClient setup failed: responseCode=" + num + " " + TryGetBillingDebugMessage(billingResult));
					return;
				}
				using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.android.billingclient.api.GetBillingConfigParams"))
				{
					using (AndroidJavaObject androidJavaObject = androidJavaClass.CallStatic<AndroidJavaObject>("newBuilder", new object[0]))
					{
						using (AndroidJavaObject androidJavaObject2 = androidJavaObject.Call<AndroidJavaObject>("build", new object[0]))
						{
							billingClient.Call("getBillingConfigAsync", new object[2]
							{
								androidJavaObject2,
								new BillingConfigResponseListenerProxy(OnBillingConfigResponse)
							});
						}
					}
				}
			}
			catch (Exception ex)
			{
				CompleteFailure("Exception requesting BillingConfig: " + ex.Message);
			}
		}

		private void OnBillingServiceDisconnected()
		{
			CompleteFailure("BillingClient service disconnected before country code was returned.");
		}

		private void OnBillingConfigResponse(AndroidJavaObject billingResult, AndroidJavaObject billingConfig)
		{
			try
			{
				int num = TryGetBillingResponseCode(billingResult);
				if (num != 0)
				{
					CompleteFailure("BillingConfig request failed: responseCode=" + num + " " + TryGetBillingDebugMessage(billingResult));
					return;
				}
				string rawCountryCode = billingConfig.Call<string>("getCountryCode", new object[0]);
				CountrySignal countrySignal = new CountrySignal();
				countrySignal.completed = true;
				countrySignal.source = market_country_source.android_play_billing_config;
				countrySignal.rawCountryCode = rawCountryCode;
				countrySignal.codeFormat = "ISO-3166-1 alpha-2";
				Complete(countrySignal);
			}
			catch (Exception ex)
			{
				CompleteFailure("Exception reading BillingConfig country code: " + ex.Message);
			}
		}

		private void CompleteFailure(string error)
		{
			CountrySignal countrySignal = new CountrySignal();
			countrySignal.completed = false;
			countrySignal.source = market_country_source.android_play_billing_config;
			countrySignal.error = error;
			Complete(countrySignal);
		}

		private void Complete(CountrySignal signal)
		{
			if (completed)
			{
				return;
			}
			completed = true;
			try
			{
				if (billingClient != null)
				{
					billingClient.Call("endConnection", new object[0]);
					billingClient.Dispose();
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[MarketCountry] Failed to end BillingClient connection: " + ex.Message);
			}
			if (activity != null)
			{
				activity.Dispose();
			}
			if (done != null)
			{
				done(signal);
			}
		}
	}

	private class BillingClientStateListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject> onSetupFinishedAction;

		private readonly Action onDisconnectedAction;

		public BillingClientStateListenerProxy(Action<AndroidJavaObject> onSetupFinished, Action onDisconnected)
			: base("com.android.billingclient.api.BillingClientStateListener")
		{
			onSetupFinishedAction = onSetupFinished;
			onDisconnectedAction = onDisconnected;
		}

		private void onBillingSetupFinished(AndroidJavaObject billingResult)
		{
			if (onSetupFinishedAction != null)
			{
				onSetupFinishedAction(billingResult);
			}
		}

		private void onBillingServiceDisconnected()
		{
			if (onDisconnectedAction != null)
			{
				onDisconnectedAction();
			}
		}
	}

	private class BillingConfigResponseListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject, AndroidJavaObject> onResponseAction;

		public BillingConfigResponseListenerProxy(Action<AndroidJavaObject, AndroidJavaObject> onResponse)
			: base("com.android.billingclient.api.BillingConfigResponseListener")
		{
			onResponseAction = onResponse;
		}

		private void onBillingConfigResponse(AndroidJavaObject billingResult, AndroidJavaObject billingConfig)
		{
			if (onResponseAction != null)
			{
				onResponseAction(billingResult, billingConfig);
			}
		}
	}

	private class PurchasesUpdatedListenerProxy : AndroidJavaProxy
	{
		public PurchasesUpdatedListenerProxy()
			: base("com.android.billingclient.api.PurchasesUpdatedListener")
		{
		}

		private void onPurchasesUpdated(AndroidJavaObject billingResult, AndroidJavaObject purchases)
		{
		}
	}

	private static Dictionary<string, string> alpha3ToAlpha2;

	private static AndroidBillingCountryRequest activeAndroidRequest;

	public static void RequestCountrySignal(Action<CountrySignal> done)
	{
		MarketCountryCallbackDispatcher.EnsureExists();
		RequestAndroidCountrySignal(delegate(CountrySignal result)
		{
			MarketCountryCallbackDispatcher.RunNextUpdate(delegate
			{
				if (done != null)
				{
					done(result);
				}
			});
		});
	}

	private static CountrySignal CompleteWithNormalizedCountry(CountrySignal signal)
	{
		if (signal == null)
		{
			CountrySignal countrySignal = new CountrySignal();
			countrySignal.completed = false;
			countrySignal.source = market_country_source.none;
			countrySignal.error = "Country signal was null.";
			return countrySignal;
		}
		string value = NormalizeToAlpha2(signal.rawCountryCode);
		if (string.IsNullOrEmpty(value))
		{
			signal.completed = false;
			if (string.IsNullOrEmpty(signal.error))
			{
				signal.error = "Unable to normalize country code: " + (string.IsNullOrEmpty(signal.rawCountryCode) ? "null" : signal.rawCountryCode);
			}
		}
		else
		{
			signal.countryCodeAlpha2 = value;
			signal.completed = true;
		}
		return signal;
	}

	private static string NormalizeToAlpha2(string countryCode)
	{
		if (string.IsNullOrWhiteSpace(countryCode))
		{
			return null;
		}
		string text = countryCode.Trim().ToUpperInvariant();
		if (text.Length == 2)
		{
			return text;
		}
		string value;
		if (text.Length == 3 && LoadAlpha3ToAlpha2Map().TryGetValue(text, out value))
		{
			return value;
		}
		return null;
	}

	private static Dictionary<string, string> LoadAlpha3ToAlpha2Map()
	{
		if (alpha3ToAlpha2 != null)
		{
			return alpha3ToAlpha2;
		}
		alpha3ToAlpha2 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		TextAsset textAsset = Resources.Load<TextAsset>("ages-countryCodeMappings");
		if (textAsset == null)
		{
			Debug.LogWarning("[MarketCountry] Missing country code mapping resource: ages-countryCodeMappings");
			return alpha3ToAlpha2;
		}
		string[] array = textAsset.text.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (string.IsNullOrWhiteSpace(text) || text[0] == '#')
			{
				continue;
			}
			string[] array2 = text.Split('=');
			if (array2.Length == 2)
			{
				string text2 = array2[0].Trim().ToUpperInvariant();
				string text3 = array2[1].Trim().ToUpperInvariant();
				if (text2.Length == 3 && text3.Length == 2)
				{
					alpha3ToAlpha2[text2] = text3;
				}
			}
		}
		return alpha3ToAlpha2;
	}

	private static void RequestAndroidCountrySignal(Action<CountrySignal> done)
	{
		AndroidJavaObject activity;
		if (!TryGetActivity(out activity))
		{
			if (done != null)
			{
				CountrySignal countrySignal = new CountrySignal();
				countrySignal.completed = false;
				countrySignal.source = market_country_source.android_play_billing_config;
				countrySignal.error = "Unable to get UnityPlayer.currentActivity.";
				done(countrySignal);
			}
			return;
		}
		activeAndroidRequest = new AndroidBillingCountryRequest(activity, delegate(CountrySignal result)
		{
			activeAndroidRequest = null;
			if (done != null)
			{
				done(CompleteWithNormalizedCountry(result));
			}
		});
		activeAndroidRequest.Start();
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
			Debug.Log("[MarketCountry] Failed to get Android activity: " + ex.Message);
			return false;
		}
	}

	private static int TryGetBillingResponseCode(AndroidJavaObject billingResult)
	{
		try
		{
			return billingResult.Call<int>("getResponseCode", new object[0]);
		}
		catch (Exception)
		{
			return -1;
		}
	}

	private static string TryGetBillingDebugMessage(AndroidJavaObject billingResult)
	{
		try
		{
			return billingResult.Call<string>("getDebugMessage", new object[0]);
		}
		catch (Exception)
		{
			return "";
		}
	}
}
