using System.Collections.Generic;
using UnityEngine;

public class LimbLite
{
	private const int kMaxPoolSize = 4096;

	private static readonly Stack<LimbLite> _pool = new Stack<LimbLite>(1024);

	public LimbData original;

	public LimbLite parent_limb_;

	public LimbAnimation curr_animation;

	public Vector3 transform_position;

	public Quaternion transform_rotation;

	public Vector3 visual_transform_localPosition;

	public Vector3 visual_transform_localScale;

	public Vector3 dummy_transform_position;

	public Quaternion dummy_transform_rotation;

	public Vector3 dummy_visual_transform_localPosition;

	private bool _poseInitializedFromAnimation;

	private const float kMinQuatSqrMag = 1E-12f;

	public static LimbLite Rent()
	{
		if (_pool.Count < 1)
		{
			return new LimbLite();
		}
		return _pool.Pop();
	}

	public static void Return(LimbLite l)
	{
		if (l != null)
		{
			l.ResetForPool();
			if (_pool.Count < 4096)
			{
				_pool.Push(l);
			}
		}
	}

	private void ResetForPool()
	{
		original = null;
		parent_limb_ = null;
		curr_animation = null;
		transform_position = Vector3.zero;
		transform_rotation = Quaternion.identity;
		visual_transform_localPosition = Vector3.zero;
		visual_transform_localScale = Vector3.one;
		dummy_transform_position = Vector3.zero;
		dummy_transform_rotation = Quaternion.identity;
		dummy_visual_transform_localPosition = Vector3.zero;
		_poseInitializedFromAnimation = false;
	}

	private static Vector3 SafeVector3(Vector3 v)
	{
		if (v.z >= float.MinValue && v.z <= float.MaxValue && v.y >= float.MinValue && v.y <= float.MaxValue && v.x <= float.MaxValue && v.x >= float.MinValue)
		{
			return v;
		}
		return Vector3.zero;
	}

	private static Quaternion SafeQuaternion(Quaternion q)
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

	public void StopAnimation()
	{
		curr_animation = null;
		_poseInitializedFromAnimation = false;
	}

	public void CreateAndPlayAnimation(int animation_id, float started_anm_time, float spaghettiFactor_, float forced_speed)
	{
		if (original == null)
		{
			return;
		}
		LimbAnimation limbAnimation = curr_animation;
		LimbAnimation value;
		if (original.cached_animations == null)
		{
			value = new LimbAnimation(animation_id, original, forced_speed);
		}
		else if (!original.cached_animations.TryGetValue(animation_id, out value))
		{
			value = new LimbAnimation(animation_id, original, forced_speed);
			original.cached_animations.Add(animation_id, value);
		}
		curr_animation = value;
		if (limbAnimation == null && !_poseInitializedFromAnimation)
		{
			ApplyPose(Time.time - started_anm_time, 0f, spaghettiFactor_, true);
			_poseInitializedFromAnimation = true;
		}
	}

	public void EvalAnimationCurves(float elapsedSeconds, float dtSinceLastEval, float spaghettiFactor_, bool forceInstant)
	{
		ApplyPose(elapsedSeconds, dtSinceLastEval, spaghettiFactor_, forceInstant);
	}

	private void ApplyPose(float elapsedSeconds, float dtSinceLastEval, float spaghettiFactor_, bool instant)
	{
		if (original == null)
		{
			return;
		}
		bool flag = dtSinceLastEval > 0.25f || instant;
		bool flag2 = false;
		if (curr_animation == null || original.rigid_limb)
		{
			flag2 = true;
			spaghettiFactor_ = float.PositiveInfinity;
		}
		LimbLite limbLite = parent_limb_;
		bool has_dummy = original.has_dummy;
		Vector3 vector = Vector3.zero;
		Quaternion quaternion = Quaternion.identity;
		Vector3 vector2;
		Quaternion quaternion2;
		if (curr_animation == null)
		{
			vector2 = original.GetFrameSnapPosition(0, 0);
			if (limbLite == null)
			{
				visual_transform_localPosition = vector2;
			}
			else if (has_dummy)
			{
				vector = original.GetFrameSnapPosition(0, 0);
			}
			quaternion2 = original.GetFrameRotation(0, 0);
			if (has_dummy)
			{
				quaternion = quaternion2;
			}
		}
		else
		{
			vector2 = curr_animation.EvaluatePosition(false, elapsedSeconds);
			if (limbLite == null)
			{
				visual_transform_localPosition = vector2;
			}
			else if (has_dummy)
			{
				vector = curr_animation.EvaluatePosition(true, elapsedSeconds);
			}
			quaternion2 = curr_animation.EvaluateRotation(false, elapsedSeconds);
			if (has_dummy)
			{
				quaternion = curr_animation.EvaluateRotation(true, elapsedSeconds);
			}
		}
		visual_transform_localPosition = SafeVector3(visual_transform_localPosition);
		Vector3 vector3 = dummy_transform_position;
		Vector3 vector4;
		if (limbLite == null)
		{
			vector4 = transform_position;
		}
		else
		{
			vector4 = ParentTransformPoint(parent_limb_, vector2);
			if (has_dummy)
			{
				Vector3 localPoint = new Vector3(0f - vector.x, vector.y, vector.z);
				vector3 = (original.symmetrical ? ParentTransformPoint(parent_limb_, localPoint) : ParentDummyTransformPoint(parent_limb_, localPoint));
			}
		}
		Quaternion quaternion3 = dummy_transform_rotation;
		if (!(original.inherit && limbLite != null))
		{
			if (has_dummy)
			{
				quaternion3 = new Quaternion(0f - quaternion.x, quaternion.y, quaternion.z, 0f - quaternion.w);
			}
		}
		else
		{
			quaternion2 = parent_limb_.transform_rotation * quaternion2;
			if (has_dummy)
			{
				Quaternion quaternion4 = (original.symmetrical ? parent_limb_.transform_rotation : parent_limb_.dummy_transform_rotation);
				quaternion3 = quaternion4 * new Quaternion(0f - quaternion.x, quaternion.y, quaternion.z, 0f - quaternion.w);
			}
		}
		if (flag2 || flag)
		{
			if (limbLite != null)
			{
				transform_position = vector4;
			}
			transform_rotation = quaternion2;
			if (has_dummy)
			{
				dummy_transform_position = vector3;
				dummy_transform_rotation = quaternion3;
			}
		}
		else
		{
			float t = 1f - Mathf.Exp(Mathf.Max(dtSinceLastEval, 0f) * (0f - spaghettiFactor_));
			if (limbLite != null)
			{
				transform_position = Vector3.Lerp(transform_position, vector4, t);
			}
			transform_rotation = Quaternion.Slerp(transform_rotation, quaternion2, t);
			if (has_dummy)
			{
				dummy_transform_position = Vector3.Lerp(dummy_transform_position, vector3, t);
				dummy_transform_rotation = Quaternion.Slerp(dummy_transform_rotation, quaternion3, t);
			}
		}
		transform_position = SafeVector3(transform_position);
		transform_rotation = SafeQuaternion(transform_rotation);
		if (has_dummy)
		{
			dummy_transform_position = SafeVector3(dummy_transform_position);
			dummy_transform_rotation = SafeQuaternion(dummy_transform_rotation);
		}
	}

	private static Vector3 ParentTransformPoint(LimbLite parent, Vector3 localPoint)
	{
		return parent.transform_position + parent.transform_rotation * new Vector3(localPoint.x * parent.visual_transform_localScale.x + parent.visual_transform_localPosition.x, localPoint.y * parent.visual_transform_localScale.y + parent.visual_transform_localPosition.y, localPoint.z * parent.visual_transform_localScale.z + parent.visual_transform_localPosition.z);
	}

	private static Vector3 ParentDummyTransformPoint(LimbLite parent, Vector3 localPoint)
	{
		return parent.dummy_transform_position + parent.dummy_transform_rotation * new Vector3(localPoint.x * parent.visual_transform_localScale.x + parent.dummy_visual_transform_localPosition.x, localPoint.y * parent.visual_transform_localScale.y + parent.dummy_visual_transform_localPosition.y, localPoint.z * parent.visual_transform_localScale.z + parent.dummy_visual_transform_localPosition.z);
	}
}
