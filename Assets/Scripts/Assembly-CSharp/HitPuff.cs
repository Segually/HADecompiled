using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HitPuff : MonoBehaviour
{
	public Image hit_img;

	private Vector3 start_pos;

	public void BeginAnimation(Vector3 start_pos)
	{
		this.start_pos = start_pos;
		StartCoroutine(AnimateHitCoroutine());
	}

	private IEnumerator AnimateHitCoroutine()
	{
		hit_img.transform.localPosition = Random.insideUnitCircle * 23f;
		hit_img.transform.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
		for (int i = 0; i < 5; i++)
		{
			hit_img.sprite = GameController.Instance.hit_sprite_frames[i];
			yield return new WaitForSeconds(0.07f);
		}
		Object.Destroy(base.gameObject);
	}

	private void FixedUpdate()
	{
		MobControl.Instance.SnapOverheadGeneric((RectTransform)base.transform, start_pos, 0f, true);
	}
}
