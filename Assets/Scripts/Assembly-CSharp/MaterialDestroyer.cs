using UnityEngine;

public class MaterialDestroyer : MonoBehaviour
{
	public enum type
	{
		mesh_renderer = 0,
		particle_system = 1,
		renderer = 2
	}

	private string log_tag = "";

	private type curr_type;

	private bool material_destroyed;

	public void Init(type curr_type, string log_tag)
	{
		this.log_tag = log_tag;
		this.curr_type = curr_type;
	}

	public void DestroyMaterial(string why)
	{
		if (material_destroyed)
		{
			return;
		}
		if (curr_type == type.renderer)
		{
			UnityEngine.Object.Destroy(base.gameObject.GetComponent<Renderer>().material);
		}
		else if (curr_type == type.particle_system)
		{
			UnityEngine.Object.Destroy(base.gameObject.GetComponent<ParticleSystemRenderer>().material);
		}
		else if (curr_type == type.mesh_renderer)
		{
			UnityEngine.Object.Destroy(base.gameObject.GetComponent<MeshRenderer>().material);
		}
		material_destroyed = true;
	}

	public void OnDestroy()
	{
		DestroyMaterial("");
	}
}
