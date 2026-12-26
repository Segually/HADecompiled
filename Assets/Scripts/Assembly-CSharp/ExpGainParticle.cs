using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExpGainParticle : MonoBehaviour
{

	public TextMeshProUGUI particle;

	public void Init(Vector3 torso_position, float creature_scale, string str)
	{
		this.torso_position = torso_position;
		this.creature_scale = creature_scale;
		particle.text = str;
		StartCoroutine(delayed_destry());
	}

	private void FixedUpdate()
	{
		MobControl.Instance.SnapOverheadCreature(creature_scale, torso_position, (RectTransform)base.transform, 35f);
	}

	private IEnumerator delayed_destry()
	{
		yield return new WaitForSeconds(2f);
		Object.Destroy(base.gameObject);
	}

	private Vector3 torso_position;


	private float creature_scale;
}
