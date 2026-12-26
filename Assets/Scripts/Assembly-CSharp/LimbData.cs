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

	public int parentIndex;

	public bool has_dummy;

	public Vector3 visualLocalPosition;

	public Vector3 visualLocalScale;

	public Color cube_color;

	public float[] hsv_values;

	public List<Quaternion[]> frames_rotations_;

	public List<Vector3[]> frames_snapPositions_;

	[NonSerialized]
	public readonly List<int> childrenIndices;

	[NonSerialized]
	public readonly Dictionary<int, LimbAnimation> cached_animations;

	public void InitFrames(int[] maxFrames)
	{
	}

	public int GetNumAnimations()
	{
		return 0;
	}

	public int GetNumFrames(int animationId)
	{
		return 0;
	}

	public Quaternion GetFrameRotation(int animation, int frame)
	{
		return default;
	}

	public Vector3 GetFrameSnapPosition(int animation, int frame)
	{
		return default;
	}

	public void SetFrameRotation(int animation, int frame, Quaternion value)
	{
	}

	public void SetFrameSnapPosition(int animation, int frame, Vector3 value)
	{
	}

	public void ClearRuntimeCaches()
	{
	}
}
