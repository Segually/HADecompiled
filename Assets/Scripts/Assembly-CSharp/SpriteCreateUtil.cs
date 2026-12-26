using System.Collections.Generic;
using System.Linq;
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

	private static Dictionary<string, created_sprite> debug_created_sprites_list = new Dictionary<string, created_sprite>();

	private static Dictionary<string, created_texture> debug_created_textures_list = new Dictionary<string, created_texture>();

	private static readonly char[] _chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".ToCharArray();

	public static void PrintCreatedSpriteList()
	{
		foreach (string item in debug_created_sprites_list.Where((KeyValuePair<string, created_sprite> kvp) => kvp.Value.sprite == null).Select((KeyValuePair<string, created_sprite> kvp) => kvp.Key).ToList())
		{
			debug_created_sprites_list.Remove(item);
		}
		foreach (string item2 in debug_created_textures_list.Where((KeyValuePair<string, created_texture> kvp) => kvp.Value.tex == null).Select((KeyValuePair<string, created_texture> kvp) => kvp.Key).ToList())
		{
			debug_created_textures_list.Remove(item2);
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (KeyValuePair<string, created_sprite> debug_created_sprites in debug_created_sprites_list)
		{
			if (!dictionary.ContainsKey(debug_created_sprites.Value.tag))
			{
				dictionary.Add(debug_created_sprites.Value.tag, 0);
			}
			dictionary[debug_created_sprites.Value.tag]++;
		}
		foreach (KeyValuePair<string, created_texture> debug_created_textures in debug_created_textures_list)
		{
			if (!dictionary.ContainsKey(debug_created_textures.Value.tag))
			{
				dictionary.Add(debug_created_textures.Value.tag, 0);
			}
			dictionary[debug_created_textures.Value.tag]++;
		}
		string text = "";
		foreach (KeyValuePair<string, int> item3 in dictionary)
		{
			text = text + "|" + item3.Key + "=" + item3.Value;
		}
		Debug.Log(Time.time + " ... " + debug_created_sprites_list.Count + " sprites, " + debug_created_textures_list.Count + " textures, " + text);
	}

	private static string GenerateRandomName(int length = 10)
	{
		System.Random random = new System.Random();
		return new string(Enumerable.Range(0, length).Select((int _) => _chars[random.Next(_chars.Length)]).ToArray());
	}

	public static Sprite CreateSpriteFromGeneratedTexture(Texture2D tex, string tag)
	{
		Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
		if (Application.isEditor)
		{
			sprite.name = GenerateRandomName();
			created_sprite value = new created_sprite
			{
				sprite = sprite,
				tag = tag
			};
			debug_created_sprites_list.Add(sprite.name, value);
		}
		return sprite;
	}

	public static Texture2D CreateTexture2D(int width, int height, TextureFormat format, string tag)
	{
		Texture2D texture2D = new Texture2D(width, height, format, false);
		if (Application.isEditor)
		{
			texture2D.name = GenerateRandomName();
			created_texture value = new created_texture
			{
				tex = texture2D,
				tag = tag
			};
			debug_created_textures_list.Add(texture2D.name, value);
		}
		return texture2D;
	}

	public static Texture2D CreateTexture2D(int width, int height, string tag)
	{
		Texture2D texture2D = new Texture2D(width, height);
		if (Application.isEditor)
		{
			texture2D.name = GenerateRandomName();
			created_texture value = new created_texture
			{
				tex = texture2D,
				tag = tag
			};
			debug_created_textures_list.Add(texture2D.name, value);
		}
		return texture2D;
	}
}
