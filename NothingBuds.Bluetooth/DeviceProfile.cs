using System.Collections.Generic;

namespace NothingBuds.Bluetooth;

public sealed record DeviceProfile(string ModelId, string MarketingName, string[] BtNames, bool HasAnc, bool HasInEar, bool HasBass, bool HasEarFit, bool HasPersonalAnc, EqHint Eq, string? ImagePrefix, string[] Colors, bool SingleImage)
{
	public Dictionary<string, string> ImageAliases { get; init; } = new Dictionary<string, string>();

	public string ColorToken(string color)
	{
		return color.ToLowerInvariant().Replace(' ', '_');
	}

	public string ImageToken(string color)
	{
		if (!ImageAliases.TryGetValue(color, out string value))
		{
			return ColorToken(color);
		}
		return value;
	}
}
