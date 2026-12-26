using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class LimbData
{
	public string textureName;

	public bool symmetrical;

	public string compName;

	public bool inherit;

	public bool isDecorative;

	public bool rigid_limb;

	public bool hide_on_wear_hat;

	public bool invertSymmAnm;

	public int parentIndex = -1;

	public bool has_dummy;

	public Vector3 visualLocalPosition;

	public Vector3 visualLocalScale = Vector3.one;

	public Color cube_color;

	public float[] hsv_values = new float[4];

	public List<Quaternion[]> frames_rotations_ = new List<Quaternion[]>();

	public List<Vector3[]> frames_snapPositions_ = new List<Vector3[]>();

	[NonSerialized]
	public readonly List<int> childrenIndices = new List<int>(8);

	[NonSerialized]
	public readonly Dictionary<int, LimbAnimation> cached_animations = new Dictionary<int, LimbAnimation>();

	public void InitFrames(int[] maxFrames)
	{
		frames_rotations_.Clear();
		frames_snapPositions_.Clear();
		for (int i = 0; i < maxFrames.Length; i++)
		{
			frames_rotations_.Add(new Quaternion[maxFrames[i]]);
			frames_snapPositions_.Add(new Vector3[maxFrames[i]]);
		}
		for (int j = 0; j < maxFrames.Length; j++)
		{
			for (int k = 0; k < frames_rotations_[j].Length; k++)
			{
				frames_rotations_[j][k] = Quaternion.identity;
				frames_snapPositions_[j][k] = Vector3.zero;
			}
		}
	}

	public int GetNumAnimations()
	{
		return frames_rotations_.Count;
	}

	public int GetNumFrames(int animationId)
	{
		return frames_rotations_[animationId].Length;
	}

	public Quaternion GetFrameRotation(int animation, int frame)
	{
		return frames_rotations_[animation][frame];
	}

	public Vector3 GetFrameSnapPosition(int animation, int frame)
	{
		return frames_snapPositions_[animation][frame];
	}

	public void SetFrameRotation(int animation, int frame, Quaternion value)
	{
		frames_rotations_[animation][frame] = value;
	}

	public void SetFrameSnapPosition(int animation, int frame, Vector3 value)
	{
		frames_snapPositions_[animation][frame] = value;
	}

	public void ClearRuntimeCaches()
	{
		cached_animations.Clear();
	}
}
