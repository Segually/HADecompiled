using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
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

		public string Username { get; set; } = "";

		public string ItemName { get; set; } = "";

		public int Quantity { get; set; }

		public Dictionary<string, string> Strings { get; private set; } = new Dictionary<string, string>();

		public Dictionary<string, short> Shorts { get; private set; } = new Dictionary<string, short>();

		public Dictionary<string, int> Longs { get; private set; } = new Dictionary<string, int>();

		public int GemsAmount { get; set; }

		public int GiftId { get; set; }
	}

	public static class GiftCodeReader
	{
		private const string PUBLIC_MODULUS = "zLWUWonflIgLTfjYk0OF6q4f38ELB1lWX8apgv4p+y62XWgKoj6pi3Z9xoES7zGpGhCy/gmIZCKaDi4vzvpjrCOnNpI748T7zYXzCb4MHhjqimrd3XI6kRpz4/RSdrZMiqGVifFbggAlGV3DHV2T3kbwM+uYGXZfR6rJEEcn4WNJcWwdZF6haK1F563uwAvz57yeI76TXmajE3E9/JGlNqsIGtEvQN2oMvcrsrwaKGuEgLdiBFasBDuc+hhRSOtJRTv8u68Xu7WIrUfUy8ON7xCH2cXHnXej8VV2COF3pWsEeWSruuFPLufiEEkmcp7Kasly/Ep7E7VCXnc5WOzxcQ==";

		private const string PUBLIC_EXPONENT = "AQAB";

		public static bool TryRead(string giftCode, out DecodedGift gift, out string error)
		{
			gift = new DecodedGift();
			error = "";
			byte[] array;
			try
			{
				array = DecodeGiftBase64(giftCode);
				if (array == null || array.Length < 3)
				{
					error = "Malformed code (too short).";
					return false;
				}
				byte version;
				uint payloadLen;
				uint sigLen;
				string err;
				if (!TryPreflight(array, out version, out payloadLen, out sigLen, out err))
				{
					error = err;
					return false;
				}
			}
			catch (Exception ex)
			{
				error = "Failed to read gift code: " + ex.Message;
				return false;
			}
			try
			{
				using (MemoryStream memoryStream = new MemoryStream(array))
				{
					int num = memoryStream.ReadByte();
					uint num2 = ReadVarUInt(memoryStream);
					if ((uint)(memoryStream.Length - memoryStream.Position) < num2)
					{
						error = "Malformed code (declared payload longer than data).";
						return false;
					}
					byte[] array2 = new byte[num2];
					if (memoryStream.Read(array2, 0, (int)num2) != num2)
					{
						error = "Malformed code (payload).";
						return false;
					}
					uint num3 = ReadVarUInt(memoryStream);
					if (num3 - 1 >= 1024)
					{
						error = "Malformed code (signature length).";
						return false;
					}
					if ((uint)(memoryStream.Length - memoryStream.Position) < num3)
					{
						error = "Malformed code (signature truncated).";
						return false;
					}
					byte[] array3 = new byte[num3];
					if (memoryStream.Read(array3, 0, (int)num3) != num3)
					{
						error = "Malformed code (signature).";
						return false;
					}
					if (num != 4 && num != 5)
					{
						error = string.Format("Unsupported version: {0}.", num);
						return false;
					}
					if (!VerifySignature(array2, array3))
					{
						error = "Invalid signature (code not authentic or altered).";
						return false;
					}
					byte[] buf = Inflate(array2);
					gift = DeserializeEnvelope(buf, (byte)num);
					return true;
				}
			}
			catch (EndOfStreamException)
			{
				error = "Malformed code (truncated).";
				return false;
			}
			catch (Exception ex2)
			{
				error = "Failed to read gift code: " + ex2.Message;
				return false;
			}
		}

		private static bool TryPreflight(byte[] raw, out byte version, out uint payloadLen, out uint sigLen, out string err)
		{
			version = 0;
			payloadLen = 0u;
			sigLen = 0u;
			err = "";
			using (MemoryStream memoryStream = new MemoryStream(raw))
			{
				int num = memoryStream.ReadByte();
				if (num < 0)
				{
					err = "Malformed code (empty).";
					return false;
				}
				version = (byte)num;
				payloadLen = ReadVarUInt(memoryStream);
				if ((uint)(memoryStream.Length - memoryStream.Position) < payloadLen)
				{
					err = "Malformed code (payload length exceeds data).";
					return false;
				}
				if (memoryStream.Seek(payloadLen, SeekOrigin.Current) != memoryStream.Position)
				{
					err = "Malformed code (payload).";
					return false;
				}
				sigLen = ReadVarUInt(memoryStream);
				if (sigLen - 1 >= 1024)
				{
					err = "Malformed code (bad signature length).";
					return false;
				}
				if ((uint)(memoryStream.Length - memoryStream.Position) < sigLen)
				{
					err = "Malformed code (signature truncated).";
					return false;
				}
				return true;
			}
		}

		private static byte[] DecodeGiftBase64(string s)
		{
			if (s == null)
			{
				throw new ArgumentNullException("s");
			}
			string text = s.Trim();
			StringBuilder stringBuilder = new StringBuilder(text.Length);
			for (int i = 0; i < text.Length; i++)
			{
				if (!char.IsWhiteSpace(text[i]))
				{
					stringBuilder.Append(text[i]);
				}
			}
			string text2 = stringBuilder.ToString().Replace('-', '+').Replace('_', '/');
			switch (text2.Length % 4)
			{
			case 1:
				throw new FormatException("Invalid Base64 length.");
			case 2:
				text2 += "==";
				break;
			case 3:
				text2 += "=";
				break;
			}
			return Convert.FromBase64String(text2);
		}

		private static bool VerifySignature(byte[] message, byte[] signature)
		{
			using (RSACryptoServiceProvider rSACryptoServiceProvider = new RSACryptoServiceProvider(2048))
			{
				RSAParameters parameters = default(RSAParameters);
				parameters.Modulus = Convert.FromBase64String(PUBLIC_MODULUS);
				parameters.Exponent = Convert.FromBase64String(PUBLIC_EXPONENT);
				rSACryptoServiceProvider.ImportParameters(parameters);
				using (SHA256 sHA = SHA256.Create())
				{
					byte[] rgbHash = sHA.ComputeHash(message);
					return rSACryptoServiceProvider.VerifyHash(rgbHash, CryptoConfig.MapNameToOID("SHA256"), signature);
				}
			}
		}

		private static DecodedGift DeserializeEnvelope(byte[] buf, byte version)
		{
			using (MemoryStream s = new MemoryStream(buf))
			{
				uint num = ReadVarUInt(s);
				if (num == 1)
				{
					DecodedGift decodedGift = new DecodedGift();
					decodedGift.Kind = GiftKind.Item;
					decodedGift.Username = ReadString(s);
					decodedGift.ItemName = ReadString(s);
					decodedGift.Quantity = ReadVarInt(s);
					decodedGift.GiftId = ((version >= 5) ? ReadVarInt(s) : 0);
					uint num2 = ReadVarUInt(s);
					for (int i = 0; i < num2; i++)
					{
						string key = ReadString(s);
						decodedGift.Strings[key] = ReadString(s);
					}
					uint num3 = ReadVarUInt(s);
					for (int j = 0; j < num3; j++)
					{
						string key2 = ReadString(s);
						decodedGift.Shorts[key2] = ReadInt16LE(s);
					}
					uint num4 = ReadVarUInt(s);
					for (int k = 0; k < num4; k++)
					{
						string key3 = ReadString(s);
						decodedGift.Longs[key3] = ReadInt32LE(s);
					}
					EnsureEof(s);
					return decodedGift;
				}
				if (num == 2)
				{
					DecodedGift decodedGift2 = new DecodedGift();
					decodedGift2.Kind = GiftKind.Gems;
					decodedGift2.Username = ReadString(s);
					decodedGift2.GemsAmount = ReadVarInt(s);
					decodedGift2.GiftId = ((version >= 5) ? ReadVarInt(s) : 0);
					EnsureEof(s);
					return decodedGift2;
				}
				throw new InvalidDataException("Unknown gift kind.");
			}
		}

		private static void EnsureEof(Stream s)
		{
			if (s.Position != s.Length)
			{
				throw new InvalidDataException("Trailing bytes in payload.");
			}
		}

		private static string ReadString(Stream s)
		{
			uint num = ReadVarUInt(s);
			byte[] array = new byte[num];
			if (s.Read(array, 0, (int)num) != num)
			{
				throw new InvalidDataException("Unexpected EOF (string).");
			}
			return Encoding.UTF8.GetString(array);
		}

		private static short ReadInt16LE(Stream s)
		{
			byte[] array = new byte[2];
			if (s.Read(array, 0, 2) != 2)
			{
				throw new InvalidDataException("Unexpected EOF (short).");
			}
			return BitConverter.ToInt16(array, 0);
		}

		private static int ReadInt32LE(Stream s)
		{
			byte[] array = new byte[4];
			if (s.Read(array, 0, 4) != 4)
			{
				throw new InvalidDataException("Unexpected EOF (int).");
			}
			return BitConverter.ToInt32(array, 0);
		}

		private static uint ReadVarUInt(Stream s)
		{
			uint num = 0u;
			for (int i = 0; i <= 35; i += 7)
			{
				int num2 = s.ReadByte();
				if (num2 < 0)
				{
					throw new EndOfStreamException();
				}
				num |= (uint)((num2 & 0x7F) << i);
				if ((num2 & 0x80) == 0)
				{
					return num;
				}
			}
			throw new InvalidDataException("VarUInt too long");
		}

		private static int ReadVarInt(Stream s)
		{
			uint num = ReadVarUInt(s);
			return (int)((num >> 1) ^ (0 - (num & 1)));
		}

		private static byte[] Inflate(byte[] input)
		{
			using (MemoryStream stream = new MemoryStream(input))
			{
				using (DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress))
				{
					using (MemoryStream memoryStream = new MemoryStream())
					{
						deflateStream.CopyTo(memoryStream);
						return memoryStream.ToArray();
					}
				}
			}
		}
	}

	public static GiftsControl Instance;

	public TMP_InputField input_username;

	public TextMeshProUGUI username_text;

	public TMP_InputField input_gift_code;

	public void Init()
	{
		Instance = this;
		bool flag = string.IsNullOrWhiteSpace(PlayerData.Instance.GetGlobalString("username_gifts"));
		transform.Find("screen1").gameObject.SetActive(flag);
		transform.Find("screen2").gameObject.SetActive(!flag);
		if (!flag)
		{
			DrawScreen2();
		}
	}

	public void AcceptUsername()
	{
		string text = input_username.text;
		if (text.Length < 4)
		{
			PopupControl.Instance.ShowMessage("Username too short!", PopupControl.context.message, "OKAY");
			return;
		}
		PlayerData.Instance.SetGlobalString("username_gifts", text);
		transform.Find("screen1").gameObject.SetActive(false);
		transform.Find("screen2").gameObject.SetActive(true);
		DrawScreen2();
	}

	public void AcceptGiftCode()
	{
		DecodedGift gift = new DecodedGift();
		string error;
		if (!GiftCodeReader.TryRead(input_gift_code.text, out gift, out error))
		{
			PopupControl.Instance.ShowMessage("Error: Invalid Gift Code", PopupControl.context.message, "OKAY");
			Debug.Log(error);
			return;
		}
		string username = gift.Username;
		string globalString = PlayerData.Instance.GetGlobalString("username_gifts");
		if (username != globalString)
		{
			PopupControl.Instance.ShowMessage("Error\nThis gift if intended for <color=#00ffff>" + gift.Username + "</color>.\nBut your username is <color=#ff0000>" + globalString + "</color>", PopupControl.context.message, "OKAY");
			return;
		}
		int globalShort = PlayerData.Instance.GetGlobalShort("n_gift_codes_redeemed");
		for (int i = 0; i < globalShort; i++)
		{
			if (PlayerData.Instance.GetGlobalLong("gift_code_" + i) == gift.GiftId)
			{
				PopupControl.Instance.ShowMessage("Error: Gift already redeemed!", PopupControl.context.message, "OKAY");
				return;
			}
		}
		if (gift.Kind == GiftKind.Gems)
		{
			PopupControl.Instance.ShowMessage("Received: " + gift.GemsAmount + " Gems!", PopupControl.context.message, "OKAY");
			PlayerData.Instance.SetGlobalShort("GEMS", gift.GemsAmount + PlayerData.Instance.GetGlobalShort("GEMS"));
		}
		else
		{
			if (gift.Kind != GiftKind.Item)
			{
				return;
			}
			string itemName = gift.ItemName;
			ExtraInventoryData extraInventoryData = new ExtraInventoryData();
			foreach (KeyValuePair<string, string> @string in gift.Strings)
			{
				extraInventoryData.SetString(@string.Key, @string.Value);
			}
			foreach (KeyValuePair<string, short> @short in gift.Shorts)
			{
				extraInventoryData.SetShort(@short.Key, @short.Value);
			}
			foreach (KeyValuePair<string, int> @long in gift.Longs)
			{
				extraInventoryData.SetLong(@long.Key, @long.Value);
			}
			InventoryItem inventoryItem = new InventoryItem(itemName, extraInventoryData);
			int quantity = gift.Quantity;
			ItemCountPair special_item_data = new ItemCountPair(inventoryItem, quantity);
			if (!inventory_ctr.Instance.CanReceiveItem(inventoryItem, quantity))
			{
				PopupControl.Instance.ShowMessage("Inventory Full! Make some space in your inventory, and try again.", PopupControl.context.none, special_item_data);
				return;
			}
			inventory_ctr.Instance.GiveItem(inventoryItem, quantity, "");
			PopupControl.Instance.ShowMessage("Received: x" + quantity + " " + itemName, PopupControl.context.none, special_item_data);
		}
		PlayerData.Instance.SetGlobalLong("gift_code_" + globalShort, gift.GiftId);
		PlayerData.Instance.SetGlobalShort("n_gift_codes_redeemed", globalShort + 1);
		AudioControl.Instance.Play(AudioControl.Instance.sfx_unlock_chest);
		WindowControl.Instance.CloseMiniwindow(true, true);
	}

	private void DrawScreen1()
	{
	}

	private void DrawScreen2()
	{
		username_text.text = "Your username is <color=#00ff00>" + PlayerData.Instance.GetGlobalString("username_gifts") + "</color>";
	}
}
