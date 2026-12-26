using UnityEngine;

public class MapEditorControl : MonoBehaviour
{
	public static MapEditorControl Instance;

	public bool editing_map;

	public GameObject temp_player;

	public Vector3 editor_start_position = Vector3.zero;

	private Vector3 move_direction;

	public void OnEnterGame()
	{
		temp_player = new GameObject("TempPlayer");
		temp_player.transform.position = editor_start_position;
	}

	public void Update()
	{
		if (editing_map)
		{
			move_direction = Vector3.zero;
			if (GamepadInput.Instance.GetKey(KeyCode.W))
			{
				move_direction += new Vector3(-1f, 0f, 1f);
			}
			if (GamepadInput.Instance.GetKey(KeyCode.A))
			{
				move_direction += new Vector3(-1f, 0f, -1f);
			}
			if (GamepadInput.Instance.GetKey(KeyCode.S))
			{
				move_direction += new Vector3(1f, 0f, -1f);
			}
			if (GamepadInput.Instance.GetKey(KeyCode.D))
			{
				move_direction += new Vector3(1f, 0f, 1f);
			}
		}
	}

	private void FixedUpdate()
	{
		if (move_direction != Vector3.zero)
		{
			Transform transform = temp_player.transform;
			transform.position = transform.position + move_direction.normalized * 0.15f;
		}
	}


	public void Init()
	{
	}
}
