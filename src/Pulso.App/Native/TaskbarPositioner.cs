namespace Pulso.App.Native;

public sealed class TaskbarPositioner
{
    private const int Width = 360;
    private const int Height = 48;
    private const int SecondaryClockWidth = 120;
    private const nint HwndTopmost = -1;
    private const uint SwpNoactivate = 0x0010;
    private const uint SwpShowwindow = 0x0040;

    public void Position(nint windowHandle, nint taskbarHandle)
    {
        if (!NativeMethods.GetWindowRect(taskbarHandle, out var taskbarRect))
            return;

        var x = taskbarRect.Right - Width - 8;
        var primaryTaskbar = NativeMethods.FindWindowW("Shell_TrayWnd", null);
        if (taskbarHandle == primaryTaskbar)
        {
            var notify = NativeMethods.FindWindowExW(taskbarHandle, nint.Zero, "TrayNotifyWnd", null);
            if (notify != nint.Zero && NativeMethods.GetWindowRect(notify, out var notifyRect))
                x = notifyRect.Left - Width - 8;
        }
        else
        {
            x -= SecondaryClockWidth;
        }

        var y = taskbarRect.Top + (taskbarRect.Bottom - taskbarRect.Top - Height) / 2;
        NativeMethods.SetWindowPos(windowHandle, HwndTopmost, x, y, Width, Height,
            SwpNoactivate | SwpShowwindow);
    }

    public bool IsExclusiveFullscreenLikely(nint taskbarHandle)
        => NativeMethods.IsFullscreenAppOnMonitor(taskbarHandle);
}
