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
		_targetObj = targetObj;
		_buttonType = TpButtonType.Interact;
	}

	public void BindTarget(GameObject targetObj, TpButtonType buttonType)
	{
		_targetObj = targetObj;
		_buttonType = buttonType;
	}

	public void OnClicked()
	{
		if (MovementInteractionControl.Instance == null || _targetObj == null)
		{
			return;
		}
		MovementInteractionThirdPerson thirdPerson = MovementInteractionControl.Instance._thirdPerson;
		if (_buttonType == TpButtonType.Attack)
		{
			thirdPerson.PlayerClickedThirdPersonAttackButton(_targetObj);
		}
		else
		{
			thirdPerson.PlayerClickedThirdPersonInteractButton(_targetObj);
		}
	}
}
