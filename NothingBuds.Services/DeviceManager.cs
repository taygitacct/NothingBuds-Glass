using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using NothingBuds.Bluetooth;

namespace NothingBuds.Services;

public sealed class DeviceManager : INotifyPropertyChanged, IDisposable
{
	private static readonly string StoreDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NothingBuds");

	private static readonly string StoreFile = Path.Combine(StoreDir, "devices.json");

	private readonly List<RememberedDevice> _remembered = new List<RememberedDevice>();

	private EarDevice? _active;

	private string _state = "Idle";

	private Timer? _watchdog;

	private readonly SemaphoreSlim _watchdogGate = new SemaphoreSlim(1, 1);

	private bool _disposed;

	public IReadOnlyList<RememberedDevice> Remembered => _remembered.AsReadOnly();

	public ObservableCollection<EarDevice> ConnectedDevices { get; } = new ObservableCollection<EarDevice>();

	public EarDevice? ActiveDevice
	{
		get
		{
			return _active;
		}
		private set
		{
			SetField(ref _active, value, "ActiveDevice");
		}
	}

	public string State
	{
		get
		{
			return _state;
		}
		private set
		{
			SetField(ref _state, value, "State");
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	public event Action? Changed;

	public DeviceManager()
	{
		Load();
	}

	private void OnLinkLost(EarDevice dev)
	{
		Changed?.Invoke();
		ReconnectSoonAsync(dev.Mac);
	}

	private void StartWatchdog()
	{
		if (_watchdog == null)
		{
			_watchdog = new Timer((object? _) =>
			{
				_ = WatchdogTickAsync();
			}, null, TimeSpan.FromSeconds(5L), TimeSpan.FromSeconds(5L));
		}
	}

	private async Task ReconnectSoonAsync(string mac)
	{
		await Task.Delay(2500);
		if (_disposed || !IsRemembered(mac))
		{
			return;
		}
		EarDevice earDevice = ConnectedDevices.FirstOrDefault((EarDevice d) => d.Mac == mac);
		if (earDevice == null || !earDevice.Connected)
		{
			RememberedDevice rememberedDevice = _remembered.FirstOrDefault((RememberedDevice d) => d.Mac == mac);
			if (rememberedDevice != null)
			{
				await TryConnectAsync(rememberedDevice, CancellationToken.None, 5000);
			}
		}
	}

	private async Task WatchdogTickAsync()
	{
		bool flag = _disposed;
		if (!flag)
		{
			flag = !(await _watchdogGate.WaitAsync(0));
		}
		if (flag)
		{
			return;
		}
		try
		{
			_ = 1;
			try
			{
				foreach (RememberedDevice r in _remembered.ToList())
				{
					EarDevice earDevice = ConnectedDevices.FirstOrDefault((EarDevice d) => d.Mac == r.Mac);
					if (earDevice == null || !earDevice.Connected)
					{
						await TryConnectAsync(r, CancellationToken.None, 4000);
					}
				}
				UpdateState();
			}
			catch (Exception ex)
			{
				Log.Info("Watchdog: " + ex.Message);
			}
		}
		finally
		{
			_watchdogGate.Release();
		}
	}

	private void UpdateState()
	{
		int num = Enumerable.Count(ConnectedDevices, (EarDevice d) => d.Connected);
		if (_remembered.Count == 0)
		{
			State = "No remembered devices — use Add device";
		}
		else if (num == ConnectedDevices.Count && num == _remembered.Count && num > 0)
		{
			State = $"Connected ({num})";
		}
		else if (num > 0)
		{
			State = $"Connected ({num}/{_remembered.Count}) — retrying…";
		}
		else if (ConnectedDevices.Count > 0)
		{
			State = "Reconnecting…";
		}
		else
		{
			State = "No remembered devices reachable — retrying…";
		}
	}

	private void Load()
	{
		try
		{
			if (!File.Exists(StoreFile))
			{
				return;
			}
			List<RememberedDevice> list = JsonSerializer.Deserialize<List<RememberedDevice>>(File.ReadAllText(StoreFile));
			if (list == null)
			{
				return;
			}
			foreach (RememberedDevice item in list)
			{
				string baseModel = (string.IsNullOrEmpty(item.BaseModel) ? DeviceCatalog.Resolve(item.Name).ModelId : item.BaseModel);
				_remembered.Add(new RememberedDevice(BluetoothEndPoint.Normalize(item.Mac), item.Name, baseModel, item.SelectedColor ?? "", item.LastConnected, item.LatencyOn));
			}
		}
		catch
		{
		}
	}

	private void Save()
	{
		try
		{
			Directory.CreateDirectory(StoreDir);
			File.WriteAllText(StoreFile, JsonSerializer.Serialize(_remembered, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}

	public void Remember(string mac, string name, string baseModel = "B172")
	{
		mac = BluetoothEndPoint.Normalize(mac);
		string selectedColor = _remembered.FirstOrDefault((RememberedDevice d) => d.Mac == mac)?.SelectedColor ?? "";
		bool latencyOn = _remembered.FirstOrDefault((RememberedDevice d) => d.Mac == mac)?.LatencyOn ?? false;
		_remembered.RemoveAll((RememberedDevice d) => d.Mac == mac);
		_remembered.Add(new RememberedDevice(mac, name, baseModel, selectedColor, DateTime.UtcNow, latencyOn));
		Save();
		Changed?.Invoke();
	}

	public void RememberColor(string mac, string color)
	{
		mac = BluetoothEndPoint.Normalize(mac);
		int num = _remembered.FindIndex((RememberedDevice d) => d.Mac == mac);
		if (num >= 0 && _remembered[num].SelectedColor != color)
		{
			_remembered[num] = _remembered[num] with
			{
				SelectedColor = color
			};
			Save();
		}
	}

	public bool LatencyFor(string mac)
	{
		return _remembered.FirstOrDefault((RememberedDevice d) => d.Mac == BluetoothEndPoint.Normalize(mac))?.LatencyOn ?? false;
	}

	public void RememberLatency(string mac, bool on)
	{
		mac = BluetoothEndPoint.Normalize(mac);
		int num = _remembered.FindIndex((RememberedDevice d) => d.Mac == mac);
		if (num >= 0 && _remembered[num].LatencyOn != on)
		{
			_remembered[num] = _remembered[num] with
			{
				LatencyOn = on
			};
			Save();
		}
	}

	public void Forget(string mac)
	{
		mac = BluetoothEndPoint.Normalize(mac);
		_remembered.RemoveAll((RememberedDevice d) => d.Mac == mac);
		EarDevice live = ConnectedDevices.FirstOrDefault((EarDevice d) => d.Mac == mac);
		if (live != null)
		{
			if (ActiveDevice == live)
			{
				ActiveDevice = ConnectedDevices.FirstOrDefault((EarDevice d) => d != live);
			}
			ConnectedDevices.Remove(live);
			live.Dispose();
		}
		Save();
		Changed?.Invoke();
	}

	public bool IsRemembered(string mac)
	{
		return _remembered.Any((RememberedDevice d) => d.Mac == BluetoothEndPoint.Normalize(mac));
	}

	public async Task AutoConnectAsync(CancellationToken ct = default(CancellationToken))
	{
		StartWatchdog();
		Log.Info($"AutoConnect start, remembered={_remembered.Count}");
		if (_remembered.Count == 0)
		{
			State = "No remembered devices — use Add device";
			return;
		}
		State = $"Connecting to {_remembered.Count} remembered device(s)…";
		await Task.WhenAll((from r in _remembered.OrderByDescending((RememberedDevice d) => d.LastConnected).ToList()
			select TryConnectAsync(r, ct)).ToArray());
		Log.Info($"AutoConnect done, connected={ConnectedDevices.Count}");
		PickActive();
		UpdateState();
		Changed?.Invoke();
	}

	private void PickActive()
	{
		List<EarDevice> list = ConnectedDevices.Where((EarDevice d) => d.Connected).ToList();
		if (list.Count != 0 && (ActiveDevice == null || !ActiveDevice.Connected))
		{
			string lastMac = _remembered.OrderByDescending((RememberedDevice d) => d.LastConnected).First().Mac;
			ActiveDevice = list.FirstOrDefault((EarDevice d) => d.Mac == lastMac) ?? list.First();
		}
	}

	private async Task TryConnectAsync(RememberedDevice r, CancellationToken ct, int timeoutMs = 8000)
	{
		EarDevice existing = ConnectedDevices.FirstOrDefault((EarDevice d) => d.Mac == r.Mac);
		if (existing != null)
		{
			if (existing.Connected)
			{
				return;
			}
			((DispatcherObject)Application.Current).Dispatcher.Invoke<bool>((Func<bool>)(() => ConnectedDevices.Remove(existing)));
			if (ActiveDevice == existing)
			{
				ActiveDevice = null;
			}
			existing.Dispose();
		}
		EarDevice dev = new EarDevice(r.Mac, r.Name);
		dev.ApplyModel(r.BaseModel);
		if (!string.IsNullOrEmpty(r.SelectedColor) && Enumerable.Contains(dev.Profile.Colors, r.SelectedColor))
		{
			dev.SelectedColor = r.SelectedColor;
		}
		dev.ConnectionLost += OnLinkLost;
		try
		{
			await dev.ConnectAsync(ct, timeoutMs);
			((DispatcherObject)Application.Current).Dispatcher.Invoke((Action)(() =>
			{
				if (!ConnectedDevices.Any((EarDevice d) => d.Mac == r.Mac))
				{
					ConnectedDevices.Add(dev);
				}
			}));
			Touch(r.Mac);
			UpdateModel(r.Mac, dev.BaseModel);
			if (r.LatencyOn && !dev.Latency)
			{
				try
				{
					await dev.SetLatencyAsync(on: true);
					Log.Info("Latency re-applied on " + r.Mac);
				}
				catch (Exception ex)
				{
					Log.Info("Latency re-apply failed: " + ex.Message);
				}
			}
			PickActive();
			UpdateState();
			Log.Info($"Connected {r.Mac} ({dev.Name}) fw={dev.Firmware} L={dev.BatteryLeft} R={dev.BatteryRight} C={dev.BatteryCase} anc={dev.Anc} eq={dev.Listening}");
		}
		catch (Exception ex2)
		{
			Log.Info("Connect failed " + r.Mac + ": " + ex2.Message);
			dev.Dispose();
		}
		Changed?.Invoke();
	}

	private void Touch(string mac)
	{
		int num = _remembered.FindIndex((RememberedDevice d) => d.Mac == mac);
		if (num >= 0)
		{
			RememberedDevice rememberedDevice = _remembered[num];
			_remembered[num] = rememberedDevice with
			{
				LastConnected = DateTime.UtcNow
			};
			Save();
		}
	}

	private void UpdateModel(string mac, string modelId)
	{
		int num = _remembered.FindIndex((RememberedDevice d) => d.Mac == mac);
		if (num >= 0 && _remembered[num].BaseModel != modelId)
		{
			_remembered[num] = _remembered[num] with
			{
				BaseModel = modelId
			};
			Save();
		}
	}

	public async Task<List<ScannedDevice>> ScanForNothingDevicesAsync(Action<string>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		List<ScannedDevice> pairedDevices = PairedScanner.GetPairedDevices();
		progress?.Invoke($"Found {pairedDevices.Count} paired Bluetooth device(s), probing…");
		List<ScannedDevice> found = new List<ScannedDevice>();
		SemaphoreSlim gate = new SemaphoreSlim(4);
		await Task.WhenAll(((IEnumerable<ScannedDevice>)pairedDevices).Select((Func<ScannedDevice, Task>)(async (ScannedDevice p) =>
		{
			await gate.WaitAsync(ct);
			try
			{
				if (DeviceCatalog.Resolve(p.Name) != DeviceCatalog.Generic || await NothingProbe.IsNothingDeviceAsync(p.Mac))
				{
					lock (found)
					{
						found.Add(p);
						return;
					}
				}
			}
			finally
			{
				gate.Release();
			}
		})).ToArray());
		progress?.Invoke($"Found {found.Count} Nothing/CMF device(s)");
		return found;
	}

	public async Task<EarDevice?> AddAndConnectAsync(ScannedDevice scanned, CancellationToken ct = default(CancellationToken))
	{
		StartWatchdog();
		Remember(scanned.Mac, scanned.Name);
		EarDevice dev = new EarDevice(scanned.Mac, scanned.Name);
		dev.ConnectionLost += OnLinkLost;
		try
		{
			await dev.ConnectAsync(ct);
			((DispatcherObject)Application.Current).Dispatcher.Invoke((Action)(() =>
			{
				ConnectedDevices.Add(dev);
			}));
			ActiveDevice = dev;
			Touch(dev.Mac);
			State = $"Connected ({ConnectedDevices.Count})";
			Changed?.Invoke();
			return dev;
		}
		catch (Exception ex)
		{
			dev.Dispose();
			State = "Connect failed: " + ex.Message;
			return null;
		}
	}

	public void SetActive(string mac)
	{
		EarDevice earDevice = ConnectedDevices.FirstOrDefault((EarDevice d) => d.Mac == BluetoothEndPoint.Normalize(mac));
		if (earDevice != null)
		{
			ActiveDevice = earDevice;
			Touch(earDevice.Mac);
			Changed?.Invoke();
		}
	}

	public async Task RefreshActiveAsync()
	{
		EarDevice a = ActiveDevice;
		if (a == null)
		{
			return;
		}
		if (!a.Connected)
		{
			RememberedDevice rememberedDevice = _remembered.FirstOrDefault((RememberedDevice d) => d.Mac == a.Mac);
			if (rememberedDevice != null)
			{
				await TryConnectAsync(rememberedDevice, CancellationToken.None, 6000);
			}
			return;
		}
		try
		{
			await a.RefreshAllAsync();
		}
		catch (Exception ex)
		{
			Log.Info("Refresh failed: " + ex.Message);
		}
	}

	private bool SetField<T>(ref T field, T value, [CallerMemberName] string? prop = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
		{
			return false;
		}
		field = value;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
		return true;
	}

	public void Dispose()
	{
		_disposed = true;
		try
		{
			_watchdog?.Dispose();
		}
		catch
		{
		}
		foreach (EarDevice connectedDevice in ConnectedDevices)
		{
			connectedDevice.Dispose();
		}
	}
}
