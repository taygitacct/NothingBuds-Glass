using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace NothingBuds.Services;

public static class AutoStart
{
	private const string ValueName = "NothingBuds";

	private static string ExePath => Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? "";

	public static bool IsEnabled()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey?.GetValue("NothingBuds") is string text && text.Contains("NothingBuds", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	public static void SetEnabled(bool on)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
			if (registryKey == null)
			{
				return;
			}
			if (on)
			{
				string exePath = ExePath;
				if (!string.IsNullOrEmpty(exePath))
				{
					registryKey.SetValue("NothingBuds", "\"" + exePath + "\" --minimized");
				}
			}
			else if (registryKey.GetValue("NothingBuds") != null)
			{
				registryKey.DeleteValue("NothingBuds");
			}
		}
		catch
		{
		}
	}
}
