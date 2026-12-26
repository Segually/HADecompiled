using System.Collections.Generic;
using UnityEngine;

public class TranslationControl : MonoBehaviour
{
	public enum languages
	{
		English = 0,
		Russian = 1,
		Portuguese = 2,
		Indonesian = 3,
		Spanish = 4,
		Thai = 5,
		Arabic = 6,
		German = 7,
		Japanese = 8,
		Korean = 9,
		Polish = 10,
		Turkish = 11,
		Vietnamese = 12,
		French = 13,
		Italian = 14
	}

	public static TranslationControl Instance;

	public languages use_language;

	public string TranslateItemName(string item_name)
	{
		string text = item_name;
		switch (use_language)
		{
		case languages.Russian:
			text = ResourceControl.Instance.GetStringFromItemFile(item_name, "Name_RUS");
			break;
		case languages.Portuguese:
			text = ResourceControl.Instance.GetStringFromItemFile(item_name, "Name_POR");
			break;
		case languages.Indonesian:
			text = ResourceControl.Instance.GetStringFromItemFile(item_name, "Name_IND");
			break;
		case languages.Spanish:
			text = ResourceControl.Instance.GetStringFromItemFile(item_name, "Name_SPN");
			break;
		case languages.Thai:
			text = ResourceControl.Instance.GetStringFromItemFile(item_name, "Name_TAI");
			break;
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text;
		}
		return item_name;
	}

	public string TranslateGeneral(string text, string file)
	{
		string text2;
		switch (use_language)
		{
		case languages.English:
			return text;
		case languages.Russian:
			text2 = "Russian";
			break;
		case languages.Portuguese:
			text2 = "Portuguese";
			break;
		case languages.Indonesian:
			text2 = "Indonesian";
			break;
		case languages.Spanish:
			text2 = "Spanish";
			break;
		case languages.Thai:
			text2 = "Thai";
			break;
		default:
			text2 = "";
			break;
		}
		bool file_exists = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines("lang-" + text2 + "/" + text2 + "-" + file, ref file_exists);
		if (file_exists)
		{
			bool flag = false;
			for (int i = 0; i < textFileLines.Count; i++)
			{
				if (!Startup.StringNullOrWhitespace(textFileLines[i]) && !(textFileLines[i] == "-"))
				{
					if (flag)
					{
						return textFileLines[i];
					}
					flag = textFileLines[i] == text;
				}
			}
		}
		return text;
	}

	public string TranslateGeneralBackwards(string text, string file)
	{
		string result = "???";
		string text2;
		switch (use_language)
		{
		case languages.English:
			return text;
		case languages.Russian:
			text2 = "Russian";
			break;
		case languages.Portuguese:
			text2 = "Portuguese";
			break;
		case languages.Indonesian:
			text2 = "Indonesian";
			break;
		case languages.Spanish:
			text2 = "Spanish";
			break;
		case languages.Thai:
			text2 = "Thai";
			break;
		default:
			text2 = "";
			break;
		}
		bool file_exists = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines("lang-" + text2 + "/" + text2 + "-" + file, ref file_exists);
		if (file_exists)
		{
			for (int i = 0; i < textFileLines.Count; i++)
			{
				if (!Startup.StringNullOrWhitespace(textFileLines[i]) && !(textFileLines[i] == "-"))
				{
					if (textFileLines[i] == text)
					{
						return result;
					}
					result = textFileLines[i];
				}
			}
		}
		return text;
	}


	public void Init()
	{
		TryResolveLanguageViaLocale();
		MenuController.curr_sub_text_expression = UnityEngine.Random.Range(0, 88);
		AdvertUtils.Instance.TranslateMysteryBoxText();
	}


	public void TryResolveLanguageViaLocale()
	{
		if (PlayerPrefs.GetInt("detect_language_initial2") != 1)
		{
			switch (System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName.ToUpper())
			{
			case "EN":
				PlayerData.Instance.SetGlobalString("LANG", "ENGLISH");
				break;
			case "TH":
				PlayerData.Instance.SetGlobalString("LANG", "THAI");
				break;
			case "KO":
				PlayerData.Instance.SetGlobalString("LANG", "KOREAN");
				break;
			case "PL":
				PlayerData.Instance.SetGlobalString("LANG", "POLISH");
				break;
			case "ES":
				PlayerPrefs.SetString("LANG", "SPANISH");
				break;
			case "TR":
				PlayerData.Instance.SetGlobalString("LANG", "TURKISH");
				break;
			case "DE":
				PlayerData.Instance.SetGlobalString("LANG", "GERMAN");
				break;
			case "AR":
				PlayerData.Instance.SetGlobalString("LANG", "ARABIC");
				break;
			case "PT":
				PlayerPrefs.SetString("LANG", "PORTUGUESE");
				break;
			case "JA":
				PlayerData.Instance.SetGlobalString("LANG", "JAPANESE");
				break;
			case "ID":
				PlayerPrefs.SetString("LANG", "INDONESIAN");
				break;
			case "VI":
				PlayerData.Instance.SetGlobalString("LANG", "VIETNAMESE");
				break;
			case "IT":
				PlayerData.Instance.SetGlobalString("LANG", "ITALIAN");
				break;
			case "RU":
				PlayerPrefs.SetString("LANG", "RUSSIAN");
				break;
			case "FR":
				PlayerData.Instance.SetGlobalString("LANG", "FRENCH");
				break;
			default:
				PlayerData.Instance.SetGlobalString("LANG", "ENGLISH");
				break;
			}
			PlayerPrefs.SetInt("detect_language_initial2", 1);
		}
		switch (PlayerData.Instance.GetGlobalString("LANG"))
		{
		case "RUSSIAN":
			use_language = (languages)1;
			break;
		case "PORTUGUESE":
			use_language = (languages)2;
			break;
		case "INDONESIAN":
			use_language = (languages)3;
			break;
		case "SPANISH":
			use_language = (languages)4;
			break;
		case "THAI":
			use_language = (languages)5;
			break;
		case "ARABIC":
			use_language = (languages)6;
			break;
		case "GERMAN":
			use_language = (languages)7;
			break;
		case "JAPANESE":
			use_language = (languages)8;
			break;
		case "KOREAN":
			use_language = (languages)9;
			break;
		case "POLISH":
			use_language = (languages)10;
			break;
		case "TURKISH":
			use_language = (languages)11;
			break;
		case "VIETNAMESE":
			use_language = (languages)12;
			break;
		case "FRENCH":
			use_language = (languages)13;
			break;
		case "ITALIAN":
			use_language = (languages)14;
			break;
		default:
			use_language = (languages)0;
			break;
		}
	}
}
