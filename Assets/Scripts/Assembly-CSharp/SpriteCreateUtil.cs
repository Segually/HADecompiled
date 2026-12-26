using System.Collections.Generic;
using UnityEngine;

public class SpriteCreateUtil : MonoBehaviour
{
	private struct created_sprite
	{
		public Sprite sprite;

		public string tag;
	}

	private struct created_texture
	{
		public Texture2D tex;

		public string tag;
	}

	private static Dictionary<string, created_sprite> debug_created_sprites_list;

	private static Dictionary<string, created_texture> debug_created_textures_list;

	private static readonly char[] _chars;

	public static void PrintCreatedSpriteList()
	{
	}

	private static string GenerateRandomName(int length = 10)
	{
		return null;
	}

	public static Sprite CreateSpriteFromGeneratedTexture(Texture2D tex, string tag)
	{
		return null;
	}

	public static Texture2D CreateTexture2D(int width, int height, TextureFormat format, string tag)
	{
		return null;
	}

	public static Texture2D CreateTexture2D(int width, int height, string tag)
	{
		return null;
	}
}
