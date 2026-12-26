using UnityEngine;

public class MaterialDestroyer : MonoBehaviour
{
	public enum type
	{
		mesh_renderer = 0,
		particle_system = 1,
		renderer = 2
	}

	private string log_tag;

	private type curr_type;

	private bool material_destroyed;

	public void Init(type curr_type, string log_tag)
	{
	}

	public void DestroyMaterial(string why)
	{
	}

	public void OnDestroy()
	{
	}
}
