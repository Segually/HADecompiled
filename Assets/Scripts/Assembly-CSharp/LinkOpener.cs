using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(TMP_Text))]
public class LinkOpener : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
	private TMP_Text _tmp;

	private void Awake()
	{
		_tmp = GetComponent<TMP_Text>();
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		int num = TMP_TextUtilities.FindIntersectingLink(_tmp, eventData.position, eventData.pressEventCamera);
		if (num != -1)
		{
			string linkID = _tmp.textInfo.linkInfo[num].GetLinkID();
			if (IsValidUrl(linkID))
			{
				Application.OpenURL(linkID);
			}
			else if (HasMethod(linkID))
			{
				Invoke(linkID, 0f);
			}
			else
			{
				Debug.LogWarning("<link> ID '" + linkID + "' is not a URL or method on " + base.name);
			}
		}
	}

	private bool IsValidUrl(string url)
	{
		return Uri.IsWellFormedUriString(url, UriKind.Absolute);
	}

	private bool HasMethod(string methodName)
	{
		return GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
	}

	private void EighteenClicks()
	{
		if (PopupControl.Instance.checking_for_eighteen_clicks)
		{
			PopupControl.Instance.header_clicks++;
		}
	}
}
