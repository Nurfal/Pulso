namespace Pulso.Core.Models;

public sealed record MonitorInfo(
    nint Handle,
    int Left,
    int Top,
    int Width,
    int Height,
    bool IsPrimary);
