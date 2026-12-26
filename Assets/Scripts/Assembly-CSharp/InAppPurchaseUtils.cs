using System;
using System.Collections.Generic;
using UnityEngine;

public class InAppPurchaseUtils : MonoBehaviour
{
	public static InAppPurchaseUtils Instance;

	private Dictionary<string, Dictionary<string, string>> loaded_purchaseable_structs = new Dictionary<string, Dictionary<string, string>>();

	public void Init()
	{
	}

	public void UnlockIfPermanent(string definition_id)
	{
		foreach (string iap_name in InAppPurchaseControl.Instance.purchase_structs_ordering)
		{
			string key = Instance.GetPurchaseableKey(iap_name);
			string alt_key = Instance.GetPurchaseableAltKey(iap_name);
			string type = Instance.GetPurchaseableType(iap_name);
			if ((definition_id.Equals(key, StringComparison.Ordinal) || (!Startup.StringNullOrWhitespace(alt_key) && definition_id.Equals(alt_key, StringComparison.Ordinal))) && type == "permanent")
			{
				PlayerData.Instance.SetGlobalShort(key, 1);
				break;
			}
		}
	}

	public bool IsPurchased(string IAP_key, string alt_IAP_key)
	{
		if (IAP_key == "no_ads_subscr")
		{
			return InAppPurchaseControl.Instance.curr_subscription_status == InAppPurchaseControl.subscription_status.SUBSCRIBED;
		}
		bool no_alt = Startup.StringNullOrWhitespace(alt_IAP_key);
		if (PlayerData.Instance.GetGlobalShort(IAP_key) == 1)
		{
			return true;
		}
		return !no_alt && PlayerData.Instance.GetGlobalShort(alt_IAP_key) == 1;
	}

	public string GetPurchaseableKey(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("IAP_KEY"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["IAP_KEY"];
	}

	public string GetPurchaseableModelPath(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("Model_path"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["Model_path"];
	}

	public string GetPurchaseableAltKey(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("Alt_IAP_KEY"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["Alt_IAP_KEY"];
	}

	public string GetPurchaseableGemPrice(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("Gem_price"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["Gem_price"];
	}

	public string GetPurchaseableDescription(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("Description"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["Description"];
	}

	public string GetPurchaseableBgColor(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("Bg_color"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["Bg_color"];
	}

	public string GetPurchaseableType(string iap_name)
	{
		if (!loaded_purchaseable_structs.ContainsKey(iap_name))
		{
			LoadIapStruct(iap_name);
		}
		if (!loaded_purchaseable_structs[iap_name].ContainsKey("Type"))
		{
			return "";
		}
		return loaded_purchaseable_structs[iap_name]["Type"];
	}

	private void LoadIapStruct(string iap_name)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		bool file_exists = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines("PurchaseStructs/" + iap_name, ref file_exists);
		if (file_exists)
		{
			foreach (string line in textFileLines)
			{
				if (!Startup.StringNullOrWhitespace(line))
				{
					int num = line.IndexOf('=');
					if (num != -1)
					{
						dictionary.Add(line.Substring(0, num - 1), line.Substring(num + 2, line.Length - (num + 2)));
					}
				}
			}
		}
		loaded_purchaseable_structs.Add(iap_name, dictionary);
	}
}
