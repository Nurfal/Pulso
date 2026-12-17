using Pulso.Core.Models;
using System.Runtime.InteropServices;

namespace Pulso.App.Native;

public sealed class TaskbarPositioner
{
    private const int Width = 360;
    private const int Height = 58;
    private const uint SwpNozorder = 0x0004;
    private const uint SwpNoactivate = 0x0010;

    public void Position(nint windowHandle)
    {
        var tray = NativeMethods.FindWindowW("Shell_TrayWnd", null);
        var monitors = NativeMethods.EnumerateMonitors();
        var primary = monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors.FirstOrDefault();
        if (primary is null) return;

        if (tray != nint.Zero && NativeMethods.GetWindowRect(tray, out var trayRect))
        {
            var onPrimary = trayRect.Right - trayRect.Left;
            if (onPrimary > primary.Width)
                primary = monitors.FirstOrDefault(m => m.Handle == NativeMethods.MonitorFromWindow(tray, 2)) ?? primary;
        }

        var x = primary.Left + primary.Width - Width - 16;
        var y = primary.Top + primary.Height - Height - 10;
        NativeMethods.SetWindowPos(windowHandle, nint.Zero, x, y, Width, Height,
            SwpNozorder | SwpNoactivate);
    }

    public bool IsExclusiveFullscreenLikely()
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == nint.Zero) return false;
        if (!NativeMethods.GetWindowRect(foreground, out var rect)) return false;

        var monitors = NativeMethods.EnumerateMonitors();
        return monitors.Any(m =>
            rect.Left <= m.Left &&
            rect.Top <= m.Top &&
            rect.Right >= m.Left + m.Width &&
            rect.Bottom >= m.Top + m.Height);
    }
}
