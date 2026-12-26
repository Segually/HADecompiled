using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GamepadInput : MonoBehaviour
{
	public static GamepadInput Instance;

	private float orbitSensitivity;

	private float orbitPitchMinDeg;

	private float orbitPitchMaxDeg = 80f;

	private bool invertY;

	private bool normalizeTouchOrbitByDpi = true;

	private float touchOrbitSensitivityDegPerInch = 60f;

	private float touchOrbitSensitivityDegPerPixelFallback = 0.15f;

	private bool ignoreOrbitStartOverUI = true;

	private bool orbitActive;

	private int orbitPointerId = -999;

	private int orbitMouseButton = -1;

	private float orbitYawDeg;

	private float orbitPitchDeg;

	private float orbitRadius = 1f;

	[SerializeField]
	private bool enableOnScreenJoystick = true;

	[SerializeField]
	private float joystickMaxRadiusPercentOfBg = 0.35f;

	[SerializeField]
	private float joystickDeadZone = 0.05f;

	[SerializeField]
	private bool showJoystickLine = true;

	[SerializeField]
	private Color joystickLineColor = Color.white;

	[SerializeField]
	private float joystickLineThicknessRelativeToInner = 0.18f;

	[SerializeField]
	private float joystickLineMinThickness = 2f;

	[SerializeField]
	private Sprite joystickLineSprite;

	[SerializeField]
	private bool joystickLinePreserveAspect;

	[SerializeField]
	private float joystickLineMinVisibleLength = 0.5f;

	private bool joystickMoveActive;

	private int joystickPointerId = -999;

	private Vector2 joystickStartLocalBg;

	private Vector2 joystickDeltaLocalBg;

	private RectTransform joystickBgRect;

	private RectTransform joystickInnerRect;

	private Canvas joystickCanvas;

	private Camera joystickUICamera;

	private RectTransform joystickLineRect;

	private Image joystickLineImage;

	private bool cursorStateSaved;

	private CursorLockMode prevLockState;

	private bool prevCursorVisible;

	private float x_in;

	private float y_in;

	private string scene;

	public void Init()
	{
		SceneManager.activeSceneChanged += ChangedActiveScene;
		scene = SceneManager.GetActiveScene().name;
		TrySetDefaults();
		OnSensitivityChanged();
	}

	private void TrySetDefaults()
	{
		if (PlayerPrefs.GetInt("input_defaults_set") == 0)
		{
			PlayerPrefs.SetInt("third_person_input_sensitivity", 4);
			PlayerPrefs.SetInt("input_defaults_set", 1);
		}
	}

	public void OnSensitivityChanged()
	{
		switch (PlayerPrefs.GetInt("third_person_input_sensitivity"))
		{
		case 1:
			orbitSensitivity = 0.5f;
			break;
		case 2:
			orbitSensitivity = 1.16f;
			break;
		case 3:
			orbitSensitivity = 1.83f;
			break;
		case 4:
			orbitSensitivity = 2.5f;
			break;
		case 5:
			orbitSensitivity = 3.5f;
			break;
		case 6:
			orbitSensitivity = 4.5f;
			break;
		case 7:
			orbitSensitivity = 5.5f;
			break;
		}
	}

	private void OnDestroy()
	{
		if (orbitActive)
		{
			EndThirdPersonOrbit();
		}
		ResetOnScreenJoystickState();
	}

	public bool IsPlayerInputLockedByPerk()
	{
		if (GameController.Instance.player == null)
		{
			return false;
		}
		return GameController.Instance.player.GetComponent<PerkReceiver>().CheckPerkBoolApplied("Lock Input");
	}

	public bool ShouldProcessThirdPersonInput()
	{
		if (WindowControl.Instance.ScreenInUse() || ConstructionControl.Instance.done_button_context != 0)
		{
			return false;
		}
		if (!Application.isEditor)
		{
			return true;
		}
		return !ConsoleControl.Instance.console_open && !DevBuildControl.Instance.disable_movement;
	}

	public bool ShouldProcessTopDownInput()
	{
		if (WindowControl.Instance.ScreenInUse())
		{
			return false;
		}
		if (!Application.isEditor)
		{
			return true;
		}
		return !ConsoleControl.Instance.console_open && !DevBuildControl.Instance.disable_movement;
	}

	private void ChangedActiveScene(Scene current, Scene next)
	{
		scene = next.name;
		if (orbitActive && scene != "Game")
		{
			EndThirdPersonOrbit();
		}
		if (scene != "Game")
		{
			ResetOnScreenJoystickState();
		}
	}

	public Vector3 GetMousePosition()
	{
		return Input.mousePosition;
	}

	public bool GetLMB()
	{
		return Input.GetMouseButton(0);
	}

	public bool GetLMBDown()
	{
		return Input.GetMouseButtonDown(0);
	}

	public bool GetRMB()
	{
		return Input.GetMouseButton(1);
	}

	public bool GetRMBDown()
	{
		return Input.GetMouseButtonDown(1);
	}

	public bool GetRMBUp()
	{
		return Input.GetMouseButtonUp(1);
	}

	public bool GetLMBUp()
	{
		return Input.GetMouseButtonUp(0);
	}

	public bool GetKeyDown(KeyCode key)
	{
		return Input.GetKeyDown(key);
	}

	public bool GetKeyUp(KeyCode key)
	{
		return Input.GetKeyUp(key);
	}

	public bool GetKey(KeyCode key)
	{
		return Input.GetKey(key);
	}

	private void Update()
	{
		if (scene != "Game")
		{
			if (orbitActive)
			{
				EndThirdPersonOrbit();
			}
			ResetOnScreenJoystickState();
			return;
		}
		bool flag = ((CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.third_person) ? ShouldProcessThirdPersonInput() : (CameraAnglesControl.Instance.curr_camera_mode_ == CameraAnglesControl.camera_mode.top_down && ShouldProcessTopDownInput()));
		HandleThirdPersonOrbit(flag);
		if (CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person)
		{
			x_in = 0f;
			y_in = 0f;
			if (orbitActive)
			{
				EndThirdPersonOrbit();
			}
			ResetOnScreenJoystickState();
			return;
		}
		Vector2 moveOut = Vector2.zero;
		if (flag && enableOnScreenJoystick)
		{
			if (!UpdateOnScreenJoystickMovement(ref moveOut))
			{
				moveOut = ReadKeyboardWASD();
				if (moveOut != Vector2.zero)
				{
					GameplayGUIControl.Instance.HideJoystickExampleGraphic();
				}
			}
		}
		else
		{
			ResetOnScreenJoystickState();
			if (flag)
			{
				moveOut = ReadKeyboardWASD();
				if (moveOut != Vector2.zero)
				{
					GameplayGUIControl.Instance.HideJoystickExampleGraphic();
				}
			}
		}
		if (IsPlayerInputLockedByPerk())
		{
			moveOut = Vector2.zero;
		}
		if (MovementInteractionControl.Instance != null)
		{
			MovementInteractionThirdPerson thirdPerson = MovementInteractionControl.Instance._thirdPerson;
			if (thirdPerson.IsThirdPersonLockPhase2Active() && moveOut != Vector2.zero)
			{
				thirdPerson.CancelThirdPersonLockByMovementInput();
			}
			if (thirdPerson.IsThirdPersonMovementLockActive())
			{
				x_in = 0f;
				y_in = 0f;
				return;
			}
		}
		x_in = Mathf.Clamp(moveOut.x, -1f, 1f);
		y_in = Mathf.Clamp(moveOut.y, -1f, 1f);
	}

	private void FixedUpdate()
	{
		if (scene != "Game" || CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person || !ShouldProcessThirdPersonInput())
		{
			return;
		}
		if (MovementInteractionControl.Instance != null && MovementInteractionControl.Instance._thirdPerson.IsThirdPersonMovementLockActive())
		{
			return;
		}
		if (!(GameController.Instance.player != null))
		{
			return;
		}
		CreatureBrainLocalPlayer component = GameController.Instance.player.GetComponent<CreatureBrainLocalPlayer>();
		if (x_in == 0f && y_in == 0f)
		{
			if (!IsPlayerInputLockedByPerk() && !GameController.Instance.player.GetComponent<SharedCreature>().isQuickTagging)
			{
				component.StopEverything();
			}
			return;
		}
		Vector3 vector = CameraAnglesControl.Instance.mainCamera.transform.rotation * Vector3.right;
		Vector3 vector2 = CameraAnglesControl.Instance.mainCamera.transform.rotation * Vector3.forward;
		Vector3 vector3 = vector * x_in + vector2 * y_in;
		vector3.y = 0f;
		vector3 = vector3.normalized;
		component.SelectMovePosition(GameController.Instance.player.transform.position + vector3 * 5f);
	}

	private Vector2 ReadKeyboardWASD()
	{
		float y = (Input.GetKey(KeyCode.W) ? 1f : (Input.GetKey(KeyCode.S) ? (-1f) : 0f));
		float x = (Input.GetKey(KeyCode.A) ? (-1f) : (Input.GetKey(KeyCode.D) ? 1f : 0f));
		return new Vector2(x, y);
	}

	private void CacheJoystickRefsIfNeeded()
	{
		if (GameplayGUIControl.Instance == null)
		{
			return;
		}
		if (joystickBgRect == null && GameplayGUIControl.Instance.on_screen_joystick_bg != null)
		{
			joystickBgRect = GameplayGUIControl.Instance.on_screen_joystick_bg.GetComponent<RectTransform>();
		}
		if (joystickInnerRect == null && GameplayGUIControl.Instance.on_screen_joystick_inner != null)
		{
			joystickInnerRect = GameplayGUIControl.Instance.on_screen_joystick_inner.GetComponent<RectTransform>();
		}
		if (joystickBgRect != null && joystickCanvas == null)
		{
			joystickCanvas = joystickBgRect.GetComponentInParent<Canvas>();
			if (joystickCanvas != null && joystickCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
			{
				joystickUICamera = joystickCanvas.worldCamera;
			}
			else
			{
				joystickUICamera = null;
			}
		}
	}

	private bool JoystickUiAvailableAndActive()
	{
		if (!enableOnScreenJoystick)
		{
			return false;
		}
		CacheJoystickRefsIfNeeded();
		if (GameplayGUIControl.Instance == null || GameplayGUIControl.Instance.on_screen_joystick_bg == null || !GameplayGUIControl.Instance.on_screen_joystick_bg.activeInHierarchy)
		{
			return false;
		}
		return joystickBgRect != null;
	}

	private float GetJoystickReferenceRadiusLocalBg()
	{
		return Mathf.Max(joystickMaxRadiusPercentOfBg * Mathf.Min(joystickBgRect.rect.width, joystickBgRect.rect.height), 0.0001f);
	}

	private bool IsScreenPointInsideJoystickBg(Vector2 screenPoint)
	{
		return RectTransformUtility.RectangleContainsScreenPoint(joystickBgRect, screenPoint, joystickUICamera);
	}

	private bool ScreenPointToLocalInJoystickBg(Vector2 screenPoint, out Vector2 localPointBg)
	{
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBgRect, screenPoint, joystickUICamera, out localPointBg);
	}

	private void BeginOnScreenJoystick(int pointerId, Vector2 screenPoint)
	{
		joystickPointerId = pointerId;
		joystickMoveActive = true;
		if (!ScreenPointToLocalInJoystickBg(screenPoint, out joystickStartLocalBg))
		{
			joystickStartLocalBg = Vector2.zero;
		}
		joystickDeltaLocalBg = Vector2.zero;
		if (GameplayGUIControl.Instance != null && GameplayGUIControl.Instance.on_screen_joystick_inner != null)
		{
			GameplayGUIControl.Instance.on_screen_joystick_inner.SetActive(true);
		}
		if (joystickInnerRect != null)
		{
			joystickInnerRect.anchoredPosition = joystickStartLocalBg;
		}
		if (showJoystickLine)
		{
			EnsureJoystickLineObject();
			SetJoystickLineActive(true);
			UpdateJoystickLineVisual(joystickStartLocalBg, joystickStartLocalBg);
		}
		else
		{
			SetJoystickLineActive(false);
		}
	}

	private void UpdateOnScreenJoystick(Vector2 screenPoint, ref Vector2 moveOut)
	{
		Vector2 localPointBg;
		if (!ScreenPointToLocalInJoystickBg(screenPoint, out localPointBg))
		{
			localPointBg = joystickStartLocalBg;
		}
		joystickDeltaLocalBg = localPointBg - joystickStartLocalBg;
		float joystickReferenceRadiusLocalBg = GetJoystickReferenceRadiusLocalBg();
		Vector2 vector = Vector2.zero;
		if (joystickDeltaLocalBg.magnitude >= joystickReferenceRadiusLocalBg * joystickDeadZone)
		{
			vector = joystickDeltaLocalBg.normalized;
		}
		moveOut.x = Mathf.Clamp(vector.x, -1f, 1f);
		moveOut.y = Mathf.Clamp(vector.y, -1f, 1f);
		if (moveOut != Vector2.zero)
		{
			GameplayGUIControl.Instance.HideJoystickExampleGraphic();
		}
		if (joystickInnerRect != null)
		{
			joystickInnerRect.anchoredPosition = joystickStartLocalBg + joystickDeltaLocalBg;
		}
		if (showJoystickLine && joystickLineRect != null)
		{
			UpdateJoystickLineVisual(joystickStartLocalBg, joystickStartLocalBg + joystickDeltaLocalBg);
		}
	}

	private void EndOnScreenJoystick()
	{
		joystickMoveActive = false;
		joystickPointerId = -999;
		joystickStartLocalBg = Vector2.zero;
		joystickDeltaLocalBg = Vector2.zero;
		if (GameplayGUIControl.Instance != null && GameplayGUIControl.Instance.on_screen_joystick_inner != null)
		{
			GameplayGUIControl.Instance.on_screen_joystick_inner.SetActive(false);
		}
		SetJoystickLineActive(false);
	}

	private void ResetOnScreenJoystickState()
	{
		if (joystickMoveActive)
		{
			EndOnScreenJoystick();
		}
		else
		{
			SetJoystickLineActive(false);
		}
	}

	private bool UpdateOnScreenJoystickMovement(ref Vector2 moveOut)
	{
		moveOut = Vector2.zero;
		if (!JoystickUiAvailableAndActive())
		{
			ResetOnScreenJoystickState();
			return false;
		}
		if (Input.touchCount < 1)
		{
			if (!joystickMoveActive)
			{
				if (!Input.GetMouseButtonDown(0))
				{
					return false;
				}
				Vector2 vector = Input.mousePosition;
				if (!IsScreenPointInsideJoystickBg(vector))
				{
					return false;
				}
				BeginOnScreenJoystick(-1, vector);
				UpdateOnScreenJoystick(vector, ref moveOut);
				return true;
			}
			if (joystickPointerId == -1 && !Input.GetMouseButtonUp(0) && Input.GetMouseButton(0))
			{
				UpdateOnScreenJoystick(Input.mousePosition, ref moveOut);
				return true;
			}
		}
		else
		{
			if (!joystickMoveActive)
			{
				for (int i = 0; i < Input.touchCount; i++)
				{
					Touch touch = Input.GetTouch(i);
					if (touch.phase == TouchPhase.Began && IsScreenPointInsideJoystickBg(touch.position))
					{
						BeginOnScreenJoystick(touch.fingerId, touch.position);
						UpdateOnScreenJoystick(touch.position, ref moveOut);
						return true;
					}
				}
				return false;
			}
			for (int j = 0; j < Input.touchCount; j++)
			{
				Touch touch2 = Input.GetTouch(j);
				if (touch2.fingerId == joystickPointerId)
				{
					if (touch2.phase != TouchPhase.Ended && touch2.phase != TouchPhase.Canceled)
					{
						UpdateOnScreenJoystick(touch2.position, ref moveOut);
						return true;
					}
					break;
				}
			}
		}
		EndOnScreenJoystick();
		moveOut = Vector2.zero;
		return true;
	}

	private void EnsureJoystickLineObject()
	{
		CacheJoystickRefsIfNeeded();
		if (joystickBgRect == null)
		{
			return;
		}
		if (joystickLineRect != null && joystickLineImage != null)
		{
			TryOrderLineUnderInner();
			return;
		}
		GameObject gameObject = new GameObject("on-screen joystick line");
		gameObject.layer = joystickBgRect.gameObject.layer;
		joystickLineRect = gameObject.AddComponent<RectTransform>();
		joystickLineImage = gameObject.AddComponent<Image>();
		Transform parent = joystickBgRect;
		if (joystickInnerRect != null && joystickInnerRect.parent != null)
		{
			parent = joystickInnerRect.parent;
		}
		joystickLineRect.SetParent(parent, false);
		joystickLineRect.anchorMin = new Vector2(0.5f, 0.5f);
		joystickLineRect.anchorMax = new Vector2(0.5f, 0.5f);
		joystickLineRect.pivot = new Vector2(0f, 0.5f);
		joystickLineRect.anchoredPosition = Vector2.zero;
		joystickLineRect.localRotation = Quaternion.identity;
		joystickLineRect.localScale = Vector3.one;
		joystickLineImage.sprite = joystickLineSprite;
		joystickLineImage.color = joystickLineColor;
		joystickLineImage.raycastTarget = false;
		joystickLineImage.preserveAspect = joystickLinePreserveAspect;
		joystickLineImage.type = Image.Type.Simple;
		TryOrderLineUnderInner();
		joystickLineRect.gameObject.SetActive(false);
	}

	private void TryOrderLineUnderInner()
	{
		if (joystickLineRect == null)
		{
			return;
		}
		if (joystickInnerRect == null)
		{
			joystickLineRect.SetAsFirstSibling();
			return;
		}
		int num = Mathf.Max(0, joystickInnerRect.GetSiblingIndex() - 1);
		if (joystickLineRect.GetSiblingIndex() != num)
		{
			joystickLineRect.SetSiblingIndex(num);
		}
	}

	private void SetJoystickLineActive(bool active)
	{
		if (!(joystickLineRect == null))
		{
			bool flag = showJoystickLine && active;
			if (joystickLineRect.gameObject.activeSelf != flag)
			{
				joystickLineRect.gameObject.SetActive(flag);
			}
		}
	}

	private float GetJoystickLineThickness()
	{
		CacheJoystickRefsIfNeeded();
		float num = 0f;
		if (joystickInnerRect != null)
		{
			num = Mathf.Min(joystickInnerRect.rect.width, joystickInnerRect.rect.height);
		}
		if (!(num > 0f) && joystickBgRect != null)
		{
			num = Mathf.Min(joystickBgRect.rect.width, joystickBgRect.rect.height);
		}
		return Mathf.Max(Mathf.Max(num * joystickLineThicknessRelativeToInner, joystickLineMinThickness), 0.0001f);
	}

	private void UpdateJoystickLineVisual(Vector2 startLocal, Vector2 endLocal)
	{
		if (joystickLineRect == null || joystickLineImage == null)
		{
			return;
		}
		joystickLineImage.sprite = joystickLineSprite;
		joystickLineImage.color = joystickLineColor;
		joystickLineImage.preserveAspect = joystickLinePreserveAspect;
		Vector2 vector = endLocal - startLocal;
		float magnitude = vector.magnitude;
		if (magnitude < joystickLineMinVisibleLength)
		{
			SetJoystickLineActive(false);
			return;
		}
		SetJoystickLineActive(true);
		TryOrderLineUnderInner();
		float joystickLineThickness = GetJoystickLineThickness();
		float num = Mathf.Atan2(vector.y, vector.x);
		joystickLineRect.anchoredPosition = startLocal;
		joystickLineRect.sizeDelta = new Vector2(magnitude, joystickLineThickness);
		joystickLineRect.localRotation = Quaternion.Euler(0f, 0f, num * Mathf.Rad2Deg);
	}

	private void HandleThirdPersonOrbit(bool canProcessInput)
	{
		if (CameraAnglesControl.Instance.curr_camera_mode_ != CameraAnglesControl.camera_mode.third_person)
		{
			if (orbitActive)
			{
				EndThirdPersonOrbit();
			}
			return;
		}
		if (orbitActive)
		{
			if (orbitPointerId == -1)
			{
				if (canProcessInput && (uint)orbitMouseButton < 2u && Input.GetMouseButton(orbitMouseButton))
				{
					UpdateThirdPersonOrbitMouse();
					return;
				}
			}
			else
			{
				for (int i = 0; i < Input.touchCount; i++)
				{
					Touch touch = Input.GetTouch(i);
					if (touch.fingerId == orbitPointerId)
					{
						if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
						{
							UpdateThirdPersonOrbitTouch(touch);
							return;
						}
						break;
					}
				}
			}
			EndThirdPersonOrbit();
			return;
		}
		if (Input.touchCount > 0)
		{
			for (int j = 0; j < Input.touchCount; j++)
			{
				Touch touch2 = Input.GetTouch(j);
				if (touch2.phase == TouchPhase.Began && !ShouldBlockOrbitStartForScreenPoint(touch2.position, touch2.fingerId))
				{
					orbitPointerId = touch2.fingerId;
					orbitMouseButton = -1;
					BeginThirdPersonOrbit(false);
					return;
				}
			}
		}
		else
		{
			if (!canProcessInput)
			{
				return;
			}
			if (Input.GetMouseButtonDown(1) && !ShouldBlockOrbitStartForScreenPoint(Input.mousePosition, -1))
			{
				orbitPointerId = -1;
				orbitMouseButton = 1;
				BeginThirdPersonOrbit(true);
			}
			else if (Input.GetMouseButtonDown(0))
			{
				Vector2 screenPoint = Input.mousePosition;
				if (!ShouldBlockOrbitStartForScreenPoint(screenPoint, -1) && !(JoystickUiAvailableAndActive() && IsScreenPointInsideJoystickBg(screenPoint)))
				{
					orbitPointerId = -1;
					orbitMouseButton = 0;
					BeginThirdPersonOrbit(true);
				}
			}
		}
	}

	private bool ShouldBlockOrbitStartForScreenPoint(Vector2 screenPoint, int pointerId)
	{
		if (ignoreOrbitStartOverUI && EventSystem.current != null && ((pointerId == -1) ? EventSystem.current.IsPointerOverGameObject() : EventSystem.current.IsPointerOverGameObject(pointerId)))
		{
			return true;
		}
		return false;
	}

	private void BeginThirdPersonOrbit(bool isMouse)
	{
		orbitActive = true;
		if (isMouse && (!joystickMoveActive || joystickPointerId != -1))
		{
			SaveAndLockCursor();
		}
		Vector3 thirdPerson_cam_offset = CameraAnglesControl.Instance.thirdPerson_cam_offset;
		float num = thirdPerson_cam_offset.x * thirdPerson_cam_offset.x + thirdPerson_cam_offset.z * thirdPerson_cam_offset.z;
		orbitRadius = Mathf.Max(thirdPerson_cam_offset.magnitude, 0.0001f);
		orbitYawDeg = ((num > 1E-06f) ? (Mathf.Atan2(thirdPerson_cam_offset.x, thirdPerson_cam_offset.z) * Mathf.Rad2Deg) : 0f);
		orbitPitchDeg = Mathf.Clamp(Mathf.Atan2(thirdPerson_cam_offset.y, Mathf.Sqrt(num)) * Mathf.Rad2Deg, orbitPitchMinDeg, orbitPitchMaxDeg);
	}

	private void UpdateThirdPersonOrbitMouse()
	{
		float axisRaw = Input.GetAxisRaw("Mouse X");
		float axisRaw2 = Input.GetAxisRaw("Mouse Y");
		if (!Mathf.Approximately(axisRaw, 0f) || !Mathf.Approximately(axisRaw2, 0f))
		{
			ApplyOrbitDelta(axisRaw * orbitSensitivity, axisRaw2 * orbitSensitivity);
		}
	}

	private bool TryGetUsableScreenDpi(out float dpi)
	{
		dpi = Screen.dpi;
		return dpi >= 50f && dpi <= 1000f;
	}

	private void UpdateThirdPersonOrbitTouch(Touch t)
	{
		Vector2 deltaPosition = t.deltaPosition;
		if (deltaPosition.sqrMagnitude > 1E-06f)
		{
			float dpi = 0f;
			float num;
			float num2;
			float num3;
			if (normalizeTouchOrbitByDpi && TryGetUsableScreenDpi(out dpi))
			{
				num = touchOrbitSensitivityDegPerInch;
				num2 = deltaPosition.x / dpi * orbitSensitivity * num;
				num3 = deltaPosition.y / dpi * orbitSensitivity;
			}
			else
			{
				num = touchOrbitSensitivityDegPerPixelFallback;
				num2 = deltaPosition.x * orbitSensitivity * num;
				num3 = deltaPosition.y * orbitSensitivity;
			}
			ApplyOrbitDelta(num2, num3 * num);
		}
	}

	private void ApplyOrbitDelta(float dxScaled, float dyScaled)
	{
		float num = orbitYawDeg + dxScaled;
		float num2 = Mathf.Clamp(orbitPitchDeg + (invertY ? dyScaled : (0f - dyScaled)), orbitPitchMinDeg, orbitPitchMaxDeg);
		orbitYawDeg = num;
		orbitPitchDeg = num2;
		float num3 = Mathf.Cos(num2 * Mathf.Deg2Rad);
		CameraAnglesControl.Instance.thirdPerson_cam_offset = new Vector3(Mathf.Sin(num * Mathf.Deg2Rad) * num3 * orbitRadius, Mathf.Sin(num2 * Mathf.Deg2Rad) * orbitRadius, Mathf.Cos(num * Mathf.Deg2Rad) * num3 * orbitRadius);
	}

	private void EndThirdPersonOrbit()
	{
		orbitActive = false;
		orbitPointerId = -999;
		orbitMouseButton = -1;
		RestoreCursor();
	}

	private void SaveAndLockCursor()
	{
		if (!cursorStateSaved)
		{
			prevLockState = Cursor.lockState;
			prevCursorVisible = Cursor.visible;
			cursorStateSaved = true;
		}
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
	}

	private void RestoreCursor()
	{
		if (cursorStateSaved)
		{
			Cursor.lockState = prevLockState;
			Cursor.visible = prevCursorVisible;
			cursorStateSaved = false;
		}
	}
}
