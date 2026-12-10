using System;
using System.Collections.Generic;
using System.Linq;

namespace NothingBuds.Bluetooth;

public static class DeviceCatalog
{
	public static readonly DeviceProfile Generic = new DeviceProfile("?", "Nothing earbuds", Array.Empty<string>(), HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Listening, null, Array.Empty<string>(), SingleImage: false);

	private static readonly DeviceProfile[] All = new DeviceProfile[20]
	{
		new DeviceProfile("B181", "Nothing Ear (1)", new string[1] { "Nothing ear (1)" }, HasAnc: true, HasInEar: true, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Legacy, "ear_one", new string[2] { "Black", "White" }, SingleImage: false),
		new DeviceProfile("B157", "Nothing Ear (stick)", new string[1] { "Ear (Stick)" }, HasAnc: false, HasInEar: true, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Legacy, "ear_stick", Array.Empty<string>(), SingleImage: false),
		new DeviceProfile("B155", "Nothing Ear (2)", new string[1] { "Ear (2)" }, HasAnc: true, HasInEar: true, HasBass: false, HasEarFit: true, HasPersonalAnc: true, EqHint.Legacy, "ear_two", new string[2] { "Black", "White" }, SingleImage: false),
		new DeviceProfile("B162", "Nothing Ear (a)", new string[1] { "Nothing Ear (a)" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Legacy, "ear_color", new string[3] { "Black", "White", "Yellow" }, SingleImage: false),
		new DeviceProfile("B163", "CMF Buds Pro", new string[1] { "Buds Pro" }, HasAnc: true, HasInEar: true, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Legacy, "ear_corsola", new string[3] { "Black", "Orange", "White" }, SingleImage: false),
		new DeviceProfile("B164", "CMF Neckband Pro", new string[1] { "Neckband Pro" }, HasAnc: true, HasInEar: false, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Legacy, "crobat", new string[2] { "Black", "White" }, SingleImage: true),
		new DeviceProfile("B168", "CMF Buds", new string[1] { "CMF Buds" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, "donphan", new string[3] { "Black", "White", "Orange" }, SingleImage: false),
		new DeviceProfile("B171", "Nothing Ear", new string[1] { "Nothing Ear" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Legacy, "ear_twos", new string[2] { "Black", "White" }, SingleImage: false),
		new DeviceProfile("B172", "CMF Buds Pro 2", new string[1] { "CMF Buds Pro 2" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Listening, "espeon", new string[4] { "Black", "White", "Orange", "Blue" }, SingleImage: false),
		new DeviceProfile("B174", "Nothing Ear (open)", new string[1] { "Nothing Ear (open)" }, HasAnc: false, HasInEar: false, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, "flaffy", new string[1] { "White" }, SingleImage: false),
		new DeviceProfile("B179", "CMF Buds 2", new string[1] { "CMF Buds 2" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Listening, "girafarig", new string[3] { "Dark grey", "Light green", "Orange" }, SingleImage: false)
		{
			ImageAliases = new Dictionary<string, string> { ["Dark grey"] = "black" }
		},
		new DeviceProfile("B184", "CMF Buds 2 Plus", new string[1] { "CMF Buds 2 Plus" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Listening, "gligar", new string[2] { "Blue", "White" }, SingleImage: false),
		new DeviceProfile("B185", "CMF Buds 2a", new string[1] { "CMF Buds 2a" }, HasAnc: true, HasInEar: false, HasBass: true, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, "hoothoot", new string[3] { "Black", "White", "Orange" }, SingleImage: false),
		new DeviceProfile("B173", "Nothing Ear (3)", new string[1] { "Nothing Ear (3)" }, HasAnc: true, HasInEar: true, HasBass: true, HasEarFit: true, HasPersonalAnc: false, EqHint.Listening, null, Array.Empty<string>(), SingleImage: false),
		new DeviceProfile("B190", "Nothing Ear (3a)", new string[1] { "Nothing Ear (3a)" }, HasAnc: true, HasInEar: true, HasBass: false, HasEarFit: true, HasPersonalAnc: false, EqHint.Listening, null, Array.Empty<string>(), SingleImage: false),
		new DeviceProfile("B193", "CMF Buds Neo", new string[2] { "CMF Buds Neo", "Buds Neo" }, HasAnc: true, HasInEar: false, HasBass: true, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, null, Array.Empty<string>(), SingleImage: false),
		new DeviceProfile("B170", "Nothing Headphone (1)", new string[1] { "Nothing Headphone (1)" }, HasAnc: true, HasInEar: false, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, null, Array.Empty<string>(), SingleImage: true),
		new DeviceProfile("B175", "CMF Headphone Pro", new string[1] { "CMF Headphone Pro" }, HasAnc: true, HasInEar: false, HasBass: false, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, "forretress", new string[3] { "Dark grey", "Light green", "Light grey" }, SingleImage: true),
		new DeviceProfile("B186", "Nothing Headphone (a)", new string[1] { "Nothing Headphone (a)" }, HasAnc: true, HasInEar: false, HasBass: true, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, "elekid", new string[2] { "Black", "Grey" }, SingleImage: true),
		new DeviceProfile("B189", "CMF Clip Pro", new string[1] { "CMF Clip Pro" }, HasAnc: false, HasInEar: false, HasBass: true, HasEarFit: false, HasPersonalAnc: false, EqHint.Listening, null, Array.Empty<string>(), SingleImage: false)
	};

	private static string Norm(string s)
	{
		return string.Join(" ", s.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
	}

	public static DeviceProfile Resolve(string? friendlyName)
	{
		if (!string.IsNullOrWhiteSpace(friendlyName))
		{
			string text = Norm(friendlyName);
			DeviceProfile[] all = All;
			foreach (DeviceProfile deviceProfile in all)
			{
				string[] btNames = deviceProfile.BtNames;
				for (int j = 0; j < btNames.Length; j++)
				{
					if (Norm(btNames[j]) == text)
					{
						return deviceProfile;
					}
				}
			}
		}
		return Generic;
	}

	public static DeviceProfile ByModel(string modelId)
	{
		return All.FirstOrDefault((DeviceProfile p) => p.ModelId == modelId) ?? Generic;
	}
}
