using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class Packet
{
	private byte[] incoming_data;

	private List<byte> outgoing_data;

	private int read_iterator;

	private bool unreadable;

	public Packet(byte[] incoming_data)
	{
		this.incoming_data = incoming_data ?? Array.Empty<byte>();
	}

	public Packet()
	{
		outgoing_data = new List<byte>(128);
	}

	public void PutByte(byte B)
	{
		if (outgoing_data == null)
		{
			outgoing_data = new List<byte>(16);
		}
		outgoing_data.Add(B);
	}

	public void PutShort(short S)
	{
		if (outgoing_data == null)
		{
			outgoing_data = new List<byte>(16);
		}
		outgoing_data.Add((byte)S);
		outgoing_data.Add((byte)(S >> 8));
	}

	public void PutString(string str)
	{
		if (outgoing_data == null)
		{
			outgoing_data = new List<byte>(16);
		}
		if (Startup.StringNullOrEmpty(str))
		{
			str = string.Empty;
		}
		byte[] bytes = Encoding.Unicode.GetBytes(str);
		int num = bytes.Length;
		if (num > 65535)
		{
			num = (((bytes[65533] & 0xFC) == 0xD8) ? 65532 : 65534);
		}
		outgoing_data.Add((byte)num);
		outgoing_data.Add((byte)(num >> 8));
		for (int i = 0; i < num; i++)
		{
			outgoing_data.Add(bytes[i]);
		}
	}

	public void PutLong(int i)
	{
		if (outgoing_data == null)
		{
			outgoing_data = new List<byte>(16);
		}
		outgoing_data.Add((byte)i);
		outgoing_data.Add((byte)(i >> 8));
		outgoing_data.Add((byte)(i >> 16));
		outgoing_data.Add((byte)(i >> 24));
	}

	public byte GetByte()
	{
		if (unreadable)
		{
			return 0;
		}
		if (read_iterator + 1 > incoming_data.Length)
		{
			return MarkUnreadableAndDefault((byte)0);
		}
		return incoming_data[read_iterator++];
	}

	public short GetShort()
	{
		if (unreadable)
		{
			return 0;
		}
		if (read_iterator + 2 > incoming_data.Length)
		{
			return MarkUnreadableAndDefault((short)0);
		}
		byte b = incoming_data[read_iterator++];
		byte b2 = incoming_data[read_iterator++];
		return (short)(b | (b2 << 8));
	}

	public string GetString()
	{
		if (unreadable)
		{
			return string.Empty;
		}
		int num = GetShort();
		if (unreadable)
		{
			return string.Empty;
		}
		if (num < 0 || incoming_data == null || read_iterator + num > incoming_data.Length)
		{
			return MarkUnreadableAndDefault(string.Empty);
		}
		if (num == 0)
		{
			return string.Empty;
		}
		try
		{
			byte[] array = new byte[num];
			Buffer.BlockCopy(incoming_data, read_iterator, array, 0, num);
			read_iterator += num;
			return Encoding.Unicode.GetString(array);
		}
		catch (Exception ex)
		{
			Debug.Log("<color=#ff0000>PACKET STRING DECODE ERROR</color> ... " + ex);
			return string.Empty;
		}
	}

	public int GetLong()
	{
		if (unreadable)
		{
			return 0;
		}
		if (read_iterator + 4 > incoming_data.Length)
		{
			return MarkUnreadableAndDefault(0);
		}
		byte b = incoming_data[read_iterator++];
		byte b2 = incoming_data[read_iterator++];
		byte b3 = incoming_data[read_iterator++];
		byte b4 = incoming_data[read_iterator++];
		return b | (b2 << 8) | (b3 << 16) | (b4 << 24);
	}

	public byte[] ToByteArray()
	{
		if (outgoing_data == null || outgoing_data.Count == 0)
		{
			return Array.Empty<byte>();
		}
		return outgoing_data.ToArray();
	}


	private T MarkUnreadableAndDefault<T>(T def)
	{
		unreadable = true;
		Debug.Log("<color=#ff0000>PACKET ERROR</color> ... attempted to read beyond buffer.");
		return def;
	}
}
