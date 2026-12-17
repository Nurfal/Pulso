using System.Runtime.InteropServices;
using Pulso.Core.Models;

namespace Pulso.App.Native;

internal static partial class NativeMethods
{
    private const int GwlExStyle = -20;
    private const nint WsExToolwindow = 0x00000080;
    private const nint WsExNoactivate = 0x08000000;
    private const int SwHide = 0;
    private const int SwShownoactivate = 4;

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetWindowRect(nint hWnd, out Rect rect);

    [LibraryImport("user32.dll")]
    public static partial nint FindWindowW([MarshalAs(UnmanagedType.LPWStr)] string? className,
        [MarshalAs(UnmanagedType.LPWStr)] string? windowName);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool EnumDisplayMonitors(nint hdc, nint clip, MonitorEnumProc proc, nint user);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetMonitorInfoW(nint hMonitor, ref MonitorInfoInternal monitorInfo);

    [StructLayout(LayoutKind.Sequential)]
    public struct MonitorInfoInternal
    {
        public uint Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }

    [LibraryImport("user32.dll")]
    public static partial nint MonitorFromWindow(nint hwnd, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ShowWindow(nint hWnd, int nCmdShow);

    [LibraryImport("user32.dll")]
    public static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static partial int GetWindowLong32(nint hWnd, int nIndex);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    public delegate bool MonitorEnumProc(nint hMonitor, nint hdc, ref Rect rect, nint data);

    public static void ApplyToolWindowStyles(nint hwnd)
    {
        var exStyle = GetWindowLongPtr(hwnd, GwlExStyle);
        _ = SetWindowLongPtr(hwnd, GwlExStyle, exStyle | WsExToolwindow | WsExNoactivate);
    }

    public static void HideWindow(nint hwnd) => ShowWindow(hwnd, SwHide);
    public static void ShowWithoutActivation(nint hwnd) => ShowWindow(hwnd, SwShownoactivate);

    public static IReadOnlyList<MonitorInfo> EnumerateMonitors()
    {
        var monitors = new List<MonitorInfo>();
        EnumDisplayMonitors(nint.Zero, nint.Zero, (nint hMonitor, nint hdc, ref Rect rect, nint data) =>
        {
            var info = new MonitorInfoInternal { Size = (uint)Marshal.SizeOf<MonitorInfoInternal>() };
            if (GetMonitorInfoW(hMonitor, ref info))
            {
                var work = info.Work;
                monitors.Add(new MonitorInfo(
                    hMonitor,
                    work.Left,
                    work.Top,
                    work.Right - work.Left,
                    work.Bottom - work.Top,
                    (info.Flags & 1) != 0));
            }
            return true;
        }, nint.Zero);
        return monitors;
    }
}
