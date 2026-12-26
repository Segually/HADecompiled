using UnityEngine;

public class MovementInteractionTopDown : MonoBehaviour
{
	private MovementInteractionControl _ctrl;

	private bool _topDownClickBeingHeld;

	private bool _processedClickStart;

	private bool _processedClickRelease;

	private Vector3 _previousStepClickedAt;

	private int _rapidClickCount;

	private bool _shownRapidClickDisplay;

	public void Initialize(MovementInteractionControl control)
	{
	}

	public void OnCameraModeChanged(CameraAnglesControl.camera_mode from, CameraAnglesControl.camera_mode to)
	{
	}

	public void FrameUpdate()
	{
	}

	public void FixedTick()
	{
	}

	private bool ShouldProcessTopDownClickLogic()
	{
		return false;
	}

	private void ManuallySelectedTarget(bool on_cast_projectile_at_enemies, bool on_cast_projectile_at_allies, bool on_pick_companion_target)
	{
	}

	private void OnClickFloorTopDown(bool allow_combat)
	{
	}
}
