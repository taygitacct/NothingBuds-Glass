NothingBuds Glass

A Windows 11 companion app for Nothing and CMF audio devices, updated with a translucent Acrylic glass interface, live Windows accent color integration, a two-column desktop layout, and expanded device connection support.

Author: Gemini

Features

Windows 11 Acrylic Backdrop: Translucent dark-glass surfaces (DWMWA_SYSTEMBACKDROP_TYPE) paired with Nothing's typography (NDot, NType, Inter) and Nothing Red (#D71921) status accents.

Live Windows Accent Colors: Automatically syncs active toggles, Noise Cancellation controls, battery bars, and Ultra Bass / Equaliser faders with your Windows accent color (with automatic light/dark contrast for labels).

Two-Column Desktop Layout: Sized (1040×1000) to display device status, Noise Cancellation, Ultra Bass, Equaliser, Find My Buds, and Remembered Devices on one screen without scrolling.

Persistent Window: Remains visible when switching apps and minimizes to the system tray only when you click Minimize or Close.

Expanded Device Discovery & RFCOMM Fallback: Matches paired Bluetooth devices against DeviceCatalog (including CMF Buds Neo) and automatically scans RFCOMM channels 1–30 if the default channel 15 times out.

Supported Devices

Supports Nothing and CMF audio devices defined in DeviceCatalog.cs, including:

Nothing Ear (1), Ear (stick), Ear (2), Ear (a), Ear, Ear (open), Ear (3), Ear (3a)

Nothing Headphone (1), Headphone (a)

CMF Buds, CMF Buds Pro, CMF Buds Pro 2, CMF Buds 2, CMF Buds 2 Plus, CMF Buds 2a, CMF Buds Neo, CMF Neckband Pro, CMF Headphone Pro, CMF Clip Pro

Requirements

Windows 10 / Windows 11 (Acrylic backdrop requires Windows 11)

.NET 9.0 Desktop Runtime (or .NET 9.0 SDK to build from source)

Build & Run

dotnet build
dotnet run


To create a release build:

dotnet publish -c Release


Pairing & Usage

Pair your Nothing or CMF earbuds in Windows Bluetooth settings first.

Launch NothingBuds, click Add device, and double-click your buds in the scan results to save and connect.

Saved devices are stored in %AppData%\NothingBuds\devices.json and auto-connect on future launches.
