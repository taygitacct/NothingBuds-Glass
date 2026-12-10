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
