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

	private Color outer_color = Color.white;

	private Color inner_color = Color.white;

	private float elapsed;

	public void Init(Vector3 start_pos, Vector3 end_pos, Color outer_color, Color inner_color)
	{
		this.start_pos = start_pos;
		this.end_pos = end_pos;
		this.outer_color = outer_color;
		this.inner_color = inner_color;
		outer_line_obj = new GameObject("OuterLine");
		outer_line_obj.transform.SetParent(base.transform, false);
		outer_line = outer_line_obj.AddComponent<LineRenderer>();
		inner_line_obj = new GameObject("InnerLine");
		inner_line_obj.transform.SetParent(base.transform, false);
		inner_line = inner_line_obj.AddComponent<LineRenderer>();
		SetupLineRenderer(outer_line, OUTER_WIDTH, 0, outer_color, out outer_material);
		SetupLineRenderer(inner_line, INNER_WIDTH, 1, inner_color, out inner_material);
		UpdateVisuals();
	}

	private void Update()
	{
		elapsed += Time.deltaTime;
		UpdateVisuals();
		if (!(elapsed < LIFETIME_SECONDS))
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void UpdateVisuals()
	{
		float life = Mathf.Clamp01(elapsed * 2f);
		float num = EvaluateFadeFactor(life);
		float num2 = EvaluateWidthFactor(life);
		Vector3 vector = Vector3.up * elapsed;
		if (outer_line != null)
		{
			outer_line.SetPosition(0, start_pos + vector);
			outer_line.SetPosition(1, end_pos + vector);
			outer_line.startWidth = num2 * OUTER_WIDTH;
			outer_line.endWidth = num2 * OUTER_WIDTH;
			outer_line.startColor = WithAlpha(outer_color, num * outer_color.a);
			outer_line.endColor = WithAlpha(outer_color, num * outer_color.a);
		}
		if (inner_line != null)
		{
			inner_line.SetPosition(0, start_pos + vector);
			inner_line.SetPosition(1, end_pos + vector);
			inner_line.startWidth = num2 * INNER_WIDTH;
			inner_line.endWidth = num2 * INNER_WIDTH;
			inner_line.startColor = WithAlpha(inner_color, num * inner_color.a);
			inner_line.endColor = WithAlpha(inner_color, num * inner_color.a);
		}
	}

	private float EvaluateWidthFactor(float life)
	{
		if (life <= WIDTH_FULL_LIFE)
		{
			return Mathf.Lerp(0f, 1f, life / WIDTH_FULL_LIFE);
		}
		return Mathf.Lerp(1f, WIDTH_END_MULTIPLIER, (life - WIDTH_FULL_LIFE) / 0.8f);
	}

	private float EvaluateFadeFactor(float life)
	{
		if (life > FADE_START_LIFE)
		{
			return 1f - Mathf.Clamp01((life - FADE_START_LIFE) / 0.33999997f);
		}
		return 1f;
	}

	private void SetupLineRenderer(LineRenderer line, float width, int sorting_order, Color line_color, out Material line_material)
	{
		if (line == null)
		{
			line_material = null;
			return;
		}
		line.positionCount = 2;
		line.useWorldSpace = true;
		line.startWidth = width;
		line.endWidth = width;
		line.startColor = line_color;
		line.endColor = line_color;
		line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		line.receiveShadows = false;
		line.textureMode = LineTextureMode.Stretch;
		line.sortingOrder = sorting_order;
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			shader = Shader.Find("Unlit/Color");
		}
		line_material = null;
		if (shader != null)
		{
			line_material = new Material(shader);
			line.material = line_material;
		}
	}

	private Color WithAlpha(Color color, float alpha)
	{
		color.a = alpha;
		return color;
	}

	private void OnDestroy()
	{
		if (outer_material != null)
		{
			Object.Destroy(outer_material);
		}
		if (inner_material != null)
		{
			Object.Destroy(inner_material);
		}
	}
}
