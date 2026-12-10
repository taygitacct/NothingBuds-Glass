using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using NothingBuds.Services;

namespace NothingBuds.Bluetooth;

public sealed class EarDevice : INotifyPropertyChanged, IDisposable
{
	private readonly RfcommClient _rf = new RfcommClient();

	private readonly SynchronizationContext? _ctx = SynchronizationContext.Current;

	private bool _connected;

	private int? _batteryLeft;

	private int? _batteryRight;

	private int? _batteryCase;

	private bool _chargingLeft;

	private bool _chargingRight;

	private bool _chargingCase;

	private string _firmware = "";

	private AncMode _anc = AncMode.High;

	private EqStyle _eqStyle = EqStyle.Listening;

	private ListeningPreset _listening;

	private int _legacyEq;

	private static readonly EqOption[] ListeningOptions = new EqOption[7]
	{
		new EqOption(0, "Dirac OPTEO"),
		new EqOption(1, "Rock"),
		new EqOption(4, "Vocals"),
		new EqOption(3, "Pop"),
		new EqOption(2, "Electronic"),
		new EqOption(5, "Classical"),
		new EqOption(6, "Custom")
	};

	private static readonly EqOption[] LegacyOptions = new EqOption[5]
	{
		new EqOption(0, "Balanced"),
		new EqOption(1, "Voice"),
		new EqOption(2, "Treble"),
		new EqOption(3, "Bass"),
		new EqOption(5, "Custom")
	};

	private int _cbass;

	private int _cmid;

	private int _ctreble;

	private bool _bassEnabled;

	private int _bassLevel = 3;

	private bool _inEar = true;

	private bool _latency;

	private bool _personalAnc;

	private string _status = "Disconnected";

	private string _gestureSummary = "";

	private string _color = "";

	private EqStyle? _eqConfirmed;

	private bool _ringL;

	private bool _ringR;

	public string Mac { get; }

	public string Name { get; set; }

	public DeviceProfile Profile { get; private set; }

	public string BaseModel => Profile.ModelId;

	public bool Connected
	{
		get
		{
			return _connected;
		}
		private set
		{
			Set(ref _connected, value, "Connected");
		}
	}

	public int? BatteryLeft
	{
		get
		{
			return _batteryLeft;
		}
		private set
		{
			Set(ref _batteryLeft, value, "BatteryLeft");
		}
	}

	public int? BatteryRight
	{
		get
		{
			return _batteryRight;
		}
		private set
		{
			Set(ref _batteryRight, value, "BatteryRight");
		}
	}

	public int? BatteryCase
	{
		get
		{
			return _batteryCase;
		}
		private set
		{
			Set(ref _batteryCase, value, "BatteryCase");
		}
	}

	public bool ChargingLeft
	{
		get
		{
			return _chargingLeft;
		}
		private set
		{
			Set(ref _chargingLeft, value, "ChargingLeft");
		}
	}

	public bool ChargingRight
	{
		get
		{
			return _chargingRight;
		}
		private set
		{
			Set(ref _chargingRight, value, "ChargingRight");
		}
	}

	public bool ChargingCase
	{
		get
		{
			return _chargingCase;
		}
		private set
		{
			Set(ref _chargingCase, value, "ChargingCase");
		}
	}

	public string Firmware
	{
		get
		{
			return _firmware;
		}
		private set
		{
			Set(ref _firmware, value, "Firmware");
		}
	}

	public AncMode Anc
	{
		get
		{
			return _anc;
		}
		private set
		{
			if (Set(ref _anc, value, "Anc"))
			{
				OnPropertyChanged("AncLabel");
			}
		}
	}

	public string AncLabel => _anc.ToString();

	public EqStyle ActiveEq
	{
		get
		{
			return _eqStyle;
		}
		private set
		{
			if (Set(ref _eqStyle, value, "ActiveEq"))
			{
				OnPropertyChanged("EqOptions");
				OnPropertyChanged("EqValue");
			}
		}
	}

	public ListeningPreset Listening
	{
		get
		{
			return _listening;
		}
		private set
		{
			if (Set(ref _listening, value, "Listening"))
			{
				OnPropertyChanged("ListeningLabel");
				OnPropertyChanged("EqValue");
			}
		}
	}

	public string ListeningLabel => ListeningLabels.Label(_listening);

	public int LegacyEq
	{
		get
		{
			return _legacyEq;
		}
		private set
		{
			if (Set(ref _legacyEq, value, "LegacyEq"))
			{
				OnPropertyChanged("EqValue");
			}
		}
	}

	public IReadOnlyList<EqOption> EqOptions
	{
		get
		{
			if (!CustomSupported)
			{
				return (ActiveEq == EqStyle.Listening) ? ListeningOptions.Where((EqOption o) => o.Value != 6).ToList() : LegacyOptions.Where((EqOption o) => o.Value != 5).ToList();
			}
			return (ActiveEq == EqStyle.Listening) ? ListeningOptions : LegacyOptions;
		}
	}

	public int EqValue
	{
		get
		{
			if (ActiveEq != EqStyle.Listening)
			{
				return LegacyEq;
			}
			return (int)Listening;
		}
	}

	public int CustomValue
	{
		get
		{
			if (ActiveEq != EqStyle.Listening)
			{
				return 5;
			}
			return 6;
		}
	}

	public bool IsCustomMode => EqValue == CustomValue;

	public bool CustomSupported => BaseModel != "B181";

	public int CustomBass
	{
		get
		{
			return _cbass;
		}
		private set
		{
			Set(ref _cbass, value, "CustomBass");
		}
	}

	public int CustomMid
	{
		get
		{
			return _cmid;
		}
		private set
		{
			Set(ref _cmid, value, "CustomMid");
		}
	}

	public int CustomTreble
	{
		get
		{
			return _ctreble;
		}
		private set
		{
			Set(ref _ctreble, value, "CustomTreble");
		}
	}

	public bool BassEnabled
	{
		get
		{
			return _bassEnabled;
		}
		private set
		{
			Set(ref _bassEnabled, value, "BassEnabled");
		}
	}

	public int BassLevel
	{
		get
		{
			return _bassLevel;
		}
		private set
		{
			Set(ref _bassLevel, value, "BassLevel");
		}
	}

	public bool InEar
	{
		get
		{
			return _inEar;
		}
		private set
		{
			Set(ref _inEar, value, "InEar");
		}
	}

	public bool Latency
	{
		get
		{
			return _latency;
		}
		private set
		{
			Set(ref _latency, value, "Latency");
		}
	}

	public bool PersonalAnc
	{
		get
		{
			return _personalAnc;
		}
		private set
		{
			Set(ref _personalAnc, value, "PersonalAnc");
		}
	}

	public string Status
	{
		get
		{
			return _status;
		}
		private set
		{
			Set(ref _status, value, "Status");
		}
	}

	public string GestureSummary
	{
		get
		{
			return _gestureSummary;
		}
		private set
		{
			Set(ref _gestureSummary, value, "GestureSummary");
		}
	}

	public string SelectedColor
	{
		get
		{
			return _color;
		}
		set
		{
			if (Set(ref _color, value, "SelectedColor"))
			{
				OnPropertyChanged("ImageLeft");
				OnPropertyChanged("ImageRight");
				OnPropertyChanged("ImageSingle");
			}
		}
	}

	public bool HasImages => Profile.ImagePrefix != null;

	public string? ImageLeft => Img("left");

	public string? ImageRight => Img("right");

	public string? ImageSingle
	{
		get
		{
			if (!Profile.SingleImage)
			{
				return null;
			}
			return Img(null);
		}
	}

	public bool RingingLeft
	{
		get
		{
			return _ringL;
		}
		private set
		{
			Set(ref _ringL, value, "RingingLeft");
		}
	}

	public bool RingingRight
	{
		get
		{
			return _ringR;
		}
		private set
		{
			Set(ref _ringR, value, "RingingRight");
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	public event Action<EarDevice>? ConnectionLost;

	private string? Img(string? side)
	{
		DeviceProfile profile = Profile;
		if (profile.ImagePrefix == null)
		{
			return null;
		}
		string text = profile.ImageToken(SelectedColor);
		string text2;
		if (profile.Colors.Length != 0)
		{
			text2 = ((side == null) ? (profile.ImagePrefix + "_" + text + ".png") : $"{profile.ImagePrefix}_{text}_{side}.png");
		}
		else
		{
			text2 = ((side == null) ? (profile.ImagePrefix + ".png") : (profile.ImagePrefix + "_" + side + ".png"));
		}
		return "Assets/Buds/" + text2;
	}

	public EarDevice(string mac, string name)
	{
		Mac = BluetoothEndPoint.Normalize(mac);
		Name = name;
		Profile = DeviceCatalog.Resolve(name);
		_eqStyle = ((Profile.Eq != EqHint.Legacy) ? EqStyle.Listening : EqStyle.Legacy);
		_color = ((Profile.Colors.Length != 0) ? Profile.Colors[0] : "");
		_rf.FrameReceived += OnFrame;
		_rf.Disconnected += () =>
		{
			bool connected = Connected;
			Connected = false;
			Status = "Reconnecting…";
			if (connected)
			{
				Log.Info("Link lost " + Mac);
				ConnectionLost?.Invoke(this);
			}
		};
	}

	public bool RefreshProfile(string friendlyName)
	{
		DeviceProfile p = DeviceCatalog.Resolve(friendlyName);
		return ApplyProfile(p);
	}

	public bool ApplyModel(string modelId)
	{
		if (string.IsNullOrEmpty(modelId))
		{
			return false;
		}
		return ApplyProfile(DeviceCatalog.ByModel(modelId));
	}

	private bool ApplyProfile(DeviceProfile p)
	{
		if (p.ModelId == Profile.ModelId)
		{
			return false;
		}
		Profile = p;
		ActiveEq = ((p.Eq != EqHint.Legacy) ? EqStyle.Listening : EqStyle.Legacy);
		SelectedColor = ((p.Colors.Length != 0) ? p.Colors[0] : "");
		OnPropertyChanged("HasImages");
		OnPropertyChanged("Profile");
		OnPropertyChanged("BaseModel");
		return true;
	}

	private void SetUi(Action a)
	{
		try
		{
			Application current = Application.Current;
			Dispatcher val = ((current != null) ? ((DispatcherObject)current).Dispatcher : null);
			if (val != null && !val.CheckAccess())
			{
				val.BeginInvoke((Delegate)a, Array.Empty<object>());
				return;
			}
		}
		catch
		{
		}
		if (_ctx != null && SynchronizationContext.Current != _ctx)
		{
			try
			{
				_ctx.Post((object? _) =>
				{
					a();
				}, null);
				return;
			}
			catch
			{
			}
		}
		a();
	}

	private bool Set<T>(ref T field, T value, [CallerMemberName] string? prop = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
		{
			return false;
		}
		field = value;
		OnPropertyChanged(prop);
		return true;
	}

	private void OnPropertyChanged(string? prop)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
	}

	private int _rfcommChannel = 15;

	public async Task ConnectAsync(CancellationToken ct = default(CancellationToken), int timeoutMs = 8000)
	{
		Status = "Connecting…";
		_eqConfirmed = null;
		await Task.Run(() =>
		{
			try
			{
				_rf.Connect(Mac, _rfcommChannel, Math.Min(timeoutMs, 3500));
				return;
			}
			catch (Exception ex)
			{
				Log.Info($"Channel {_rfcommChannel} failed on {Mac}: {ex.Message}; scanning 1..30");
			}
			for (int ch = 1; ch <= 30; ch++)
			{
				ct.ThrowIfCancellationRequested();
				if (ch == _rfcommChannel) continue;
				using RfcommClient probe = new RfcommClient();
				using ManualResetEventSlim gotFrame = new ManualResetEventSlim(false);
				probe.FrameReceived += (ushort cmd, byte[] _) =>
				{
					if (cmd == 16391 || cmd == 57345) gotFrame.Set();
				};
				try
				{
					probe.Connect(Mac, ch, 1200);
					Log.Info($"RFCOMM channel {ch} open on {Mac}, probing...");
					probe.Send(49159);
					if (gotFrame.Wait(1000, ct))
					{
						probe.Disconnect();
						_rf.Connect(Mac, ch, timeoutMs);
						_rfcommChannel = ch;
						Log.Info($"Connected {Mac} on Nothing RFCOMM channel {ch}");
						return;
					}
				}
				catch
				{
				}
			}
			throw new TimeoutException($"No Nothing RFCOMM channel responded on {Mac}");
		}, ct);
		Connected = true;
		Status = "Connected";
		await DetectEqStyleAsync(ct);
		await RefreshAllAsync(ct);
	}

	private async Task DetectEqStyleAsync(CancellationToken ct)
	{
		EqStyle first = ((Profile.Eq != EqHint.Legacy) ? EqStyle.Listening : EqStyle.Legacy);
		EqStyle second = ((first == EqStyle.Legacy) ? EqStyle.Listening : EqStyle.Legacy);
		Fire((ushort)((first == EqStyle.Legacy) ? 49183 : 49232));
		try
		{
			await Task.Delay(600, ct);
		}
		catch (TaskCanceledException)
		{
			return;
		}
		if (!_eqConfirmed.HasValue && Connected)
		{
			Fire((ushort)((second == EqStyle.Legacy) ? 49183 : 49232));
			try
			{
				await Task.Delay(500, ct);
			}
			catch (TaskCanceledException)
			{
				return;
			}
			if (!_eqConfirmed.HasValue && Connected)
			{
				ActiveEq = first;
				_eqConfirmed = first;
			}
		}
	}

	public void Disconnect()
	{
		_rf.FrameReceived -= OnFrame;
		_rf.Disconnect();
		Connected = false;
		Status = "Disconnected";
	}

	private bool Fire(ushort command, byte[]? payload = null)
	{
		try
		{
			if (payload == null)
			{
				_rf.Send(command);
			}
			else
			{
				_rf.Send(command, payload);
			}
			return true;
		}
		catch (Exception ex)
		{
			if (Connected)
			{
				Connected = false;
				Status = "Reconnecting…";
				Log.Info($"Send failed {Mac}: {ex.GetType().Name}; will retry");
				ConnectionLost?.Invoke(this);
			}
			return false;
		}
	}

	public async Task RefreshAllAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!Connected)
		{
			return;
		}
		Status = "Syncing…";
		ushort item = (ushort)((ActiveEq == EqStyle.Legacy) ? 49183 : 49232);
		List<(ushort, Func<bool>)> list = new List<(ushort, Func<bool>)>
		{
			(49159, () => true),
			(item, () => true),
			(49218, () => true),
			(49166, () => Profile.HasInEar),
			(49217, () => true),
			(49176, () => true),
			(49182, () => Profile.HasAnc),
			(49228, () => true),
			(49230, () => Profile.HasBass),
			(49184, () => Profile.HasPersonalAnc)
		};
		foreach (var (command, func) in list)
		{
			if (!Connected)
			{
				return;
			}
			if (func())
			{
				Fire(command);
			}
			try
			{
				await Task.Delay(110, ct);
			}
			catch (TaskCanceledException)
			{
				return;
			}
		}
		if (Connected && IsCustomMode && CustomSupported)
		{
			Fire(49220);
		}
		try
		{
			await Task.Delay(300, ct);
		}
		catch (TaskCanceledException)
		{
		}
		if (Connected)
		{
			Status = "Connected";
		}
	}

	private void OnFrame(ushort cmd, byte[] p)
	{
		SetUi(() =>
		{
			ushort num = cmd;
			if ((uint)num <= 16452u)
			{
				switch (num)
				{
				default:
					return;
				case 16391:
					break;
				case 16450:
					Firmware = Encoding.ASCII.GetString(p).Trim('\0');
					return;
				case 16415:
					if (!_eqConfirmed.HasValue || _eqConfirmed == EqStyle.Legacy)
					{
						ActiveEq = EqStyle.Legacy;
						_eqConfirmed = EqStyle.Legacy;
						if (p.Length >= 1)
						{
							LegacyEq = p[0];
						}
					}
					return;
				case 16414:
					goto IL_01cc;
				case 16449:
					if (p.Length >= 1)
					{
						Latency = p[0] == 1;
					}
					return;
				case 16398:
					if (p.Length >= 3)
					{
						InEar = p[2] != 0;
					}
					return;
				case 16416:
					if (p.Length >= 1)
					{
						PersonalAnc = p[0] != 0;
					}
					return;
				case 16408:
					GestureSummary = DescribeGestures(p);
					return;
				case 16452:
				{
					float[] array = EqFloat.ParseCurve(p);
					CustomBass = (int)Math.Round(array[0]);
					CustomMid = (int)Math.Round(array[1]);
					CustomTreble = (int)Math.Round(array[2]);
					return;
				}
				}
			}
			else
			{
				if ((uint)num <= 28674u)
				{
					switch (num)
					{
					default:
						_ = 28674;
						break;
					case 16464:
						if (!_eqConfirmed.HasValue || _eqConfirmed == EqStyle.Listening)
						{
							ActiveEq = EqStyle.Listening;
							_eqConfirmed = EqStyle.Listening;
							if (p.Length >= 1)
							{
								Listening = (ListeningPreset)p[0];
							}
						}
						break;
					case 16462:
						if (p.Length >= 2)
						{
							BassEnabled = p[0] != 0;
							BassLevel = Math.Clamp(p[1] / 2, 1, 5);
						}
						break;
					case 16460:
					case 16461:
					case 16463:
						break;
					}
					return;
				}
				if (num != 57345)
				{
					if (num != 57347)
					{
						_ = 57357;
						return;
					}
					goto IL_01cc;
				}
			}
			ParseBattery(p);
			return;
			IL_01cc:
			if (p.Length >= 2)
			{
				Anc = AncWire.FromWire(p[1]);
			}
			else if (p.Length >= 1)
			{
				Anc = AncWire.FromWire(p[0]);
			}
		});
	}

	private void ParseBattery(byte[] p)
	{
		if (p.Length < 1)
		{
			return;
		}
		int num = p[0];
		int? batteryLeft = null;
		int? batteryRight = null;
		int? batteryCase = null;
		bool chargingLeft = false;
		bool chargingRight = false;
		bool chargingCase = false;
		for (int i = 0; i < num; i++)
		{
			int num2 = 1 + i * 2;
			if (num2 + 1 >= p.Length)
			{
				break;
			}
			byte b = p[num2];
			byte b2 = p[num2 + 1];
			int value = b2 & 0x7F;
			bool flag = (b2 & 0x80) != 0;
			switch (b)
			{
			case 2:
				batteryLeft = value;
				chargingLeft = flag;
				break;
			case 3:
				batteryRight = value;
				chargingRight = flag;
				break;
			case 4:
				batteryCase = value;
				chargingCase = flag;
				break;
			}
		}
		if (batteryLeft.HasValue)
		{
			BatteryLeft = batteryLeft;
			ChargingLeft = chargingLeft;
		}
		if (batteryRight.HasValue)
		{
			BatteryRight = batteryRight;
			ChargingRight = chargingRight;
		}
		if (batteryCase.HasValue)
		{
			BatteryCase = batteryCase;
			ChargingCase = chargingCase;
		}
	}

	private static string DescribeGestures(byte[] p)
	{
		if (p.Length < 1)
		{
			return "";
		}
		return $"{p[0]} mappings";
	}

	public Task SetAncAsync(AncMode mode)
	{
		if (!Profile.HasAnc)
		{
			return Task.CompletedTask;
		}
		Anc = mode;
		OnPropertyChanged("AncLabel");
		Fire(61455, new byte[3]
		{
			1,
			AncWire.ToWire(mode),
			0
		});
		return Task.Delay(150);
	}

	public Task SetEqAsync(int value)
	{
		if (ActiveEq == EqStyle.Listening)
		{
			Listening = (ListeningPreset)value;
			OnPropertyChanged("ListeningLabel");
			Fire(61469, new byte[2]
			{
				(byte)value,
				0
			});
		}
		else
		{
			LegacyEq = value;
			Fire(61456, new byte[2]
			{
				(byte)value,
				0
			});
		}
		return Task.Delay(150);
	}

	public Task SetListeningAsync(ListeningPreset preset)
	{
		return SetEqAsync((int)preset);
	}

	public Task SetCustomEqAsync(int bass, int mid, int treble)
	{
		if (!CustomSupported)
		{
			return Task.CompletedTask;
		}
		bass = Math.Clamp(bass, -6, 6);
		mid = Math.Clamp(mid, -6, 6);
		treble = Math.Clamp(treble, -6, 6);
		CustomBass = bass;
		CustomMid = mid;
		CustomTreble = treble;
		Fire(61505, EqFloat.BuildCurve(bass, mid, treble));
		return Task.Delay(150);
	}

	public Task FireGetCustomEq()
	{
		if (CustomSupported)
		{
			Fire(49220);
		}
		return Task.CompletedTask;
	}

	public Task SetBassAsync(bool enabled, int level)
	{
		BassEnabled = enabled;
		BassLevel = Math.Clamp(level, 1, 5);
		Fire(61521, new byte[2]
		{
			enabled ? ((byte)1) : ((byte)0),
			(byte)(BassLevel * 2)
		});
		return Task.Delay(150);
	}

	public Task SetLatencyAsync(bool on)
	{
		Latency = on;
		Fire(61504, (!on) ? new byte[2] { 2, 0 } : new byte[2] { 1, 0 });
		return Task.Delay(150);
	}

	public Task SetInEarAsync(bool on)
	{
		InEar = on;
		Fire(61444, new byte[3]
		{
			1,
			1,
			on ? ((byte)1) : ((byte)0)
		});
		return Task.Delay(150);
	}

	public Task SetPersonalAncAsync(bool on)
	{
		PersonalAnc = on;
		Fire(61457, new byte[1] { on ? ((byte)1) : ((byte)0) });
		return Task.Delay(150);
	}

	public Task RingAsync(bool left, bool on)
	{
		if (left)
		{
			RingingLeft = on;
		}
		else
		{
			RingingRight = on;
		}
		Fire(61442, new byte[2]
		{
			(byte)(left ? 2u : 3u),
			on ? ((byte)1) : ((byte)0)
		});
		return Task.Delay(150);
	}

	public Task RingStopAsync()
	{
		Fire(61442, new byte[2] { 2, 0 });
		Fire(61442, new byte[2] { 3, 0 });
		return Task.Delay(150);
	}

	public Task LaunchEarFitTestAsync()
	{
		if (!Profile.HasEarFit)
		{
			return Task.CompletedTask;
		}
		Fire(61460, new byte[1] { 1 });
		return Task.Delay(150);
	}

	public void Dispose()
	{
		_rf.Dispose();
	}
}