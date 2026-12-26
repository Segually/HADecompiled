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
		}

		public void Start()
		{
		}

		private void StartOnUiThread()
		{
		}

		private bool TryEnablePendingPurchases(AndroidJavaObject builder)
		{
			return false;
		}

		private void OnBillingSetupFinished(AndroidJavaObject billingResult)
		{
		}

		private void OnBillingServiceDisconnected()
		{
		}

		private void OnBillingConfigResponse(AndroidJavaObject billingResult, AndroidJavaObject billingConfig)
		{
		}

		private void CompleteFailure(string error)
		{
		}

		private void Complete(CountrySignal signal)
		{
		}
	}

	private class BillingClientStateListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject> onSetupFinishedAction;

		private readonly Action onDisconnectedAction;

		public BillingClientStateListenerProxy(Action<AndroidJavaObject> onSetupFinished, Action onDisconnected)
			: base((string)null)
		{
		}

		private void onBillingSetupFinished(AndroidJavaObject billingResult)
		{
		}

		private void onBillingServiceDisconnected()
		{
		}
	}

	private class BillingConfigResponseListenerProxy : AndroidJavaProxy
	{
		private readonly Action<AndroidJavaObject, AndroidJavaObject> onResponseAction;

		public BillingConfigResponseListenerProxy(Action<AndroidJavaObject, AndroidJavaObject> onResponse)
			: base((string)null)
		{
		}

		private void onBillingConfigResponse(AndroidJavaObject billingResult, AndroidJavaObject billingConfig)
		{
		}
	}

	private class PurchasesUpdatedListenerProxy : AndroidJavaProxy
	{
		public PurchasesUpdatedListenerProxy()
			: base((string)null)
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
	}

	private static CountrySignal CompleteWithNormalizedCountry(CountrySignal signal)
	{
		return null;
	}

	private static string NormalizeToAlpha2(string countryCode)
	{
		return null;
	}

	private static Dictionary<string, string> LoadAlpha3ToAlpha2Map()
	{
		return null;
	}

	private static void RequestAndroidCountrySignal(Action<CountrySignal> done)
	{
	}

	private static bool TryGetActivity(out AndroidJavaObject activity)
	{
		activity = null;
		return false;
	}

	private static int TryGetBillingResponseCode(AndroidJavaObject billingResult)
	{
		return 0;
	}

	private static string TryGetBillingDebugMessage(AndroidJavaObject billingResult)
	{
		return null;
	}
}
