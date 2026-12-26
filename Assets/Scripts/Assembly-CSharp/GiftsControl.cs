using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

public class GiftsControl : MonoBehaviour
{
	public enum GiftKind : uint
	{
		Item = 1u,
		Gems = 2u
	}

	public sealed class DecodedGift
	{
		public GiftKind Kind { get; set; }

		public string Username { get; set; }

		public string ItemName { get; set; }

		public int Quantity { get; set; }

		public Dictionary<string, string> Strings { get; private set; }

		public Dictionary<string, short> Shorts { get; private set; }

		public Dictionary<string, int> Longs { get; private set; }

		public int GemsAmount { get; set; }

		public int GiftId { get; set; }
	}

	public static class GiftCodeReader
	{
		public static bool TryRead(string giftCode, out DecodedGift gift, out string error)
		{
			gift = null;
			error = null;
			return false;
		}

		private static bool TryPreflight(byte[] raw, out byte version, out uint payloadLen, out uint sigLen, out string err)
		{
			version = default;
			payloadLen = default;
			sigLen = default;
			err = null;
			return false;
		}

		private static byte[] DecodeGiftBase64(string s)
		{
			return null;
		}

		private static bool VerifySignature(byte[] message, byte[] signature)
		{
			return false;
		}

		private static DecodedGift DeserializeEnvelope(byte[] buf, byte version)
		{
			return null;
		}

		private static void EnsureEof(Stream s)
		{
		}

		private static string ReadString(Stream s)
		{
			return null;
		}

		private static short ReadInt16LE(Stream s)
		{
			return 0;
		}

		private static int ReadInt32LE(Stream s)
		{
			return 0;
		}

		private static uint ReadVarUInt(Stream s)
		{
			return 0u;
		}

		private static int ReadVarInt(Stream s)
		{
			return 0;
		}

		private static byte[] Inflate(byte[] input)
		{
			return null;
		}
	}

	public static GiftsControl Instance;

	public TMP_InputField input_username;

	public TextMeshProUGUI username_text;

	public TMP_InputField input_gift_code;

	public void Init()
	{
	}

	public void AcceptUsername()
	{
	}

	public void AcceptGiftCode()
	{
	}

	private void DrawScreen1()
	{
	}

	private void DrawScreen2()
	{
	}
}
