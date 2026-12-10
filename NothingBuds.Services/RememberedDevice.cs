using System;

namespace NothingBuds.Services;

public sealed record RememberedDevice(string Mac, string Name, string BaseModel, string SelectedColor, DateTime LastConnected, bool LatencyOn = false);
