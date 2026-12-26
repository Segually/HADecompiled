using UnityEngine;

public class UndergroundRoomAutoTeleport : MonoBehaviour
{
	public float enter_distance = 0.5f;

	public float rearm_distance = 0.75f;

	private InventoryItem corresponding_item;

	private int origin_chunkX;

	private int origin_chunkZ;

	private int origin_innerX;

	private int origin_innerZ;

	private int temp_rot;

	private bool enterable;

	private Renderer[] child_renderers = new Renderer[0];

	private bool[] original_renderer_enabled = new bool[0];

	private bool last_view_dev_objects;

	private bool initialized_visibility;

	public void CustomStart(ChunkData chunk_data, int x, int z, InventoryItem item, int rot)
	{
		corresponding_item = item;
		origin_chunkX = chunk_data.X;
		origin_chunkZ = chunk_data.Z;
		origin_innerX = x;
		origin_innerZ = z;
		temp_rot = rot;
		enterable = false;
		CacheChildRenderers();
		ApplyDevObjectVisibility();
	}

	private void FixedUpdate()
	{
		if (corresponding_item != null)
		{
			ApplyDevObjectVisibility();
		}
		if (corresponding_item == null || GameController.Instance == null || GameController.Instance.player == null || GameController.Instance.pause || TransitionControl.Instance == null || TransitionControl.Instance.is_transition_playing)
		{
			return;
		}
		float num = HorizontalDistanceToPlayer();
		if (!enterable)
		{
			if (rearm_distance <= num)
			{
				enterable = true;
			}
		}
		else if (num <= enter_distance)
		{
			TryEnter();
		}
	}

	private float HorizontalDistanceToPlayer()
	{
		float num = GameController.Instance.player.transform.position.x - base.transform.position.x;
		float num2 = GameController.Instance.player.transform.position.z - base.transform.position.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	private void TryEnter()
	{
		if (WindowControl.Instance != null && !WindowControl.Instance.CanOpenGenericWindow())
		{
			return;
		}
		enterable = false;
		if (corresponding_item == null || !InventoryUtils.UsesShackId(corresponding_item.item_name))
		{
			return;
		}
		if (DevBuildControl.Instance.IsLockedByDev(corresponding_item))
		{
			string @string = corresponding_item.GetString("quest_key_req");
			if (Startup.StringNullOrWhitespace(@string))
			{
				GameplayGUIControl.Instance.ShowNotif("Room locked.", DevBuildControl.Instance.lockedhome_notif, new OnNotifClick(OnNotifClick.type.none));
				return;
			}
			ExtraInventoryData extraInventoryData = new ExtraInventoryData();
			extraInventoryData.SetString("key_name", @string);
			InventoryItem item = new InventoryItem("Key", extraInventoryData);
			if (!inventory_ctr.Instance.HasItem(item))
			{
				PopupControl.Instance.ShowMessage("To open this, you'll need\n<color=#ff0000>" + inventory_ctr.Instance.GetFullItemName(item) + "</color>", PopupControl.context.message, item);
				return;
			}
			inventory_ctr.Instance.player_inventory.RemoveItemExact(item, 1);
			PopupControl.Instance.ShowMessage("Opened with\n<color=#69caff>" + inventory_ctr.Instance.GetFullItemName(item) + "</color>", PopupControl.context.message, item);
		}
		if (inventory_ctr.Instance.IsLockedByPlayer(corresponding_item))
		{
			GameController.Instance.NoteInteractingElement(origin_chunkX, origin_chunkZ, origin_innerX, origin_innerZ, corresponding_item, temp_rot);
			LockControl.Instance.OpenLockScreen("Enter password to unlock", LockControl.lock_context.unlock_house);
		}
		else if (corresponding_item != null)
		{
			long @long = corresponding_item.GetLong("shack_id");
			TransitionControl.Instance.BeginEnterHouseTransition("shack" + @long);
		}
	}

	private void CacheChildRenderers()
	{
		child_renderers = GetComponentsInChildren<Renderer>(true);
		original_renderer_enabled = new bool[child_renderers.Length];
		for (int i = 0; i < child_renderers.Length; i++)
		{
			original_renderer_enabled[i] = child_renderers[i].enabled;
		}
	}

	private void ApplyDevObjectVisibility()
	{
		if (DevBuildControl.Instance == null)
		{
			return;
		}
		bool view_dev_objects = DevBuildControl.Instance.view_dev_objects;
		if (initialized_visibility && last_view_dev_objects == view_dev_objects)
		{
			return;
		}
		for (int i = 0; i < child_renderers.Length; i++)
		{
			if (child_renderers[i] != null)
			{
				child_renderers[i].enabled = view_dev_objects && original_renderer_enabled[i];
			}
		}
		initialized_visibility = true;
		last_view_dev_objects = view_dev_objects;
	}
}
