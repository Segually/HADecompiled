using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

public class AgeGate : MonoBehaviour
{
	private enum age_gate_prompt_mode
	{
		none = 0,
		self_declaration = 1,
		verification_required = 2
	}

	private struct SpecialZoneData
	{
		public Dictionary<string, Dictionary<string, string>> valuesByDimension;
	}

	private struct AgeGateAgeConfig
	{
		public int minimum_age;

		public bool skip_age_gate;
	}

	private struct AgeRequirement
	{
		public bool found;

		public bool any_age;

		public bool ignore;

		public int age;

		public static AgeRequirement Missing()
		{
			AgeRequirement result = default(AgeRequirement);
			result.age = 13;
			return result;
		}

		public static AgeRequirement AnyAge()
		{
			AgeRequirement result = default(AgeRequirement);
			result.found = true;
			result.any_age = true;
			result.age = 13;
			return result;
		}

		public static AgeRequirement MinimumAge(int age)
		{
			AgeRequirement result = default(AgeRequirement);
			result.found = true;
			result.age = age;
			return result;
		}

		public static AgeRequirement Ignored()
		{
			AgeRequirement result = default(AgeRequirement);
			result.found = true;
			result.ignore = true;
			result.age = 13;
			return result;
		}
	}

	private const int DefaultMinimumAge = 13;

	private const string AnyAgeValue = "ANY_AGE";

	private const string PlatformVerifiesValue = "PLATFORM_VERIFIES";

	private const string BannedValue = "BANNED";

	private const string ModeAverageAgeResourceName = "ages-modeAverage";

	private const string SpecialZonesResourceName = "ages-specialZones";

	public static readonly string[] AgeResourceNames = new string[2] { "ages-personalizedAds", "ages-community" };

	public GameObject obj_yes_no;

	public GameObject obj_loading_spinner;

	public TextMeshProUGUI text_body;

	public TextMeshProUGUI text_yes;

	public TextMeshProUGUI text_no;

	public TextMeshProUGUI text_header;

	public AgeSignals.age_signal_mode age_signal_mode;

	private bool use_age_signals_after_location;

	private int age_signal_request_id;

	private bool age_signal_request_completed;

	private Coroutine age_signal_timeout_coroutine;

	private age_gate_prompt_mode prompt_mode;

	public void Init()
	{
		TranslationControl.Instance.TryResolveLanguageViaLocale();
		text_header.text = TranslationControl.Instance.TranslateGeneral("Online Play", "GUI");
		if (!PlayerPrefs.HasKey("age_gate_min_age"))
		{
			DetermineLocation(age_signal_mode == AgeSignals.age_signal_mode.use_age_signals);
		}
		else if (PlayerPrefs.HasKey("age_gate"))
		{
			CloseWindow();
		}
		else
		{
			BeginConfiguredAgeGateFlow();
		}
	}

	private bool ShouldUseAgeSignals()
	{
		return age_signal_mode == AgeSignals.age_signal_mode.use_age_signals;
	}

	private void BeginConfiguredAgeGateFlow()
	{
		if (ShouldUseAgeSignals())
		{
			QueryAgeSignals();
		}
		else
		{
			ShowAgeAsk();
		}
	}

	private void DetermineLocation(bool continue_with_age_signals)
	{
		use_age_signals_after_location = continue_with_age_signals;
		prompt_mode = age_gate_prompt_mode.none;
		obj_yes_no.SetActive(false);
		obj_loading_spinner.SetActive(true);
		text_body.text = TranslationControl.Instance.TranslateGeneral("Loading - please wait", "GUI");
		StartCoroutine(GetLocationData());
	}

	public IEnumerator GetLocationData()
	{
		MarketCountry.CountrySignal country_signal = null;
		bool country_signal_completed = false;
		float timeout = 4f;
		float startTime = Time.time;
		bool skip_age_gate = false;
		bool got_country = false;
		string country_code_trimmed = "N/A";
		string region_trimmed = "N/A";
		MarketCountry.RequestCountrySignal(delegate(MarketCountry.CountrySignal result)
		{
			country_signal = result;
			country_signal_completed = true;
		});
		while (!country_signal_completed && Time.time - startTime <= timeout)
		{
			yield return null;
		}
		try
		{
			if (!country_signal_completed)
			{
				Debug.LogWarning(string.Format("Market country request timed out after {0} seconds.", timeout));
			}
			if (country_signal == null || !country_signal.completed || string.IsNullOrWhiteSpace(country_signal.countryCodeAlpha2))
			{
				Debug.LogWarning("[AgeGate] Market country query failed: " + ((country_signal != null) ? country_signal.error : "No market country result was returned."));
			}
			else
			{
				got_country = true;
				country_code_trimmed = NormalizeCountryCode(country_signal.countryCodeAlpha2);
				region_trimmed = ResolveAgeGateRegion(country_code_trimmed);
				Debug.Log("[AgeGate] Market country source: " + country_signal.source);
				Debug.Log("[AgeGate] Raw country code: " + (string.IsNullOrEmpty(country_signal.rawCountryCode) ? "null" : country_signal.rawCountryCode));
				Debug.Log("[AgeGate] Country Code: " + country_code_trimmed);
				Debug.Log("[AgeGate] Region:       " + region_trimmed);
			}
			if (!got_country)
			{
				PlayerPrefs.SetInt("age_gate_min_age", LoadAverageAgeUsingModeMethod());
			}
			else
			{
				AgeGateAgeConfig ageGateAgeConfig = LoadCountrySpecificAgeConfig(country_code_trimmed, region_trimmed);
				PlayerPrefs.SetInt("age_gate_min_age", ageGateAgeConfig.minimum_age);
				skip_age_gate = ageGateAgeConfig.skip_age_gate;
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("Error while loading age data: " + ex.Message);
			PlayerPrefs.SetInt("age_gate_min_age", LoadAverageAgeUsingModeMethodOrDefault(13));
		}
		PlayerPrefs.SetString("country_code", country_code_trimmed);
		PlayerPrefs.SetString("region", region_trimmed);
		PlayerPrefs.Save();
		if (skip_age_gate)
		{
			PressYes();
		}
		else if (!use_age_signals_after_location)
		{
			ShowAgeAsk();
		}
		else
		{
			QueryAgeSignals();
		}
	}

	private void QueryAgeSignals()
	{
		prompt_mode = age_gate_prompt_mode.none;
		obj_yes_no.SetActive(false);
		obj_loading_spinner.SetActive(true);
		text_body.text = TranslationControl.Instance.TranslateGeneral("Loading - please wait", "GUI");
		int request_id = ++age_signal_request_id;
		age_signal_request_completed = false;
		if (age_signal_timeout_coroutine != null)
		{
			StopCoroutine(age_signal_timeout_coroutine);
		}
		age_signal_timeout_coroutine = StartCoroutine(TimeoutAgeSignalRequest(request_id, AgeSignals.RequestTimeoutSeconds));
		AgeSignals.RequestAgeSignals(delegate(AgeSignals.Result result)
		{
			OnAgeSignalsComplete(request_id, result);
		});
	}

	private IEnumerator TimeoutAgeSignalRequest(int request_id, float seconds)
	{
		yield return new WaitForSeconds(seconds);
		if (request_id == age_signal_request_id && !age_signal_request_completed)
		{
			age_signal_timeout_coroutine = null;
			OnAgeSignalsComplete(request_id, CreateAgeSignalTimeoutResult());
		}
	}

	private AgeSignals.Result CreateAgeSignalTimeoutResult()
	{
		AgeSignals.Result result = new AgeSignals.Result();
		result.completed = false;
		result.source = AgeSignals.age_signal_source.none;
		result.error = "Age signal request timed out.";
		return result;
	}

	private void OnAgeSignalsComplete(int request_id, AgeSignals.Result result)
	{
		if (age_signal_request_id != request_id || age_signal_request_completed)
		{
			return;
		}
		age_signal_request_completed = true;
		if (age_signal_timeout_coroutine != null)
		{
			StopCoroutine(age_signal_timeout_coroutine);
			age_signal_timeout_coroutine = null;
		}
		int @int = PlayerPrefs.GetInt("age_gate_min_age", LoadAverageAgeUsingModeMethod());
		AgeSignals.age_signal_decision age_signal_decision = AgeSignals.ResolveAgainstMinimumAge(result, @int);
		AgeSignals.SaveResultToPlayerPrefs(result, age_signal_decision);
		Debug.Log("[AgeGate] Age signal result: source=" + ((result != null) ? result.source.ToString() : "null") + ", status=" + ((result != null) ? result.userStatus : "null") + ", rangeSource=" + ((result != null) ? result.ageRangeSource : "null") + ", lower=" + ((result != null && result.ageLower.HasValue) ? result.ageLower.Value.ToString() : "null") + ", upper=" + ((result != null && result.ageUpper.HasValue) ? result.ageUpper.Value.ToString() : "null") + ", significantChangeStatus=" + ((result != null) ? result.significantChangeStatus : "null") + ", significantChangeApprovalDate=" + ((result != null) ? result.significantChangeApprovalDate : "null") + ", decision=" + age_signal_decision.ToString() + ", error=" + ((result != null) ? result.error : "null"));
		switch (age_signal_decision)
		{
		case AgeSignals.age_signal_decision.verification_required:
			ShowAgeVerificationRequired();
			break;
		case AgeSignals.age_signal_decision.child:
			PressNo();
			break;
		case AgeSignals.age_signal_decision.adult:
			PressYes();
			break;
		default:
			ShowAgeAsk();
			break;
		}
	}

	private static AgeGateAgeConfig LoadCountrySpecificAgeConfig(string country_code, string region_code)
	{
		bool flag = false;
		bool flag2 = AgeResourceNames.Length > 0;
		bool flag3 = false;
		int num = 13;
		for (int i = 0; i < AgeResourceNames.Length; i++)
		{
			AgeRequirement ageRequirement = LoadCountrySpecificAgeFromResource(AgeResourceNames[i], country_code, region_code);
			if (ageRequirement.ignore)
			{
				continue;
			}
			flag |= ageRequirement.found;
			flag2 &= ageRequirement.found && ageRequirement.any_age;
			if (ageRequirement.found && !ageRequirement.any_age)
			{
				num = ((flag3 && num >= ageRequirement.age) ? num : ageRequirement.age);
				flag3 = true;
			}
		}
		AgeGateAgeConfig result = default(AgeGateAgeConfig);
		result.minimum_age = num;
		result.skip_age_gate = flag && flag2;
		return result;
	}

	private static AgeRequirement LoadCountrySpecificAgeFromResource(string resourceName, string country_code, string region_code)
	{
		Dictionary<string, AgeRequirement> dictionary = LoadAgeDictionary(resourceName);
		string text = BuildAgeKey(country_code, "ALL");
		string text2 = BuildAgeKey(country_code, region_code);
		AgeRequirement value;
		if (!string.Equals(text2, text, StringComparison.OrdinalIgnoreCase) && dictionary.TryGetValue(text2, out value))
		{
			return value;
		}
		if (dictionary.TryGetValue(text, out value))
		{
			return value;
		}
		return AgeRequirement.Missing();
	}

	private static Dictionary<string, AgeRequirement> LoadAgeDictionary(string resourceName)
	{
		Dictionary<string, AgeRequirement> dictionary = new Dictionary<string, AgeRequirement>(StringComparer.OrdinalIgnoreCase);
		TextAsset textAsset = Resources.Load<TextAsset>(resourceName);
		if (textAsset == null)
		{
			return dictionary;
		}
		string[] array = textAsset.text.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			string key;
			string value;
			if (string.IsNullOrWhiteSpace(text) || text[0] == '#' || !TrySplitKeyValue(text, out key, out value))
			{
				continue;
			}
			AgeRequirement value2;
			int result;
			if (int.TryParse(value, out result))
			{
				value2 = AgeRequirement.MinimumAge(result);
			}
			else if (string.Equals(value, "ANY_AGE", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "PLATFORM_VERIFIES", StringComparison.OrdinalIgnoreCase))
			{
				value2 = AgeRequirement.AnyAge();
			}
			else
			{
				if (!string.Equals(value, "BANNED", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				value2 = AgeRequirement.Ignored();
			}
			dictionary[key] = value2;
		}
		return dictionary;
	}

	private static int LoadAverageAgeUsingModeMethod()
	{
		TextAsset textAsset = Resources.Load<TextAsset>("ages-modeAverage");
		if (textAsset == null)
		{
			return 13;
		}
		string[] array = textAsset.text.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (string.IsNullOrWhiteSpace(text) || text[0] == '#')
			{
				continue;
			}
			int result;
			if (int.TryParse(text, out result))
			{
				return result;
			}
			string[] array2 = text.Split('=');
			if (array2.Length == 2 && int.TryParse(array2[1].Trim(), out result))
			{
				return result;
			}
		}
		return 13;
	}

	private static int LoadAverageAgeUsingModeMethodOrDefault(int fallbackAge)
	{
		try
		{
			return LoadAverageAgeUsingModeMethod();
		}
		catch (Exception ex)
		{
			Debug.LogError("Error while loading mode average age fallback: " + ex.Message);
			return fallbackAge;
		}
	}

	private static string ResolveAgeGateRegion(string country_code)
	{
		string text = NormalizeCountryCode(country_code);
		HashSet<string> hashSet = LoadSpecialAgeRegions(text);
		if (hashSet.Count == 0)
		{
			return "ALL";
		}
		SpecialZoneData specialZoneData = LoadSpecialZoneData(text);
		HashSet<string> hashSet2 = null;
		bool flag = false;
		foreach (KeyValuePair<string, Dictionary<string, string>> item in specialZoneData.valuesByDimension)
		{
			string specialZoneSignalValue = GetSpecialZoneSignalValue(item.Key);
			if (string.IsNullOrWhiteSpace(specialZoneSignalValue))
			{
				continue;
			}
			HashSet<string> hashSet3 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (KeyValuePair<string, string> item2 in item.Value)
			{
				if (string.Equals(item2.Value, specialZoneSignalValue, StringComparison.OrdinalIgnoreCase))
				{
					hashSet3.Add(item2.Key);
				}
			}
			if (hashSet3.Count != 0)
			{
				if (hashSet2 == null)
				{
					hashSet2 = hashSet3;
				}
				else
				{
					hashSet2.IntersectWith(hashSet3);
				}
				flag = true;
			}
		}
		if (hashSet2 == null || !flag || hashSet2.Count == 0)
		{
			Debug.Log("[AgeGate] Special region heuristic found no matching zone for " + text + "; using ALL.");
			return "ALL";
		}
		List<string> list = new List<string>();
		foreach (string item3 in hashSet2)
		{
			if (hashSet.Contains(item3))
			{
				list.Add(item3);
			}
		}
		if (list.Count == 0)
		{
			Debug.Log("[AgeGate] Special region heuristic excluded special zones for " + text + "; using ALL.");
			return "ALL";
		}
		string text2 = null;
		int num = int.MinValue;
		foreach (string item4 in list)
		{
			int minimum_age = LoadCountrySpecificAgeConfig(text, item4).minimum_age;
			if (text2 == null || minimum_age > num || (minimum_age == num && string.CompareOrdinal(item4, text2) < 0))
			{
				num = minimum_age;
				text2 = item4;
			}
		}
		Debug.Log("[AgeGate] Special region heuristic selected " + text2 + " for " + text + ".");
		return string.IsNullOrEmpty(text2) ? "ALL" : text2;
	}

	private static HashSet<string> LoadSpecialAgeRegions(string country_code)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string text = NormalizeCountryCode(country_code) + "-";
		string b = text + "ALL";
		for (int i = 0; i < AgeResourceNames.Length; i++)
		{
			foreach (string key in LoadAgeDictionary(AgeResourceNames[i]).Keys)
			{
				if (key.StartsWith(text, StringComparison.OrdinalIgnoreCase) && !string.Equals(key, b, StringComparison.OrdinalIgnoreCase))
				{
					hashSet.Add(key.Trim().ToUpperInvariant());
				}
			}
		}
		return hashSet;
	}

	private static SpecialZoneData LoadSpecialZoneData(string country_code)
	{
		SpecialZoneData result = default(SpecialZoneData);
		result.valuesByDimension = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
		TextAsset textAsset = Resources.Load<TextAsset>("ages-specialZones");
		if (textAsset == null)
		{
			return result;
		}
		string text = NormalizeCountryCode(country_code);
		string[] array = textAsset.text.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		string text2 = null;
		for (int i = 0; i < array.Length; i++)
		{
			string text3 = array[i].Trim();
			if (string.IsNullOrWhiteSpace(text3) || text3[0] == '#')
			{
				continue;
			}
			if (text3.StartsWith("[") && text3.EndsWith("]"))
			{
				string text4 = text3.Substring(1, text3.Length - 2).Trim();
				int num = text4.IndexOf('-');
				text2 = null;
				if (num > 0 && num < text4.Length - 1 && string.Equals(NormalizeCountryCode(text4.Substring(0, num)), text, StringComparison.OrdinalIgnoreCase))
				{
					text2 = text4.Substring(num + 1);
					if (!result.valuesByDimension.ContainsKey(text2))
					{
						result.valuesByDimension[text2] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
					}
				}
				continue;
			}
			string key;
			string value;
			if (!string.IsNullOrWhiteSpace(text2) && TrySplitKeyValue(text3, out key, out value))
			{
				key = key.ToUpperInvariant();
				if (key.StartsWith(text + "-", StringComparison.OrdinalIgnoreCase))
				{
					result.valuesByDimension[text2][key] = value.Trim();
				}
			}
		}
		return result;
	}

	private static string GetSpecialZoneSignalValue(string dimension)
	{
		if (!string.IsNullOrWhiteSpace(dimension))
		{
			if (string.Equals(dimension, "languages", StringComparison.OrdinalIgnoreCase) || string.Equals(dimension, "language", StringComparison.OrdinalIgnoreCase))
			{
				return GetDeviceLanguageCode();
			}
			if (string.Equals(dimension, "timezones", StringComparison.OrdinalIgnoreCase) || string.Equals(dimension, "timezone", StringComparison.OrdinalIgnoreCase))
			{
				return GetDeviceTimeZoneId();
			}
		}
		return null;
	}

	private static string GetDeviceLanguageCode()
	{
		try
		{
			string twoLetterISOLanguageName = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
			if (!string.IsNullOrWhiteSpace(twoLetterISOLanguageName) && twoLetterISOLanguageName.Length == 2)
			{
				return twoLetterISOLanguageName.Trim().ToLowerInvariant();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[AgeGate] Unable to read CurrentUICulture language: " + ex.Message);
		}
		try
		{
			string twoLetterISOLanguageName2 = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
			if (!string.IsNullOrWhiteSpace(twoLetterISOLanguageName2) && twoLetterISOLanguageName2.Length == 2)
			{
				return twoLetterISOLanguageName2.Trim().ToLowerInvariant();
			}
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[AgeGate] Unable to read CurrentCulture language: " + ex2.Message);
		}
		return null;
	}

	private static string GetDeviceTimeZoneId()
	{
		try
		{
			using (AndroidJavaClass androidJavaClass = new AndroidJavaClass("java.util.TimeZone"))
			{
				using (AndroidJavaObject androidJavaObject = androidJavaClass.CallStatic<AndroidJavaObject>("getDefault", new object[0]))
				{
					string text = androidJavaObject.Call<string>("getID", new object[0]);
					if (!string.IsNullOrWhiteSpace(text))
					{
						return text;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[AgeGate] Unable to read Android time zone: " + ex.Message);
		}
		try
		{
			return TimeZoneInfo.Local.Id;
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[AgeGate] Unable to read local time zone: " + ex2.Message);
		}
		return null;
	}

	private static bool TrySplitKeyValue(string line, out string key, out string value)
	{
		key = null;
		value = null;
		int num = line.IndexOf('=');
		if (num <= 0 || num >= line.Length - 1)
		{
			return false;
		}
		key = line.Substring(0, num).Trim();
		value = line.Substring(num + 1).Trim();
		return !string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value);
	}

	private static string BuildAgeKey(string country_code, string region)
	{
		string text = NormalizeCountryCode(country_code);
		if (string.IsNullOrWhiteSpace(region) || string.Equals(region.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
		{
			return text + "-ALL";
		}
		string text2 = region.Trim().ToUpperInvariant();
		if (text2.StartsWith(text + "-", StringComparison.OrdinalIgnoreCase))
		{
			return text2;
		}
		return text + "-" + text2;
	}

	private static string NormalizeCountryCode(string country_code)
	{
		if (string.IsNullOrWhiteSpace(country_code))
		{
			return "";
		}
		return country_code.Trim().ToUpperInvariant();
	}

	private void ShowAgeAsk()
	{
		prompt_mode = age_gate_prompt_mode.self_declaration;
		string text = TranslationControl.Instance.TranslateGeneral("Are you at least 13 years old?", "GUI");
		text = text.Replace("13", "<b>" + PlayerPrefs.GetInt("age_gate_min_age") + "</b>");
		text_yes.text = TranslationControl.Instance.TranslateGeneral("Yes", "GUI");
		text_no.text = TranslationControl.Instance.TranslateGeneral("No", "GUI");
		obj_yes_no.SetActive(true);
		obj_loading_spinner.SetActive(false);
		text_body.text = text;
	}

	private void ShowAgeVerificationRequired()
	{
		prompt_mode = age_gate_prompt_mode.verification_required;
		text_yes.text = TranslationControl.Instance.TranslateGeneral("Open Google Play", "GUI");
		text_no.text = TranslationControl.Instance.TranslateGeneral("Try Again", "GUI");
		obj_yes_no.SetActive(true);
		obj_loading_spinner.SetActive(false);
		text_body.text = TranslationControl.Instance.TranslateGeneral("Verify your age in Google Play, then return and try again.", "GUI");
	}

	public void PressYes()
	{
		if (prompt_mode == age_gate_prompt_mode.verification_required)
		{
			Application.OpenURL("market://details?id=" + Application.identifier);
			return;
		}
		PlayerPrefs.SetString("age_gate", "is_adult");
		PlayerPrefs.Save();
		AdvertControl.Instance.ShouldLoadAdsAtAll();
		PopupControl.Instance.WriteAcceptedTerms();
		CloseWindow();
	}

	public void PressNo()
	{
		if (prompt_mode == age_gate_prompt_mode.verification_required)
		{
			QueryAgeSignals();
			return;
		}
		PlayerPrefs.SetString("age_gate", "is_child");
		PlayerPrefs.Save();
		PopupControl.Instance.ActuallyShowTermsAndConditions();
		CloseWindow();
	}

	private void CloseWindow()
	{
		AdvertControl.Instance.OnAgeGateComplete();
		MenuController.Instance.age_gate_window.SetActive(false);
	}
}
