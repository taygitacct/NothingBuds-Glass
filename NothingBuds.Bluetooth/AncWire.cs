namespace NothingBuds.Bluetooth;

public static class AncWire
{
	public static byte ToWire(AncMode m)
	{
		return m switch
		{
			AncMode.Off => (byte)5, 
			AncMode.Transparency => (byte)7, 
			AncMode.Low => (byte)3, 
			AncMode.High => (byte)1, 
			AncMode.Mid => (byte)2, 
			AncMode.Adaptive => (byte)4, 
			_ => (byte)1, 
		};
	}

	public static AncMode FromWire(byte raw)
	{
		return raw switch
		{
			5 => AncMode.Off, 
			7 => AncMode.Transparency, 
			3 => AncMode.Low, 
			1 => AncMode.High, 
			2 => AncMode.Mid, 
			4 => AncMode.Adaptive, 
			_ => AncMode.High, 
		};
	}
}
