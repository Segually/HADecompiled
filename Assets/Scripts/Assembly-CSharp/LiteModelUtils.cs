using UnityEngine;

public class LiteModelUtils
{
	public static Quaternion SafeQuaternion(Quaternion q)
	{
		return default;
	}

	public static bool IsFinite(float v)
	{
		return false;
	}

	public static Vector3 GetLimbWorldPosition(int limb_index, LimbLite[] limbs_, Vector3 transform_position, Quaternion transform_rotation, Vector3 transform_lossyScale)
	{
		return default;
	}

	public static Vector3 GetLimbLocalPosition(int limb_index, LimbLite[] limbs_)
	{
		return default;
	}

	public static Vector3 GetDummyLocalPosition(int limb_index, LimbLite[] limbs_)
	{
		return default;
	}

	public static int FindMouthLimbIndex(LimbLite[] limbs_)
	{
		return 0;
	}
}
