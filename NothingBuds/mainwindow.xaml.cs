using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using NothingBuds.Bluetooth;
using NothingBuds.Services;

namespace NothingBuds;

public partial class MainWindow : Window, IComponentConnector
{
	private readonly DeviceManager _devices;

	private EarDevice? _bound;

	private bool _syncing;

	private List<ScannedDevice> _lastScan = new List<ScannedDevice>();

	private string _dotsFor = "";

	private string _eqGridKey = "";

	private RadioButton? _eqHead;

	private int _eqB;

	private int _eqM;

	private int _eqT;

	private const double EqKnob = 11.0;

	private const double EqR = 8.5;

	private readonly Dictionary<string, List<Ellipse>> _eqDots = new Dictionary<string, List<Ellipse>>();

	private CancellationTokenSource? _eqCts;

	private bool _comboEsc;

	private object? _devOpenItem;

	private const double BassR = 17.0;

	private readonly List<Ellipse> _bassDots = new List<Ellipse>();

	private bool _bassDrag;

	private CancellationTokenSource? _bassCts;

	private DateTime _lastFgRefresh = DateTime.MinValue;

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size);

	[StructLayout(LayoutKind.Sequential)]
	private struct MARGINS
	{
		public int cxLeftWidth;
		public int cxRightWidth;
		public int cyTopHeight;
		public int cyBottomHeight;
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref MARGINS pMarInset);

	public MainWindow(DeviceManager devices)
	{
		_devices = devices;
		InitializeComponent();
		ApplyWindowsAccent();
		SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
		SourceInitialized += (object? _, EventArgs _) =>
		{
			try
			{
				nint hwnd = new WindowInteropHelper(this).Handle;
				if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is HwndTarget target)
				{
					target.BackgroundColor = Colors.Transparent;
				}
				int darkMode = 1;
				DwmSetWindowAttribute(hwnd, 20, ref darkMode, 4);
				// 3 = Acrylic (frosted transparent), 2 = Mica (subtle wallpaper tint)
				int backdrop = 3;
				DwmSetWindowAttribute(hwnd, 38, ref backdrop, 4);
				MARGINS margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
				DwmExtendFrameIntoClientArea(hwnd, ref margins);
			}
			catch
			{
			}
		};
		try
		{
			AutoStartCheck.IsChecked = AutoStart.IsEnabled();
		}
		catch
		{
		}
		_devices.Changed += RefreshAll;
		_devices.ConnectedDevices.CollectionChanged += (object? _, NotifyCollectionChangedEventArgs _) =>
		{
			((DispatcherObject)this).Dispatcher.Invoke((Action)RefreshAll);
		};
		Closing += (object? _, CancelEventArgs e) =>
		{
			e.Cancel = true;
			ShowInTaskbar = false;
			Hide();
		};
		Activated += (object? _, EventArgs _) =>
		{
			ShowInTaskbar = true;
			RefreshIfStale();
		};
		StateChanged += (object? _, EventArgs _) =>
		{
			if (WindowState == WindowState.Minimized)
			{
				WindowState = WindowState.Normal;
				ShowInTaskbar = false;
				Hide();
			}
		};
		ScanResults.MouseDoubleClick += ScanResults_DoubleClick;
		RefreshAll();
	}

	private void RefreshAll()
	{
		if (!((DispatcherObject)this).Dispatcher.CheckAccess())
		{
			((DispatcherObject)this).Dispatcher.Invoke((Action)RefreshAll);
			return;
		}
		List<EarDevice> list = _devices.ConnectedDevices.ToList();
		DeviceSwitcherPanel.Visibility = ((list.Count < 2) ? Visibility.Collapsed : Visibility.Visible);
		_syncing = true;
		try
		{
			DeviceCombo.ItemsSource = null;
			DeviceCombo.ItemsSource = list;
			DeviceCombo.SelectedItem = _devices.ActiveDevice;
		}
		finally
		{
			_syncing = false;
		}
		RememberedList.ItemsSource = null;
		RememberedList.ItemsSource = _devices.Remembered.Select((RememberedDevice r) => r.Name + "  (" + r.Mac + ")").ToList();
		EarDevice activeDevice = _devices.ActiveDevice;
		if (_bound != activeDevice)
		{
			if (_bound != null)
			{
				_bound.PropertyChanged -= Active_Changed;
			}
			_bound = activeDevice;
			if (_bound != null)
			{
				_bound.PropertyChanged += Active_Changed;
			}
		}
		UpdateFromDevice();
	}

	private void Active_Changed(object? sender, PropertyChangedEventArgs e)
	{
		((DispatcherObject)this).Dispatcher.Invoke((Action)UpdateFromDevice);
	}

	private void UpdateFromDevice()
	{
		EarDevice activeDevice = _devices.ActiveDevice;
		_syncing = true;
		try
		{
			bool flag = activeDevice?.Connected ?? false;
			DeviceControls.IsEnabled = flag;
			if (activeDevice == null)
			{
				DeviceNameText.Text = "My devices";
				StatusText.Text = _devices.State;
				FirmwareText.Text = "Firmware: —";
				Run battLRun = BattLRun;
				string text = (BattRRun.Text = "—");
				battLRun.Text = text;
				ProgressBar battBarL = BattBarL;
				double value = (BattBarR.Value = 0.0);
				battBarL.Value = value;
				BattCaseText.Text = "";
				AncSub.Text = "—";
				BassSub.Text = "—";
				return;
			}
			DeviceProfile profile = activeDevice.Profile;
			DeviceNameText.Text = profile.MarketingName;
			StatusText.Text = (flag ? ("Connected  ·  " + activeDevice.Mac) : "Disconnected — retrying…");
			FirmwareText.Text = (string.IsNullOrEmpty(activeDevice.Firmware) ? "Firmware: —" : ("Firmware: " + activeDevice.Firmware));
			BattLRun.Text = Batt(activeDevice.BatteryLeft, activeDevice.ChargingLeft);
			BattRRun.Text = Batt(activeDevice.BatteryRight, activeDevice.ChargingRight);
			BattBarL.Value = activeDevice.BatteryLeft.GetValueOrDefault();
			BattBarR.Value = activeDevice.BatteryRight.GetValueOrDefault();
			BattCaseText.Text = (activeDevice.BatteryCase.HasValue ? $"Case {activeDevice.BatteryCase}%{(activeDevice.ChargingCase ? " ⚡" : "")}" : "");
			NoiseCard.Visibility = ((!profile.HasAnc) ? Visibility.Collapsed : Visibility.Visible);
			BassCard.Visibility = ((!profile.HasBass) ? Visibility.Collapsed : Visibility.Visible);
			InEarCheck.Visibility = ((!profile.HasInEar) ? Visibility.Collapsed : Visibility.Visible);
			PersonalAncCheck.Visibility = ((!profile.HasPersonalAnc) ? Visibility.Collapsed : Visibility.Visible);
			UpdateHeroImages(activeDevice);
			SetAnc(activeDevice.Anc);
			AncSub.Text = AncSubtitle(activeDevice.Anc);
			SyncEqGrid(activeDevice);
			UpdateEqLayout(activeDevice);
			BassEnable.IsChecked = activeDevice.BassEnabled;
			PaintBass(activeDevice.BassLevel, activeDevice.BassEnabled);
			BassSub.Text = (activeDevice.BassEnabled ? $"On · Level {activeDevice.BassLevel}" : "Off");
			RingL.Content = (activeDevice.RingingLeft ? "Stop left" : "Ring left");
			RingR.Content = (activeDevice.RingingRight ? "Stop right" : "Ring right");
			InEarCheck.IsChecked = activeDevice.InEar;
			PersonalAncCheck.IsChecked = activeDevice.PersonalAnc;
			LatencyCheck.IsChecked = activeDevice.Latency;
		}
		finally
		{
			_syncing = false;
		}
	}

	private void UpdateHeroImages(EarDevice d)
	{
		DeviceProfile profile = d.Profile;
		bool singleImage = profile.SingleImage;
		BudPairGrid.Visibility = ((profile.ImagePrefix == null || singleImage) ? Visibility.Collapsed : Visibility.Visible);
		BudImgSingle.Visibility = ((!((profile.ImagePrefix != null) & singleImage)) ? Visibility.Collapsed : Visibility.Visible);
		if (profile.ImagePrefix == null)
		{
			ColorDots.Children.Clear();
			_dotsFor = "";
			return;
		}
		if (!singleImage)
		{
			SetImage(BudImgL, d.ImageLeft);
			SetImage(BudImgR, d.ImageRight);
		}
		else
		{
			SetImage(BudImgSingle, d.ImageSingle);
		}
		string text = d.Mac + "|" + profile.ModelId + "|" + d.SelectedColor;
		if (text != _dotsFor)
		{
			BuildColorDots(d);
			_dotsFor = text;
		}
	}

	private static void SetImage(Image img, string? rel)
	{
		try
		{
			if (!(img.Tag as string == rel))
			{
				img.Tag = rel;
				img.Source = ((rel == null) ? null : new BitmapImage(new Uri("pack://application:,,,/" + rel)));
			}
		}
		catch
		{
			img.Source = null;
		}
	}

	private void BuildColorDots(EarDevice d)
	{
		ColorDots.Children.Clear();
		string[] colors = d.Profile.Colors;
		if (colors.Length <= 1)
		{
			return;
		}
		string[] array = colors;
		foreach (string text in array)
		{
			string color = text;
			Button button = new Button
			{
				Width = 26.0,
				Height = 26.0,
				Margin = new Thickness(2.0, 0.0, 2.0, 0.0),
				Cursor = Cursors.Hand,
				ToolTip = color,
				MinHeight = 0.0,
				Padding = new Thickness(0.0),
				Background = Brushes.Transparent,
				BorderThickness = new Thickness(0.0)
			};
			FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
			frameworkElementFactory.SetValue(Border.BackgroundProperty, Brushes.Transparent);
			FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
			frameworkElementFactory2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
			frameworkElementFactory.AppendChild(frameworkElementFactory2);
			button.Template = new ControlTemplate(typeof(Button))
			{
				VisualTree = frameworkElementFactory
			};
			Border content = new Border
			{
				Width = 24.0,
				Height = 24.0,
				CornerRadius = new CornerRadius(12.0),
				Background = Brushes.Transparent,
				BorderThickness = new Thickness((color == d.SelectedColor) ? 2 : (NeedsOutline(color) ? 1 : 0)),
				BorderBrush = ((color == d.SelectedColor) ? Brushes.White : new SolidColorBrush(Color.FromRgb(110, 114, 118))),
				Child = new Ellipse
				{
					Width = 16.0,
					Height = 16.0,
					Fill = ColorDotBrush(color)
				}
			};
			button.Content = content;
			button.Click += (object _, RoutedEventArgs _) =>
			{
				EarDevice activeDevice = _devices.ActiveDevice;
				if (activeDevice != null)
				{
					activeDevice.SelectedColor = color;
					_devices.RememberColor(activeDevice.Mac, color);
					UpdateHeroImages(activeDevice);
				}
			};
			ColorDots.Children.Add(button);
		}
	}

	private static Brush ColorDotBrush(string color)
	{
		switch (color.ToLowerInvariant().Replace(" ", ""))
		{
		case "black":
			return new SolidColorBrush(Color.FromRgb(0, 0, 0));
		case "darkgrey":
			return new SolidColorBrush(Color.FromRgb(58, 61, 64));
		case "white":
			return Brushes.WhiteSmoke;
		case "orange":
			return new SolidColorBrush(Color.FromRgb(232, 106, 31));
		case "blue":
			return new SolidColorBrush(Color.FromRgb(58, 110, 165));
		case "green":
		case "lightgreen":
			return new SolidColorBrush(Color.FromRgb(157, 190, 140));
		case "yellow":
			return new SolidColorBrush(Color.FromRgb(232, 197, 31));
		case "gray":
		case "grey":
		case "lightgrey":
			return new SolidColorBrush(Color.FromRgb(185, 189, 194));
		default:
			return Brushes.Gray;
		}
	}

	private static bool NeedsOutline(string color)
	{
		string text = color.ToLowerInvariant().Replace(" ", "");
		if (text == "black" || text == "darkgrey")
		{
			return true;
		}
		return false;
	}

	private void SyncEqGrid(EarDevice d)
	{
		IReadOnlyList<EqOption> eqOptions = d.EqOptions;
		string text = d.Mac + "|" + d.Profile.ModelId + "|" + (int)d.ActiveEq + "|" + eqOptions.Count;
		if (text != _eqGridKey)
		{
			_eqGridKey = text;
			Grid grid = new Grid();
			grid.Margin = new Thickness(0.0, 0.0, 0.0, 2.0);
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			TextBlock element = new TextBlock
			{
				Text = "Equaliser",
				VerticalAlignment = VerticalAlignment.Center,
				FontFamily = (FontFamily)FindResource("NType"),
				FontSize = 19.0,
				Foreground = Brushes.White
			};
			RadioButton radioButton = MakeEqPreset(eqOptions[0]);
			radioButton.HorizontalAlignment = HorizontalAlignment.Right;
			radioButton.Margin = new Thickness(0.0);
			_eqHead = radioButton;
			grid.Children.Add(element);
			grid.Children.Add(radioButton);
			Grid.SetColumn(radioButton, 1);
			EqCard.Header = grid;
			EqPresetBox.Children.Clear();
			int num;
			if (eqOptions.Count > 0)
			{
				num = ((eqOptions[eqOptions.Count - 1].Value == d.CustomValue) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool flag = (byte)num != 0;
			List<EqOption> list = eqOptions.Skip(1).Take(eqOptions.Count - ((!flag) ? 1 : 2)).ToList();
			if (flag)
			{
				list.Add(eqOptions[eqOptions.Count - 1]);
			}
			if (list.Count > 0)
			{
				UniformGrid uniformGrid = new UniformGrid
				{
					Columns = 3
				};
				foreach (EqOption item in list)
				{
					uniformGrid.Children.Add(MakeEqPreset(item));
				}
				EqPresetBox.Children.Add(uniformGrid);
			}
		}
		UpdateEqHeadWidth();
		foreach (RadioButton item2 in EqPresetRadios())
		{
			item2.IsChecked = item2.Tag is int num2 && num2 == d.EqValue;
		}
	}

	private void UpdateEqHeadWidth()
	{
		if (_eqHead != null)
		{
			double actualWidth = EqPresetBox.ActualWidth;
			if (actualWidth > 0.0)
			{
				_eqHead.Width = actualWidth * 2.0 / 3.0 - 8.0;
			}
		}
	}

	private void EqPresetBox_Resize(object sender, SizeChangedEventArgs e)
	{
		UpdateEqHeadWidth();
	}

	private IEnumerable<RadioButton> EqPresetRadios()
	{
		if (EqCard.Header is Grid grid)
		{
			foreach (RadioButton item in grid.Children.OfType<RadioButton>())
			{
				yield return item;
			}
		}
		foreach (RadioButton item2 in EqPresetBox.Children.OfType<RadioButton>())
		{
			yield return item2;
		}
		foreach (UniformGrid item3 in EqPresetBox.Children.OfType<UniformGrid>())
		{
			foreach (RadioButton item4 in item3.Children.OfType<RadioButton>())
			{
				yield return item4;
			}
		}
	}

	private RadioButton MakeEqPreset(EqOption o)
	{
		RadioButton radioButton = new RadioButton();
		radioButton.Content = o.Label;
		radioButton.Tag = o.Value;
		radioButton.GroupName = "EQPRESET";
		radioButton.Style = (Style)FindResource("AncLevel");
		radioButton.FontFamily = (FontFamily)FindResource("Inter");
		radioButton.FontSize = 12.0;
		radioButton.Margin = new Thickness(4.0);
		radioButton.MinHeight = 40.0;
		radioButton.Checked += EqPreset_Checked;
		return radioButton;
	}

	private async void EqPreset_Checked(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null && sender is RadioButton { IsChecked: var isChecked } radioButton && isChecked == true && radioButton.Tag is int v)
		{
			EarDevice dev = _devices.ActiveDevice;
			await dev.SetEqAsync(v);
			if (v == dev.CustomValue)
			{
				await dev.FireGetCustomEq();
			}
		}
	}

	private void UpdateEqLayout(EarDevice d)
	{
		bool flag = d.IsCustomMode && d.CustomSupported;
		EqSliders.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		Grid.SetRowSpan(EqCard, (!flag) ? 1 : 2);
		Grid.SetColumnSpan(FindCard, flag ? 1 : 2);
		FindCard.Margin = (flag ? new Thickness(0.0, 14.0, 7.0, 0.0) : new Thickness(0.0, 14.0, 0.0, 0.0));
		FindButtons.Columns = (flag ? 1 : 3);
		FindButtons.Rows = ((!flag) ? 1 : 3);
		if (flag)
		{
			_eqB = d.CustomBass;
			_eqM = d.CustomMid;
			_eqT = d.CustomTreble;
			RefreshEqFaders();
		}
	}

	private static string FmtEq(double v)
	{
		return ((v > 0.0) ? "+" : "") + v.ToString("0");
	}

	private (Grid track, Canvas dots, Border fill) EqParts(string tag)
	{
		if (!(tag == "M"))
		{
			if (tag == "T")
			{
				return (track: EqTrackTreble, dots: EqDotsTreble, fill: EqFillTreble);
			}
			return (track: EqTrackBass, dots: EqDotsBass, fill: EqFillBass);
		}
		return (track: EqTrackMid, dots: EqDotsMid, fill: EqFillMid);
	}

	private int EqVal(string tag)
	{
		if (!(tag == "M"))
		{
			if (tag == "T")
			{
				return _eqT;
			}
			return _eqB;
		}
		return _eqM;
	}

	private void RefreshEqFaders()
	{
		EqValBass.Text = FmtEq(_eqB);
		EqValMid.Text = FmtEq(_eqM);
		EqValTreble.Text = FmtEq(_eqT);
		PaintEq("B");
		PaintEq("M");
		PaintEq("T");
	}

	private void PaintEq(string tag)
	{
		(Grid track, Canvas dots, Border fill) tuple = EqParts(tag);
		Grid item = tuple.track;
		Border item2 = tuple.fill;
		double actualHeight = item.ActualHeight;
		double actualWidth = item.ActualWidth;
		if (!(actualHeight <= 0.0))
		{
			int num = EqVal(tag);
			double num2 = actualHeight / 2.0;
			double num3 = num2 - 2.8333333333333335 - 5.5;
			double val = num2 - (double)num / 6.0 * num3;
			double num4 = Math.Min(val, num2) - 5.5;
			double num5 = Math.Max(val, num2) + 5.5;
			item2.Height = num5 - num4;
			item2.Margin = new Thickness(0.0, num4, 0.0, 0.0);
			PaintEqDots(tag, actualWidth, num2, num3);
		}
	}

	private void PaintEqDots(string tag, double w, double y0, double travel)
	{
		Canvas item = EqParts(tag).dots;
		if (!_eqDots.TryGetValue(tag, out List<Ellipse> value))
		{
			value = new List<Ellipse>();
			Brush fill = (Brush)FindResource("MutedBrush");
			for (int i = 0; i < 12; i++)
			{
				Ellipse ellipse = new Ellipse
				{
					Width = 4.0,
					Height = 4.0,
					Fill = fill
				};
				value.Add(ellipse);
				item.Children.Add(ellipse);
			}
			_eqDots[tag] = value;
		}
		double length = Math.Max((w - 4.0) / 2.0, 0.0);
		int num = 0;
		for (int j = -6; j <= 6; j++)
		{
			if (num >= value.Count)
			{
				break;
			}
			if (j != 0)
			{
				double num2 = y0 - (double)j / 6.0 * travel;
				Canvas.SetLeft(value[num], length);
				Canvas.SetTop(value[num], num2 - 2.0);
				num++;
			}
		}
	}

	private void EqTrack_Resize(object sender, SizeChangedEventArgs e)
	{
		RefreshEqFaders();
	}

	private void EqTrack_Press(object sender, MouseButtonEventArgs e)
	{
		if (sender is UIElement uIElement)
		{
			uIElement.CaptureMouse();
			if (sender is FrameworkElement { Tag: string tag })
			{
				EqTrack_Set(tag, e);
			}
			e.Handled = true;
		}
	}

	private void EqTrack_Move(object sender, MouseEventArgs e)
	{
		if (sender is UIElement { IsMouseCaptured: not false } && sender is FrameworkElement { Tag: string tag })
		{
			EqTrack_Set(tag, e);
		}
	}

	private void EqTrack_Release(object sender, MouseButtonEventArgs e)
	{
		if (sender is UIElement { IsMouseCaptured: not false } uIElement)
		{
			uIElement.ReleaseMouseCapture();
		}
	}

	private void EqTrack_Set(string tag, MouseEventArgs e)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		if (_syncing || _devices.ActiveDevice == null)
		{
			return;
		}
		Grid item = EqParts(tag).track;
		double num = Math.Max(item.ActualHeight, 1.0);
		Point position = e.GetPosition(item);
		double y = position.Y;
		double num2 = num / 2.0;
		double num3 = Math.Max(num2 - 2.8333333333333335 - 5.5, 1.0);
		int num4 = Math.Clamp((int)Math.Round((num2 - y) / num3 * 6.0), -6, 6);
		Log.Info($"Eq tap {tag} y={y:F1} h={num:F1} -> v={num4}");
		if (!(tag == "M"))
		{
			if (tag == "T")
			{
				_eqT = num4;
			}
			else
			{
				_eqB = num4;
			}
		}
		else
		{
			_eqM = num4;
		}
		RefreshEqFaders();
		CommitEqDebounced();
	}

	private void CommitEqDebounced()
	{
		_eqCts?.Cancel();
		CancellationTokenSource cts = (_eqCts = new CancellationTokenSource());
		EarDevice dev = _devices.ActiveDevice;
		if (dev == null)
		{
			return;
		}
		int b = _eqB;
		int m = _eqM;
		int t = _eqT;
		Task.Run(async () =>
		{
			_ = 1;
			try
			{
				await Task.Delay(300, cts.Token);
				await dev.SetCustomEqAsync(b, m, t);
			}
			catch (TaskCanceledException)
			{
			}
		});
	}

	private static string Batt(int? v, bool chg)
	{
		if (v.HasValue)
		{
			return $"{v}%{(chg ? " ⚡" : "")}";
		}
		return "—";
	}

	private static string AncSubtitle(AncMode m)
	{
		return m switch
		{
			AncMode.Off => "Off", 
			AncMode.Transparency => "Transparency", 
			AncMode.Low => "On · Low", 
			AncMode.Mid => "On · Mid", 
			AncMode.High => "On · High", 
			AncMode.Adaptive => "On · Adaptive", 
			_ => m.ToString(), 
		};
	}

	private static bool IsNcFamily(AncMode m)
	{
		if ((uint)(m - 3) <= 3u)
		{
			return true;
		}
		return false;
	}

	private void SetAnc(AncMode m)
	{
		AncNc.IsChecked = IsNcFamily(m);
		AncTr.IsChecked = m == AncMode.Transparency;
		AncOff.IsChecked = m == AncMode.Off;
		LvlLow.IsChecked = m == AncMode.Low;
		LvlMid.IsChecked = m == AncMode.Mid;
		LvlHigh.IsChecked = m == AncMode.High;
		LvlAdapt.IsChecked = m == AncMode.Adaptive;
		AncLevelRow.IsEnabled = IsNcFamily(m);
		AncLevelRow.Opacity = (IsNcFamily(m) ? 1.0 : 0.35);
	}

	private async void AncMode_Checked(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null && sender is RadioButton { IsChecked: var isChecked } radioButton && isChecked == true)
		{
			string text = radioButton.CommandParameter as string;
			AncMode ancMode = ((text == "TR") ? AncMode.Transparency : ((text == "OFF") ? AncMode.Off : (IsNcFamily(_devices.ActiveDevice.Anc) ? _devices.ActiveDevice.Anc : AncMode.High)));
			AncMode ancAsync = ancMode;
			await _devices.ActiveDevice.SetAncAsync(ancAsync);
		}
	}

	private async void AncLevel_Checked(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null && sender is RadioButton { Tag: string tag, IsChecked: var isChecked } && isChecked == true)
		{
			await _devices.ActiveDevice.SetAncAsync((AncMode)int.Parse(tag));
		}
	}

	private void DeviceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!_syncing && !DeviceCombo.IsDropDownOpen && DeviceCombo.SelectedItem is EarDevice earDevice)
		{
			_devices.SetActive(earDevice.Mac);
		}
	}

	private void Combo_EscMark(object sender, KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		if ((int)e.Key == 13)
		{
			_comboEsc = true;
		}
	}

	private void DeviceCombo_Opened(object sender, EventArgs e)
	{
		_devOpenItem = DeviceCombo.SelectedItem;
		_comboEsc = false;
	}

	private void DeviceCombo_Closed(object? sender, EventArgs e)
	{
		if (_syncing)
		{
			_comboEsc = false;
			return;
		}
		try
		{
			if (_comboEsc || object.Equals(DeviceCombo.SelectedItem, _devOpenItem))
			{
				_syncing = true;
				try
				{
					DeviceCombo.SelectedItem = _devices.ActiveDevice;
					return;
				}
				finally
				{
					_syncing = false;
				}
			}
			if (DeviceCombo.SelectedItem is EarDevice earDevice)
			{
				_devices.SetActive(earDevice.Mac);
			}
		}
		finally
		{
			_comboEsc = false;
		}
	}

	private async void PersonalAnc_Changed(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null)
		{
			await _devices.ActiveDevice.SetPersonalAncAsync(PersonalAncCheck.IsChecked == true);
		}
	}

	private void PaintBass(int level, bool enabled)
	{
		level = Math.Clamp(level, 1, 5);
		double actualWidth = BassTrack.ActualWidth;
		double num = actualWidth - 11.333333333333334;
		BassFill.Width = ((actualWidth > 0.0) ? Math.Max(num * (double)level / 5.0, 22.0) : 22.0);
		BassTrack.Opacity = (enabled ? 1.0 : 0.35);
		PaintBassDots(actualWidth);
	}

	private void PaintBassDots(double w)
	{
		if (_bassDots.Count == 0 && BassDots != null)
		{
			Brush fill = (Brush)FindResource("MutedBrush");
			for (int i = 0; i < 4; i++)
			{
				Ellipse ellipse = new Ellipse
				{
					Width = 8.0,
					Height = 8.0,
					Fill = fill
				};
				_bassDots.Add(ellipse);
				BassDots.Children.Add(ellipse);
			}
		}
		if (!(w <= 0.0))
		{
			double[] array = new double[4] { 0.4, 0.6, 0.8, 1.0 };
			double length = Math.Max((BassTrack.ActualHeight - 8.0) / 2.0, 0.0);
			for (int j = 0; j < _bassDots.Count && j < array.Length; j++)
			{
				Canvas.SetLeft(_bassDots[j], w * array[j] - 17.0 - 4.0);
				Canvas.SetTop(_bassDots[j], length);
			}
		}
	}

	private void BassTrack_Resize(object sender, SizeChangedEventArgs e)
	{
		EarDevice activeDevice = _devices.ActiveDevice;
		if (activeDevice != null)
		{
			PaintBass(activeDevice.BassLevel, activeDevice.BassEnabled);
		}
	}

	private async void Bass_Changed(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null)
		{
			bool en = BassEnable.IsChecked == true;
			int lvl = _devices.ActiveDevice.BassLevel;
			await _devices.ActiveDevice.SetBassAsync(en, lvl);
			PaintBass(lvl, en);
			BassSub.Text = (en ? $"On · Level {lvl}" : "Off");
		}
	}

	private void BassTrack_Press(object sender, MouseButtonEventArgs e)
	{
		_bassDrag = true;
		BassTrack.CaptureMouse();
		BassTrack_Set(e);
		e.Handled = true;
	}

	private void BassTrack_Move(object sender, MouseEventArgs e)
	{
		if (_bassDrag)
		{
			BassTrack_Set(e);
		}
	}

	private void BassTrack_Release(object sender, MouseButtonEventArgs e)
	{
		_bassDrag = false;
		BassTrack.ReleaseMouseCapture();
	}

	private void BassTrack_Set(MouseEventArgs e)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if (_syncing || _devices.ActiveDevice == null)
		{
			return;
		}
		double num = Math.Max(BassTrack.ActualWidth, 1.0);
		Point position = e.GetPosition(BassTrack);
		double x = position.X;
		double value = (x - 5.666666666666667) / (num - 11.333333333333334);
		value = Math.Clamp(value, 0.0, 1.0);
		int lvl = Math.Clamp((int)Math.Ceiling(value * 5.0 - 1E-09), 1, 5);
		Log.Info($"Bass tap x={x:F1} w={num:F1} frac={value:F3} -> lvl={lvl}");
		bool en = BassEnable.IsChecked == true;
		PaintBass(lvl, en);
		BassSub.Text = (en ? $"On · Level {lvl}" : "Off");
		_bassCts?.Cancel();
		CancellationTokenSource cts = (_bassCts = new CancellationTokenSource());
		EarDevice dev = _devices.ActiveDevice;
		Task.Run(async () =>
		{
			_ = 1;
			try
			{
				await Task.Delay(250, cts.Token);
				await dev.SetBassAsync(en, lvl);
			}
			catch (TaskCanceledException)
			{
			}
		});
	}

	private async void InEar_Changed(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null)
		{
			await _devices.ActiveDevice.SetInEarAsync(InEarCheck.IsChecked == true);
		}
	}

	private async void Latency_Changed(object sender, RoutedEventArgs e)
	{
		if (!_syncing && _devices.ActiveDevice != null)
		{
			bool on = LatencyCheck.IsChecked == true;
			await _devices.ActiveDevice.SetLatencyAsync(on);
			_devices.RememberLatency(_devices.ActiveDevice.Mac, on);
		}
	}

	private void AutoStart_Changed(object sender, RoutedEventArgs e)
	{
		if (!_syncing)
		{
			AutoStart.SetEnabled(AutoStartCheck.IsChecked == true);
		}
	}

	private async void RingL_Click(object sender, RoutedEventArgs e)
	{
		EarDevice activeDevice = _devices.ActiveDevice;
		if (activeDevice != null)
		{
			await activeDevice.RingAsync(left: true, !activeDevice.RingingLeft);
		}
	}

	private async void RingR_Click(object sender, RoutedEventArgs e)
	{
		EarDevice activeDevice = _devices.ActiveDevice;
		if (activeDevice != null)
		{
			await activeDevice.RingAsync(left: false, !activeDevice.RingingRight);
		}
	}

	private async void RingStop_Click(object sender, RoutedEventArgs e)
	{
		if (_devices.ActiveDevice != null)
		{
			await _devices.ActiveDevice.RingStopAsync();
		}
	}

	private async void Refresh_Click(object sender, RoutedEventArgs e)
	{
		await _devices.RefreshActiveAsync();
	}

	private async void RefreshIfStale()
	{
		if (!((DateTime.UtcNow - _lastFgRefresh).TotalSeconds < 5.0))
		{
			_lastFgRefresh = DateTime.UtcNow;
			await _devices.RefreshActiveAsync();
		}
	}

	private async void Window_PreviewKey(object sender, KeyEventArgs e)
	{
		if ((int)e.Key == 94)
		{
			e.Handled = true;
			_lastFgRefresh = DateTime.UtcNow;
			await _devices.RefreshActiveAsync();
		}
	}

	private async void AddDevice_Click(object sender, RoutedEventArgs e)
	{
		AddDeviceButton.IsEnabled = false;
		ScanStatus.Text = "Scanning paired Bluetooth devices…";
		try
		{
			_lastScan = await _devices.ScanForNothingDevicesAsync((string s) =>
			{
				ScanStatus.Text = s;
			});
			if (_lastScan.Count == 0)
			{
				ScanStatus.Text = "No Nothing/CMF buds found. Pair them in Windows Bluetooth settings first (case open, setup button 2s), then scan again.";
				ScanResults.Visibility = Visibility.Collapsed;
				return;
			}
			ScanStatus.Text = $"Found {_lastScan.Count}: double-click to remember + connect.";
			ScanResults.ItemsSource = _lastScan.Select((ScannedDevice s) => s.Name + "  (" + s.Mac + ")").ToList();
			ScanResults.Visibility = Visibility.Visible;
		}
		finally
		{
			AddDeviceButton.IsEnabled = true;
		}
	}

	private async void ScanResults_DoubleClick(object sender, MouseButtonEventArgs e)
	{
		int selectedIndex = ScanResults.SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < _lastScan.Count)
		{
			ScannedDevice pick = _lastScan[selectedIndex];
			ScanStatus.Text = "Connecting to " + pick.Name + "…";
			EarDevice earDevice = await _devices.AddAndConnectAsync(pick);
			ScanStatus.Text = ((earDevice != null) ? ("Added " + pick.Name + " — will auto-connect next launch.") : "Connect failed.");
			ScanResults.Visibility = Visibility.Collapsed;
		}
	}

	private void RemoveDevice_Click(object sender, RoutedEventArgs e)
	{
		int selectedIndex = RememberedList.SelectedIndex;
		if (selectedIndex >= 0)
		{
			List<RememberedDevice> list = _devices.Remembered.ToList();
			if (selectedIndex < list.Count)
			{
				_devices.Forget(list[selectedIndex].Mac);
			}
		}
	}

	private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
	{
		if (e.Category == UserPreferenceCategory.Color || e.Category == UserPreferenceCategory.General)
		{
			Dispatcher.Invoke(ApplyWindowsAccent);
		}
	}

	private static void ApplyWindowsAccent()
	{
		Color accent = SystemParameters.WindowGlassColor;
		accent.A = 255;
		double luminance = (0.299 * accent.R + 0.587 * accent.G + 0.114 * accent.B) / 255.0;
		Color fg = luminance > 0.58 ? Colors.Black : Colors.White;
		Application.Current.Resources["AccentBrush"] = new SolidColorBrush(accent);
		Application.Current.Resources["AccentForegroundBrush"] = new SolidColorBrush(fg);
	}
}