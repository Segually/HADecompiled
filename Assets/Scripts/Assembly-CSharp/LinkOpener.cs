using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(TMP_Text))]
public class LinkOpener : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
	private TMP_Text _tmp;

	private void Awake()
	{
	}

	public void OnPointerClick(PointerEventData eventData)
	{
	}

	private bool IsValidUrl(string url)
	{
		return false;
	}

	private bool HasMethod(string methodName)
	{
		return false;
	}

	private void EighteenClicks()
	{
	}
}
