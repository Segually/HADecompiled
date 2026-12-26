using System.Collections;
using System.Collections.Generic;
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
			return default;
		}

		public static AgeRequirement AnyAge()
		{
			return default;
		}

		public static AgeRequirement MinimumAge(int age)
		{
			return default;
		}

		public static AgeRequirement Ignored()
		{
			return default;
		}
	}

	private const int DefaultMinimumAge = 13;

	private const string AnyAgeValue = "ANY_AGE";

	private const string PlatformVerifiesValue = "PLATFORM_VERIFIES";

	private const string BannedValue = "BANNED";

	private const string ModeAverageAgeResourceName = "ages-modeAverage";

	private const string SpecialZonesResourceName = "ages-specialZones";

	public static readonly string[] AgeResourceNames;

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
	}

	private bool ShouldUseAgeSignals()
	{
		return false;
	}

	private void BeginConfiguredAgeGateFlow()
	{
	}

	private void DetermineLocation(bool continue_with_age_signals)
	{
	}

	public IEnumerator GetLocationData()
	{
		return null;
	}

	private void QueryAgeSignals()
	{
	}

	private IEnumerator TimeoutAgeSignalRequest(int request_id, float seconds)
	{
		return null;
	}

	private AgeSignals.Result CreateAgeSignalTimeoutResult()
	{
		return null;
	}

	private void OnAgeSignalsComplete(int request_id, AgeSignals.Result result)
	{
	}

	private static AgeGateAgeConfig LoadCountrySpecificAgeConfig(string country_code, string region_code)
	{
		return default;
	}

	private static AgeRequirement LoadCountrySpecificAgeFromResource(string resourceName, string country_code, string region_code)
	{
		return default;
	}

	private static Dictionary<string, AgeRequirement> LoadAgeDictionary(string resourceName)
	{
		return null;
	}

	private static int LoadAverageAgeUsingModeMethod()
	{
		return 0;
	}

	private static int LoadAverageAgeUsingModeMethodOrDefault(int fallbackAge)
	{
		return 0;
	}

	private static string ResolveAgeGateRegion(string country_code)
	{
		return null;
	}

	private static HashSet<string> LoadSpecialAgeRegions(string country_code)
	{
		return null;
	}

	private static SpecialZoneData LoadSpecialZoneData(string country_code)
	{
		return default;
	}

	private static string GetSpecialZoneSignalValue(string dimension)
	{
		return null;
	}

	private static string GetDeviceLanguageCode()
	{
		return null;
	}

	private static string GetDeviceTimeZoneId()
	{
		return null;
	}

	private static bool TrySplitKeyValue(string line, out string key, out string value)
	{
		key = null;
		value = null;
		return false;
	}

	private static string BuildAgeKey(string country_code, string region)
	{
		return null;
	}

	private static string NormalizeCountryCode(string country_code)
	{
		return null;
	}

	private void ShowAgeAsk()
	{
	}

	private void ShowAgeVerificationRequired()
	{
	}

	public void PressYes()
	{
	}

	public void PressNo()
	{
	}

	private void CloseWindow()
	{
	}
}
