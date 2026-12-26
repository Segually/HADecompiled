using UnityEngine;

public class LimbAnimation
{
	public int animLength;

	public float speed;

	public bool disableInversion;

	public AnimationCurve animPosx;

	public AnimationCurve animPosy;

	public AnimationCurve animPosz;

	public AnimationCurve animRotx;

	public AnimationCurve animRoty;

	public AnimationCurve animRotz;

	public AnimationCurve animRotw;

	private readonly Vector3[] _posFrames;

	private readonly Quaternion[] _rotFrames;

	private readonly float _frameStep;

	private readonly float _invFrameStep;

	private readonly float _duration;

	public LimbAnimation(int animation_id, LimbData limb, float forced_speed)
	{
		if (animation_id == 1 || animation_id == 2)
		{
			speed = 0.15f;
			disableInversion = false;
		}
		else if (animation_id == 3)
		{
			speed = 0.16f;
			disableInversion = false;
		}
		else
		{
			speed = 0.7f;
			disableInversion = true;
		}
		if (forced_speed != -1f)
		{
			speed = forced_speed;
			if (forced_speed <= 0f)
			{
				speed = 0.0001f;
			}
		}
		animLength = limb.GetNumFrames(animation_id);
		_posFrames = limb.frames_snapPositions_[animation_id];
		_rotFrames = limb.frames_rotations_[animation_id];
		SanitizeRotationFramesInPlace(_rotFrames);
		_frameStep = speed;
		_invFrameStep = 1f / speed;
		_duration = speed * (float)Mathf.Max(animLength, 1);
	}

	public Vector3 EvaluatePosition(bool offset, float elapsedSeconds)
	{
		if (animLength < 1 || _posFrames == null || _posFrames.Length == 0)
		{
			return Vector3.zero;
		}
		if (offset && !disableInversion)
		{
			elapsedSeconds = _duration * 0.5f + elapsedSeconds;
		}
		float num = RepeatPositive(elapsedSeconds, _duration) * _invFrameStep;
		int num2 = (int)num;
		int num3 = num2 % animLength;
		int num4 = (num3 + 1) % animLength;
		return Vector3.LerpUnclamped(_posFrames[num3], _posFrames[num4], num - (float)num2);
	}

	public Quaternion EvaluateRotation(bool offset, float elapsedSeconds)
	{
		if (animLength < 1 || _rotFrames == null || _rotFrames.Length == 0)
		{
			return Quaternion.identity;
		}
		if (offset && !disableInversion)
		{
			elapsedSeconds = _duration * 0.5f + elapsedSeconds;
		}
		float num = RepeatPositive(elapsedSeconds, _duration) * _invFrameStep;
		int num2 = (int)num;
		int num3 = num2 % animLength;
		int num4 = (num3 + 1) % animLength;
		Quaternion a = _rotFrames[num3];
		Quaternion b = _rotFrames[num4];
		if (a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f)
		{
			b = new Quaternion(0f - b.x, 0f - b.y, 0f - b.z, 0f - b.w);
		}
		return NormalizeSafe(Quaternion.SlerpUnclamped(a, b, num - (float)num2));
	}

	private static float RepeatPositive(float t, float length)
	{
		float num = 0f;
		if (length > 0f)
		{
			num = t % length;
			if (num < 0f)
			{
				num += length;
			}
		}
		return num;
	}

	private static void SanitizeRotationFramesInPlace(Quaternion[] frames)
	{
		if (frames != null)
		{
			for (int i = 0; i < frames.Length; i++)
			{
				frames[i] = NormalizeSafe(frames[i]);
			}
		}
	}

	private static Quaternion NormalizeSafe(Quaternion q)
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
}
