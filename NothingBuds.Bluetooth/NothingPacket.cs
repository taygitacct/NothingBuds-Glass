using System;

namespace NothingBuds.Bluetooth;

public static class NothingPacket
{
	public static byte[] Build(ushort command, ReadOnlySpan<byte> payload, byte opId)
	{
		byte[] array = new byte[8 + payload.Length + 2];
		array[0] = 85;
		array[1] = 96;
		array[2] = 1;
		array[3] = (byte)(command & 0xFF);
		array[4] = (byte)((command >> 8) & 0xFF);
		array[5] = (byte)payload.Length;
		array[6] = 0;
		array[7] = opId;
		payload.CopyTo(array.AsSpan(8));
		ushort num = Crc16.Modbus(array.AsSpan(0, 8 + payload.Length));
		array[8 + payload.Length] = (byte)(num & 0xFF);
		array[8 + payload.Length + 1] = (byte)((num >> 8) & 0xFF);
		return array;
	}

	public static bool TryParse(ReadOnlySpan<byte> frame, out ushort command, out byte opId, out byte[] payload)
	{
		command = 0;
		opId = 0;
		payload = Array.Empty<byte>();
		if (frame.Length < 10 || frame[0] != 85)
		{
			return false;
		}
		int num = frame[5];
		if (frame.Length < 8 + num + 2)
		{
			return false;
		}
		ushort num2 = (ushort)(frame[8 + num] | (frame[8 + num + 1] << 8));
		if (Crc16.Modbus(frame.Slice(8, num)) != num2)
		{
			return false;
		}
		command = (ushort)(frame[3] | (frame[4] << 8));
		opId = frame[7];
		payload = frame.Slice(8, num).ToArray();
		return true;
	}
}
