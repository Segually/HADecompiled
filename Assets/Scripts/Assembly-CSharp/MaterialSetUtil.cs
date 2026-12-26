using UnityEngine;

public class MaterialSetUtil : MonoBehaviour
{
	public static Material CloneMaterial(Material mat)
	{
		return null;
	}

	public static void SetMaterialColor(MeshRenderer mesh, Color col, string log_tag)
	{
	}

	public static void SetMaterialColor(ParticleSystemRenderer particle_system, Color col, string log_tag)
	{
	}

	public static void SetMaterialMainTexture(MeshRenderer mesh, Texture2D tex, string log_tag)
	{
	}

	public static void SetMaterialMainTexture(Renderer renderer, Texture2D tex, string log_tag)
	{
	}

	public static void SetMaterial(MeshRenderer mesh, Material mat)
	{
	}

	public static void SetMaterial(ParticleSystemRenderer particle_system, Material mat)
	{
	}

	public static void SetMaterials(MeshRenderer mesh, Material[] mats)
	{
	}

	public static void SetSharedMaterials(MeshRenderer mesh, Material[] mats)
	{
	}

	public static Texture GetMaterialMainTexture(MeshRenderer mesh)
	{
		return null;
	}

	public static int GetMaterialsLength(MeshRenderer mesh)
	{
		return 0;
	}

	public static Color GetMaterialColor(MeshRenderer mesh)
	{
		return default;
	}

	public static Material GetSharedMaterial(MeshRenderer mesh)
	{
		return null;
	}

	public static Material[] GetSharedMaterials(MeshRenderer mesh)
	{
		return null;
	}

	public static Material GetMaterial(MeshRenderer mesh, string log_tag)
	{
		return null;
	}

	public static Material[] GetMaterials(MeshRenderer mesh)
	{
		return null;
	}

	private static void TryAddMaterialDestroyer(MeshRenderer renderer, string log_tag)
	{
	}

	private static void TryAddMaterialDestroyer(ParticleSystemRenderer renderer, string log_tag)
	{
	}

	private static void TryAddMaterialDestroyer(Renderer renderer, string log_tag)
	{
	}
}
