using System;

namespace NothingBuds.Bluetooth;

public static class Crc16
{
	public static ushort Modbus(ReadOnlySpan<byte> data)
	{
		ushort num = ushort.MaxValue;
		ReadOnlySpan<byte> readOnlySpan = data;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte b = readOnlySpan[i];
			num ^= b;
			for (int j = 0; j < 8; j++)
			{
				num = (((num & 1) != 0) ? ((ushort)((num >> 1) ^ 0xA001)) : ((ushort)(num >> 1)));
			}
		}
		return num;
	}
}
