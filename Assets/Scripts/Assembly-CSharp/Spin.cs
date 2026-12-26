using UnityEngine;

public class Spin : MonoBehaviour
{
	public enum axis
	{
		up = 0,
		forward = 1,
		right = 2
	}

	public float scale;

	public bool dont_spin;

	public float override_speed;

	private float spinrate;

	private float initY;

	public axis spin_axis;

	private void Start()
	{
		if (dont_spin)
		{
			spinrate = 0f;
		}
		else if (override_speed == 0f)
		{
			spinrate = 0.5f;
		}
		else
		{
			spinrate = override_speed;
		}
		initY = base.transform.localPosition.y;
		if (scale == 0f)
		{
			scale = 1f;
		}
	}


	private void Update()
	{
		base.transform.localPosition = new Vector3(base.transform.localPosition.x, initY + scale * Mathf.Sin(Time.time * 3f) * 0.1f, base.transform.localPosition.z);
		if (!Mathf.Approximately(0f, spinrate))
		{
			float angle = spinrate * (Time.deltaTime / Time.fixedDeltaTime);
			if (spin_axis == axis.right)
			{
				base.transform.Rotate(Vector3.right, angle);
			}
			else if (spin_axis == axis.forward)
			{
				base.transform.Rotate(Vector3.forward, angle);
			}
			else if (spin_axis == axis.up)
			{
				base.transform.Rotate(Vector3.up, angle);
			}
		}
	}
}
