using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ThirdPersonInteractButton : MonoBehaviour
{
	public enum TpButtonType
	{
		Interact = 0,
		Attack = 1
	}

	public TextMeshProUGUI labelText;

	public Image handImage;

	public CanvasGroup canvasGroup;

	private GameObject _targetObj;

	private TpButtonType _buttonType;

	public void BindTarget(GameObject targetObj)
	{
	}

	public void BindTarget(GameObject targetObj, TpButtonType buttonType)
	{
	}

	public void OnClicked()
	{
	}
}
