using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HitPuff : MonoBehaviour
{
	public Image hit_img;

	private Vector3 start_pos;

	public void BeginAnimation(Vector3 start_pos)
	{
	}

	private IEnumerator AnimateHitCoroutine()
	{
		return null;
	}

	private void FixedUpdate()
	{
	}
}
