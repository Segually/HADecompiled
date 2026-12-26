using UnityEngine;

public static class FacebookAdSettings
{
	public static void SetLDU()
	{
		bool? additionalConsentStatus = MaxSdkUtils.GetAdditionalConsentStatus(89);
		if (!additionalConsentStatus.HasValue)
		{
			Debug.Log("Meta LDU: consent is null \u2013 doing nothing for now.");
		}
		else if (!additionalConsentStatus.Value)
		{
			SetDataProcessingOptions(new string[1] { "LDU" }, 0, 0);
			Debug.Log("Meta LDU: user has NOT consented, enabling LDU with Meta geography detection.");
		}
		else
		{
			SetDataProcessingOptions(new string[0]);
			Debug.Log("Meta LDU: user consented, no LDU applied.");
		}
	}

	private static void SetDataProcessingOptions(string[] dataProcessingOptions)
	{
		AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.facebook.ads.AdSettings");
		androidJavaClass.CallStatic("setDataProcessingOptions", new object[1] { dataProcessingOptions });
	}

	private static void SetDataProcessingOptions(string[] dataProcessingOptions, int country, int state)
	{
		AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.facebook.ads.AdSettings");
		androidJavaClass.CallStatic("setDataProcessingOptions", dataProcessingOptions, country, state);
	}

	public static void SetATE(MaxSdkBase.SdkConfiguration sdkConfiguration)
	{
	}
}
