using System.Collections.Generic;
using UnityEngine;

public class InAppPurchaseUtils : MonoBehaviour
{
	public static InAppPurchaseUtils Instance;

	private Dictionary<string, Dictionary<string, string>> loaded_purchaseable_structs;

	public void Init()
	{
	}

	public void UnlockIfPermanent(string definition_id)
	{
	}

	public bool IsPurchased(string IAP_key, string alt_IAP_key)
	{
		return false;
	}

	public string GetPurchaseableKey(string iap_name)
	{
		return null;
	}

	public string GetPurchaseableModelPath(string iap_name)
	{
		return null;
	}

	public string GetPurchaseableAltKey(string iap_name)
	{
		return null;
	}

	public string GetPurchaseableGemPrice(string iap_name)
	{
		return null;
	}

	public string GetPurchaseableDescription(string iap_name)
	{
		return null;
	}

	public string GetPurchaseableBgColor(string iap_name)
	{
		return null;
	}

	public string GetPurchaseableType(string iap_name)
	{
		return null;
	}

	private void LoadIapStruct(string iap_name)
	{
	}
}
