using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace NothingBuds.Bluetooth;

public sealed class BluetoothEndPoint : EndPoint
{
	public string Mac { get; }

	public int Channel { get; }

	public override AddressFamily AddressFamily => (AddressFamily)32;

	public BluetoothEndPoint(string mac, int channel)
	{
		Mac = mac;
		Channel = channel;
	}

	public override EndPoint Create(SocketAddress socketAddress)
	{
		return this;
	}

	public override SocketAddress Serialize()
	{
		SocketAddress socketAddress = new SocketAddress(AddressFamily, 30);
		byte[] array = ParseMac(Mac);
		Array.Reverse(array);
		for (int i = 0; i < 6; i++)
		{
			socketAddress[2 + i] = array[i];
		}
		socketAddress[8] = 0;
		socketAddress[9] = 0;
		uint channel = (uint)Channel;
		socketAddress[26] = (byte)(channel & 0xFF);
		socketAddress[27] = (byte)((channel >> 8) & 0xFF);
		socketAddress[28] = (byte)((channel >> 16) & 0xFF);
		socketAddress[29] = (byte)((channel >> 24) & 0xFF);
		return socketAddress;
	}

	public static byte[] ParseMac(string mac)
	{
		string text = mac.Replace(":", "").Replace("-", "");
		if (text.Length != 12)
		{
			throw new ArgumentException("MAC must be 12 hex digits", "mac");
		}
		byte[] array = new byte[6];
		for (int i = 0; i < 6; i++)
		{
			array[i] = Convert.ToByte(text.Substring(i * 2, 2), 16);
		}
		return array;
	}

	public static string Normalize(string mac)
	{
		byte[] source = ParseMac(mac);
		return string.Join(":", source.Select((byte x) => x.ToString("X2")));
	}

	public static byte[] ToSockaddr(string mac, int channel)
	{
		byte[] array = new byte[30];
		array[0] = 32;
		array[1] = 0;
		byte[] array2 = ParseMac(mac);
		Array.Reverse(array2);
		Array.Copy(array2, 0, array, 2, 6);
		array[26] = (byte)(channel & 0xFF);
		array[27] = (byte)((channel >>> 8) & 0xFF);
		array[28] = (byte)((channel >>> 16) & 0xFF);
		array[29] = (byte)((channel >>> 24) & 0xFF);
		return array;
	}
}
