namespace NothingBuds.Bluetooth;

public static class ListeningLabels
{
	public static string Label(ListeningPreset p)
	{
		return p switch
		{
			ListeningPreset.Dirac => "Dirac OPTEO", 
			ListeningPreset.Rock => "Rock", 
			ListeningPreset.Electronic => "Electronic", 
			ListeningPreset.Pop => "Pop", 
			ListeningPreset.Vocals => "Enhance vocals", 
			ListeningPreset.Classical => "Classical", 
			ListeningPreset.Custom => "Custom", 
			_ => p.ToString(), 
		};
	}
}
