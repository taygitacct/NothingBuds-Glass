using System;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Threading;
using NothingBuds.Bluetooth;
using NothingBuds.Services;

namespace NothingBuds;

public partial class App : System.Windows.Application
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static DispatcherUnhandledExceptionEventHandler _003C_003E9__5_0;

		public static UnhandledExceptionEventHandler _003C_003E9__5_1;

		public static EventHandler<UnobservedTaskExceptionEventArgs> _003C_003E9__5_2;

		internal void _003COnStartup_003Eb__5_0(object _, DispatcherUnhandledExceptionEventArgs ev)
		{
			Log.Info("UI crash: " + ev.Exception);
			ev.Handled = true;
		}

		internal void _003COnStartup_003Eb__5_1(object _, UnhandledExceptionEventArgs ev)
		{
			Log.Info("Fatal: " + ev.ExceptionObject);
		}

		internal void _003COnStartup_003Eb__5_2(object? _, UnobservedTaskExceptionEventArgs ev)
		{
			Log.Info("Task crash: " + ev.Exception);
			ev.SetObserved();
		}
	}

	private NotifyIcon? _tray;

	private MainWindow? _main;

	public DeviceManager Devices { get; } = new DeviceManager();

	protected override async void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		Log.Info("OnStartup");
		App app = this;
		DispatcherUnhandledExceptionEventHandler val = _003C_003Ec._003C_003E9__5_0;
		if (val == null)
		{
			DispatcherUnhandledExceptionEventHandler val2 = (object _, DispatcherUnhandledExceptionEventArgs ev) =>
			{
				Log.Info("UI crash: " + ev.Exception);
				ev.Handled = true;
			};
			_003C_003Ec._003C_003E9__5_0 = val2;
			val = val2;
		}
		app.DispatcherUnhandledException += val;
		AppDomain.CurrentDomain.UnhandledException += (object _, UnhandledExceptionEventArgs ev) =>
		{
			Log.Info("Fatal: " + ev.ExceptionObject);
		};
		TaskScheduler.UnobservedTaskException += (object? _, UnobservedTaskExceptionEventArgs ev) =>
		{
			Log.Info("Task crash: " + ev.Exception);
			ev.SetObserved();
		};
		ShutdownMode = ShutdownMode.OnExplicitShutdown;
		_main = new MainWindow(Devices);
		_main.Hide();
		SetupTray();
		bool minimized = Enumerable.Contains(e.Args, "--minimized");
		if (!minimized)
		{
			ShowCentered();
		}
		Task.Run(async () =>
		{
			await Devices.AutoConnectAsync();
			((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
			{
				UpdateTrayText();
				if (Devices.ConnectedDevices.Count == 0 && !minimized)
				{
					ShowCentered();
				}
			}));
		});
		Devices.Changed += () =>
		{
			((DispatcherObject)this).Dispatcher.Invoke((Action)UpdateTrayText);
		};
		await Task.CompletedTask;
	}

	private void SetupTray()
	{
		_tray = new NotifyIcon
		{
			Icon = MakeTrayIcon(),
			Text = "NothingBuds",
			Visible = true
		};
		_tray.Click += (object? _, EventArgs ev) =>
		{
			if (ev is MouseEventArgs { Button: MouseButtons.Left })
			{
				((DispatcherObject)this).Dispatcher.Invoke((Action)ShowCentered);
			}
		};
		_tray.DoubleClick += (object? _, EventArgs _) =>
		{
			((DispatcherObject)this).Dispatcher.Invoke((Action)ShowCentered);
		};
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		contextMenuStrip.Items.Add("Open", null, (object? _, EventArgs _) =>
		{
			((DispatcherObject)this).Dispatcher.Invoke((Action)ShowCentered);
		});
		contextMenuStrip.Items.Add("Refresh", null, async (object? _, EventArgs _) =>
		{
			await Devices.RefreshActiveAsync();
		});
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		contextMenuStrip.Items.Add("Quit", null, (object? _, EventArgs _) =>
		{
			((DispatcherObject)this).Dispatcher.Invoke((Action)Quit);
		});
		_tray.ContextMenuStrip = contextMenuStrip;
	}

	private void UpdateTrayText()
	{
		if (_tray != null)
		{
			EarDevice activeDevice = Devices.ActiveDevice;
			_tray.Text = ((activeDevice != null && activeDevice.Connected) ? $"NothingBuds - {activeDevice.Name} (L:{activeDevice.BatteryLeft?.ToString() ?? "-"}% R:{activeDevice.BatteryRight?.ToString() ?? "-"}%)" : "NothingBuds - disconnected");
			if (_tray.Text.Length >= 64)
			{
				_tray.Text = _tray.Text.Substring(0, 63);
			}
		}
	}

	public void ShowCentered()
	{
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		if (_main == null)
		{
			return;
		}
		if (!_main.IsVisible)
		{
			_main.Show();
		}
		_main.WindowState = WindowState.Normal;
		_main.ShowInTaskbar = true;
		_main.Activate();
		Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
		PresentationSource presentationSource = PresentationSource.FromVisual(_main);
		double? num;
		Matrix transformToDevice;
		if (presentationSource == null)
		{
			num = null;
		}
		else
		{
			CompositionTarget compositionTarget = presentationSource.CompositionTarget;
			if (compositionTarget == null)
			{
				num = null;
			}
			else
			{
				transformToDevice = compositionTarget.TransformToDevice;
				num = transformToDevice.M11;
			}
		}
		double num2 = num ?? 1.0;
		double? num3;
		if (presentationSource == null)
		{
			num3 = null;
		}
		else
		{
			CompositionTarget compositionTarget2 = presentationSource.CompositionTarget;
			if (compositionTarget2 == null)
			{
				num3 = null;
			}
			else
			{
				transformToDevice = compositionTarget2.TransformToDevice;
				num3 = transformToDevice.M22;
			}
		}
		double num4 = num3 ?? 1.0;
		_main.Left = (double)workingArea.Left / num2 + ((double)workingArea.Width / num2 - _main.Width) / 2.0;
		_main.Top = (double)workingArea.Top / num4 + ((double)workingArea.Height / num4 - _main.Height) / 2.0;
		_main.Topmost = true;
		_main.Topmost = false;
		_main.Focus();
	}

	public void HideToTray()
	{
		_main?.Hide();
	}

	private static Icon MakeTrayIcon()
	{
		Bitmap bitmap = new Bitmap(32, 32);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.Clear(System.Drawing.Color.Transparent);
			using SolidBrush brush = new SolidBrush(System.Drawing.Color.FromArgb(6, 8, 10));
			graphics.FillRectangle(brush, 0, 0, 32, 32);
			using SolidBrush brush2 = new SolidBrush(System.Drawing.Color.FromArgb(240, 242, 242));
			using Font font = new Font(System.Drawing.FontFamily.GenericSansSerif, 17f, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
			StringFormat format = new StringFormat
			{
				Alignment = StringAlignment.Center,
				LineAlignment = StringAlignment.Center
			};
			graphics.DrawString("N", font, brush2, new RectangleF(0f, 1f, 32f, 30f), format);
			using SolidBrush brush3 = new SolidBrush(System.Drawing.Color.FromArgb(215, 25, 33));
			graphics.FillEllipse(brush3, 23, 3, 6, 6);
		}
		return Icon.FromHandle(bitmap.GetHicon());
	}

	private void Quit()
	{
		if (_tray != null)
		{
			_tray.Visible = false;
		}
		Devices.Dispose();
		_tray?.Dispose();
		Shutdown();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		if (_tray != null)
		{
			_tray.Visible = false;
		}
		Devices.Dispose();
		base.OnExit(e);
	}
}
