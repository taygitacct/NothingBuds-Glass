using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace NothingBuds.Services;

public static class PairedScanner
{
	private const string DevicesKey = "SYSTEM\\CurrentControlSet\\Services\\BTHPORT\\Parameters\\Devices";

	public static List<ScannedDevice> GetPairedDevices()
	{
		List<ScannedDevice> list = new List<ScannedDevice>();
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\BTHPORT\\Parameters\\Devices");
			if (registryKey == null)
			{
				return list;
			}
			string[] subKeyNames = registryKey.GetSubKeyNames();
			foreach (string text in subKeyNames)
			{
				string text2 = NormalizeSubkey(text);
				if (text2 == null)
				{
					continue;
				}
				string text3 = text2;
				try
				{
					using RegistryKey registryKey2 = registryKey.OpenSubKey(text);
					if (registryKey2?.GetValue("Name") is byte[] array && array.Length != 0)
					{
						text3 = DecodeName(array);
					}
					text3 = (string.IsNullOrWhiteSpace(text3) ? text2 : text3.Trim());
				}
				catch
				{
				}
				list.Add(new ScannedDevice(text2, text3));
			}
		}
		catch
		{
		}
		return list;
	}

	private static string? NormalizeSubkey(string sub)
	{
		string h = sub.Trim().Replace(":", "").Replace("-", "")
			.ToLowerInvariant();
		if (h.Length != 12 || !h.All((char c) => Uri.IsHexDigit(c)))
		{
			return null;
		}
		return string.Join(":", from i in Enumerable.Range(0, 6)
			select h.Substring(i * 2, 2)).ToUpperInvariant();
	}

	private static string DecodeName(byte[] bytes)
	{
		int num = Array.IndexOf(bytes, (byte)0);
		if (num >= 0)
		{
			bytes = bytes[..num];
		}
		try
		{
			string text = Encoding.UTF8.GetString(bytes);
			if (!string.IsNullOrWhiteSpace(text) && !text.Contains('\ufffd'))
			{
				return text;
			}
		}
		catch
		{
		}
		return Encoding.Latin1.GetString(bytes);
	}
}
