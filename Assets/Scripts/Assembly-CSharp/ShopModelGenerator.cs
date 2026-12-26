using UnityEngine;

public class ShopModelGenerator : MonoBehaviour
{
	public string creatureA;

	public string creatureB;

	public float scale0 = 1f;

	public float scale1 = 1f;

	public float h0;

	public float h1;

	private GameObject model_obj;

	private void OnEnable()
	{
		if (!(model_obj == null))
		{
			return;
		}
		if (creatureA != "" && creatureB == "")
		{
			model_obj = CreatureMorpher.Instance.GetHybridLite_(creatureA, LiteModel.context.shop_model, no_fog, true);
			model_obj.transform.SetParent(base.transform);
			Vector3 position = Vector3.zero + Vector3.up * h0 * scale0;
			model_obj.transform.localPosition = position;
			model_obj.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
			model_obj.transform.localScale = scale0 * Vector3.one;
			CreatureMorpherUtils.Instance.SetLocalHeight(model_obj, position);
		}
		else if (creatureA != "" && creatureB != "")
		{
			model_obj = new GameObject("model");
			model_obj.transform.SetParent(base.transform);
			model_obj.transform.localPosition = Vector3.zero;
			model_obj.transform.localScale = Vector3.one;
			model_obj.transform.localRotation = Quaternion.identity;
			Vector3 position1 = Vector3.zero + Vector3.up * h0 * scale0;
			Quaternion rotation1 = Quaternion.Euler(0f, 90f, 0f);
			position1 += rotation1 * Vector3.forward * 1.3f;
			GameObject hybridLite = CreatureMorpher.Instance.GetHybridLite_(creatureA, LiteModel.context.shop_model, no_fog, true);
			hybridLite.transform.SetParent(model_obj.transform);
			hybridLite.transform.localPosition = position1;
			hybridLite.transform.localRotation = rotation1;
			hybridLite.transform.localScale = scale0 * Vector3.one;
			CreatureMorpherUtils.Instance.SetLocalHeight(hybridLite, position1);
			Vector3 position2 = Vector3.zero + Vector3.up * h1 * scale1;
			Quaternion rotation2 = Quaternion.identity;
			position2 += rotation2 * Vector3.left * 1.3f;
			GameObject hybridLite2 = CreatureMorpher.Instance.GetHybridLite_(creatureB, LiteModel.context.shop_model, no_fog, true);
			hybridLite2.transform.SetParent(model_obj.transform);
			hybridLite2.transform.localPosition = position2;
			hybridLite2.transform.localRotation = rotation2;
			hybridLite2.transform.localScale = scale1 * Vector3.one;
			CreatureMorpherUtils.Instance.SetLocalHeight(hybridLite2, position2);
		}
		ItemSprite.RecursiveApplyLayer(model_obj.transform, LayerMask.NameToLayer("GUI-lighting"), false);
	}


	public bool no_fog;
}
