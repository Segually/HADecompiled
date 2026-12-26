using UnityEngine;

public class MaterialSetUtil : MonoBehaviour
{
	public static Material CloneMaterial(Material mat)
	{
		return new Material(mat);
	}

	public static void SetMaterialColor(MeshRenderer mesh, Color col, string log_tag)
	{
		mesh.material.color = col;
		TryAddMaterialDestroyer(mesh, log_tag);
	}

	public static void SetMaterialColor(ParticleSystemRenderer particle_system, Color col, string log_tag)
	{
		particle_system.material.color = col;
		TryAddMaterialDestroyer(particle_system, log_tag);
	}

	public static void SetMaterialMainTexture(MeshRenderer mesh, Texture2D tex, string log_tag)
	{
		mesh.material.mainTexture = tex;
		TryAddMaterialDestroyer(mesh, log_tag);
	}

	public static void SetMaterialMainTexture(Renderer renderer, Texture2D tex, string log_tag)
	{
		renderer.material.mainTexture = tex;
		TryAddMaterialDestroyer(renderer, log_tag);
	}

	public static void SetMaterial(MeshRenderer mesh, Material mat)
	{
		MaterialDestroyer component = mesh.gameObject.GetComponent<MaterialDestroyer>();
		if (component != null)
		{
			component.DestroyMaterial(null);
			UnityEngine.Object.Destroy(component);
		}
		mesh.material = mat;
	}

	public static void SetMaterial(ParticleSystemRenderer particle_system, Material mat)
	{
		MaterialDestroyer component = particle_system.gameObject.GetComponent<MaterialDestroyer>();
		if (component != null)
		{
			component.DestroyMaterial(null);
			UnityEngine.Object.Destroy(component);
		}
		particle_system.material = mat;
	}

	public static void SetMaterials(MeshRenderer mesh, Material[] mats)
	{
		mesh.materials = mats;
	}

	public static void SetSharedMaterials(MeshRenderer mesh, Material[] mats)
	{
		mesh.sharedMaterials = mats;
	}

	public static Texture GetMaterialMainTexture(MeshRenderer mesh)
	{
		return mesh.sharedMaterial.mainTexture;
	}

	public static int GetMaterialsLength(MeshRenderer mesh)
	{
		return mesh.sharedMaterials.Length;
	}

	public static Color GetMaterialColor(MeshRenderer mesh)
	{
		return mesh.sharedMaterial.color;
	}

	public static Material GetSharedMaterial(MeshRenderer mesh)
	{
		return mesh.sharedMaterial;
	}

	public static Material[] GetSharedMaterials(MeshRenderer mesh)
	{
		return mesh.sharedMaterials;
	}

	public static Material GetMaterial(MeshRenderer mesh, string log_tag)
	{
		TryAddMaterialDestroyer(mesh, log_tag);
		return mesh.material;
	}

	public static Material[] GetMaterials(MeshRenderer mesh)
	{
		return mesh.materials;
	}

	private static void TryAddMaterialDestroyer(MeshRenderer renderer, string log_tag)
	{
		if (renderer.gameObject.GetComponent<MaterialDestroyer>() == null)
		{
			renderer.gameObject.AddComponent<MaterialDestroyer>().Init((MaterialDestroyer.type)0, log_tag);
		}
	}

	private static void TryAddMaterialDestroyer(ParticleSystemRenderer renderer, string log_tag)
	{
		if (renderer.gameObject.GetComponent<MaterialDestroyer>() == null)
		{
			renderer.gameObject.AddComponent<MaterialDestroyer>().Init((MaterialDestroyer.type)1, log_tag);
		}
	}

	private static void TryAddMaterialDestroyer(Renderer renderer, string log_tag)
	{
		if (renderer.gameObject.GetComponent<MaterialDestroyer>() == null)
		{
			renderer.gameObject.AddComponent<MaterialDestroyer>().Init((MaterialDestroyer.type)2, log_tag);
		}
	}
}
