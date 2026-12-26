using UnityEngine;

public class LiteModelUtils
{
	public static Quaternion SafeQuaternion(Quaternion q)
	{
		float num = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
		if (num < 1E-12f || num > float.MaxValue)
		{
			return Quaternion.identity;
		}
		if (Mathf.Abs(1f - num) > 1E-06f)
		{
			float num2 = 1f / Mathf.Sqrt(num);
			return new Quaternion(q.x * num2, q.y * num2, q.z * num2, q.w * num2);
		}
		return q;
	}

	public static bool IsFinite(float v)
	{
		return v <= float.MaxValue && v >= float.MinValue;
	}

	public static Vector3 GetLimbWorldPosition(int limb_index, LimbLite[] limbs_, Vector3 transform_position, Quaternion transform_rotation, Vector3 transform_lossyScale)
	{
		LimbLite limbLite = limbs_[limb_index];
		return (Matrix4x4.TRS(transform_position, SafeQuaternion(transform_rotation), transform_lossyScale) * Matrix4x4.TRS(limbLite.transform_position, SafeQuaternion(limbLite.transform_rotation), Vector3.one) * Matrix4x4.TRS(limbLite.visual_transform_localPosition, Quaternion.identity, limbLite.visual_transform_localScale)).MultiplyPoint3x4(Vector3.zero);
	}

	public static Vector3 GetLimbLocalPosition(int limb_index, LimbLite[] limbs_)
	{
		LimbLite limbLite = limbs_[limb_index];
		return (Matrix4x4.TRS(limbLite.transform_position, SafeQuaternion(limbLite.transform_rotation), Vector3.one) * Matrix4x4.TRS(limbLite.visual_transform_localPosition, Quaternion.identity, limbLite.visual_transform_localScale)).MultiplyPoint3x4(Vector3.zero);
	}

	public static Vector3 GetDummyLocalPosition(int limb_index, LimbLite[] limbs_)
	{
		LimbLite limbLite = limbs_[limb_index];
		if (!limbLite.original.has_dummy)
		{
			return GetLimbLocalPosition(limb_index, limbs_);
		}
		return (Matrix4x4.TRS(limbLite.dummy_transform_position, SafeQuaternion(limbLite.dummy_transform_rotation), Vector3.one) * Matrix4x4.TRS(limbLite.dummy_visual_transform_localPosition, Quaternion.identity, limbLite.visual_transform_localScale)).MultiplyPoint3x4(Vector3.zero);
	}

	public static int FindMouthLimbIndex(LimbLite[] limbs_)
	{
		if (limbs_ != null)
		{
			for (int i = 0; i < limbs_.Length; i++)
			{
				if (limbs_[i] != null && limbs_[i].original != null && limbs_[i].original.compName == "mouth")
				{
					return i;
				}
			}
		}
		return -1;
	}
}
