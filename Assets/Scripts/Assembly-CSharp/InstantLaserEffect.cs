using UnityEngine;

public class InstantLaserEffect : MonoBehaviour
{
	private const float LIFETIME_SECONDS = 0.5f;

	private const float FADE_START_LIFE = 0.66f;

	private const float DRIFT_UP_SPEED = 1f;

	private const float OUTER_WIDTH = 0.25f;

	private const float INNER_WIDTH = 0.1f;

	private const float WIDTH_FULL_LIFE = 0.2f;

	private const float WIDTH_END_MULTIPLIER = 1.2f;

	private LineRenderer outer_line;

	private LineRenderer inner_line;

	private Material outer_material;

	private Material inner_material;

	private GameObject outer_line_obj;

	private GameObject inner_line_obj;

	private Vector3 start_pos;

	private Vector3 end_pos;

	private Color outer_color;

	private Color inner_color;

	private float elapsed;

	public void Init(Vector3 start_pos, Vector3 end_pos, Color outer_color, Color inner_color)
	{
	}

	private void Update()
	{
	}

	private void UpdateVisuals()
	{
	}

	private float EvaluateWidthFactor(float life)
	{
		return 0f;
	}

	private float EvaluateFadeFactor(float life)
	{
		return 0f;
	}

	private void SetupLineRenderer(LineRenderer line, float width, int sorting_order, Color line_color, out Material line_material)
	{
		line_material = null;
	}

	private Color WithAlpha(Color color, float alpha)
	{
		return default;
	}

	private void OnDestroy()
	{
	}
}
