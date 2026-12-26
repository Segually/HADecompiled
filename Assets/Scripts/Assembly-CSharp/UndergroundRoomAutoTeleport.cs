using UnityEngine;

public class UndergroundRoomAutoTeleport : MonoBehaviour
{
	public float enter_distance;

	public float rearm_distance;

	private InventoryItem corresponding_item;

	private int origin_chunkX;

	private int origin_chunkZ;

	private int origin_innerX;

	private int origin_innerZ;

	private int temp_rot;

	private bool enterable;

	private Renderer[] child_renderers;

	private bool[] original_renderer_enabled;

	private bool last_view_dev_objects;

	private bool initialized_visibility;

	public void CustomStart(ChunkData chunk_data, int x, int z, InventoryItem item, int rot)
	{
	}

	private void FixedUpdate()
	{
	}

	private float HorizontalDistanceToPlayer()
	{
		return 0f;
	}

	private void TryEnter()
	{
	}

	private void CacheChildRenderers()
	{
	}

	private void ApplyDevObjectVisibility()
	{
	}
}
