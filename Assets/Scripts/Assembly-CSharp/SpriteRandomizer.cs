using UnityEngine;

public class SpriteRandomizer : MonoBehaviour
{
	public Texture2D[] possible_textures;

	private void Start()
	{
		MaterialSetUtil.SetMaterialMainTexture(GetComponent<MeshRenderer>(), possible_textures[UnityEngine.Random.Range(0, possible_textures.Length)], "randomized_sprite");
		UnityEngine.Object.Destroy(this);
	}
}
