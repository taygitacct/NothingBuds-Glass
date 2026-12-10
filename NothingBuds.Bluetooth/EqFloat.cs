using System;

namespace NothingBuds.Bluetooth;

public static class EqFloat
{
	private static readonly byte[] Template = new byte[53]
	{
		3, 0, 0, 0, 0, 1, 0, 0, 0, 0,
		0, 0, 117, 68, 195, 245, 40, 63, 2, 0,
		0, 0, 0, 0, 192, 90, 69, 0, 0, 128,
		63, 0, 0, 0, 0, 0, 0, 0, 12, 67,
		205, 204, 76, 63, 0, 0, 0, 0, 0, 0,
		0, 0, 0
	};

	public static byte[] Encode(float f, bool total)
	{
		byte[] bytes = BitConverter.GetBytes(f);
		Array.Reverse(bytes);
		if (f != 0f && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0)
		{
			bytes[3] = (byte)((bytes[3] | 0x80) & 0xFF);
		}
		Array.Reverse(bytes);
		if (total && f >= 0f)
		{
			return new byte[4] { 0, 0, 0, 128 };
		}
		return bytes;
	}

	public static float Decode(byte[] le)
	{
		byte b = le[3];
		byte b2 = le[2];
		byte b3 = le[1];
		byte b4 = le[0];
		byte[] array = new byte[4] { b4, b3, b2, b };
		if (b == 0 && b2 == 0 && b3 == 0 && (b4 & 0x80) != 0)
		{
			array[0] = (byte)(b4 & 0x7F);
			return 0f - BitConverter.ToSingle(array, 0);
		}
		return BitConverter.ToSingle(array, 0);
	}

	public static byte[] BuildCurve(float bass, float mid, float treble)
	{
		if (Template.Length != 53)
		{
			throw new InvalidOperationException("curve template corrupt");
		}
		float[] array = new float[3] { mid, treble, bass };
		float num = 0f;
		float[] array2 = array;
		foreach (float num2 in array2)
		{
			if (num2 > num)
			{
				num = num2;
			}
		}
		byte[] array3 = (byte[])Template.Clone();
		Encode(num / -1f, total: true).CopyTo(array3, 1);
		for (int j = 0; j < 3; j++)
		{
			Encode(array[j], total: false).CopyTo(array3, 6 + j * 13);
		}
		return array3;
	}

	public static float[] ParseCurve(byte[] payload)
	{
		float[] array = new float[3];
		for (int i = 0; i < 3; i++)
		{
			int num = 6 + i * 13;
			if (num + 4 > payload.Length)
			{
				break;
			}
			array[i] = Decode(payload[num..(num + 4)]);
		}
		return new float[3]
		{
			array[2],
			array[0],
			array[1]
		};
	}
}
