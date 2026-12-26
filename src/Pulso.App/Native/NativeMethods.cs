using System.Runtime.InteropServices;
using System.Diagnostics;
using System.ComponentModel;
using System.Text;
using Pulso.Core.Models;

namespace Pulso.App.Native;

/// <summary>
/// Proporciona acceso a funciones nativas de Windows (user32.dll) necesarias para que
/// Pulso funcione como un overlay integrado en la barra de tareas.
/// </summary>
/// <remarks>
/// Incluye utilidades para:
/// <list type="bullet">
///   <item>Aplicar estilos de ventana flotante (ocultar de Alt+Tab, no robar foco y mantenerse encima).</item>
///   <item>Localizar las barras de tareas (principal y secundarias) y comprobar el orden Z frente a ellas.</item>
///   <item>Enumerar monitores y obtener sus dimensiones y área de trabajo.</item>
///   <item>Detectar aplicaciones a pantalla completa en el mismo monitor (ignorando herramientas de captura y overlays del sistema).</item>
/// </list>
/// </remarks>
internal static partial class NativeMethods
{
    private const int GwlExStyle = -20;
    private const int GwlStyle = -16;
    private const nint WsExToolwindow = 0x00000080;
    private const nint WsExNoactivate = 0x08000000;
    private const nint WsCaption = 0x00C00000;
    private const nint WsThickframe = 0x00040000;
    private const int SwHide = 0;
    private const int SwShownoactivate = 4;
    private const nint HwndTopmost = -1;
    private const uint SwpNomove = 0x0002;
    private const uint SwpNosize = 0x0001;
    private const uint SwpNoactivate = 0x0010;
    private const uint GwHwndnext = 2;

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
    public static partial nint FindWindowExW(nint parent, nint childAfter,
        [MarshalAs(UnmanagedType.LPWStr)] string? className,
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
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindowVisible(nint hWnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetClassNameW")]
    public static extern int GetClassName(nint hWnd, StringBuilder className, int maxCount);

    [LibraryImport("user32.dll")]
    public static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(nint hWnd, out uint processId);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static partial int GetWindowLong32(nint hWnd, int nIndex);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [LibraryImport("user32.dll")]
    public static partial nint GetWindow(nint hWnd, uint uCmd);

    public delegate bool MonitorEnumProc(nint hMonitor, nint hdc, ref Rect rect, nint data);
    public delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    public static void ApplyToolWindowStyles(nint hwnd)
    {
        var exStyle = GetWindowLongPtr(hwnd, GwlExStyle);
        _ = SetWindowLongPtr(hwnd, GwlExStyle, exStyle | WsExToolwindow | WsExNoactivate);
    }

    public static void HideWindow(nint hwnd) => ShowWindow(hwnd, SwHide);
    public static void ShowWithoutActivation(nint hwnd) => ShowWindow(hwnd, SwShownoactivate);

    public static void ReassertTopmost(nint hwnd)
    {
        _ = SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0,
            SwpNomove | SwpNosize | SwpNoactivate);
    }

    public static bool IsWindowAboveTaskbar(nint windowHandle, nint taskbarHandle)
    {
        var next = GetWindow(windowHandle, GwHwndnext);
        while (next != nint.Zero)
        {
            if (next == taskbarHandle)
                return true;
            next = GetWindow(next, GwHwndnext);
        }

        return false;
    }

    public static bool IsFullscreenAppOnMonitor(nint taskbarHandle)
    {
        var taskbarMonitor = MonitorFromWindow(taskbarHandle, 2);
        if (taskbarMonitor == nint.Zero) return false;

        var found = false;
        EnumWindows((nint hWnd, nint _) =>
        {
            if (!IsWindowVisible(hWnd)) return true;

            var className = new StringBuilder(256);
            _ = GetClassName(hWnd, className, className.Capacity);
            var name = className.ToString();
            if (name.StartsWith("HwndWrapper[Pulso", StringComparison.Ordinal) ||
                name is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return true;

            if (IsCaptureWindow(hWnd))
                return true;

            if (MonitorFromWindow(hWnd, 2) != taskbarMonitor) return true;
            if (!GetWindowRect(hWnd, out var rect)) return true;
            if (!GetMonitorRect(taskbarMonitor, out var monitorRect)) return true;

            var isFullMonitor = rect.Left <= monitorRect.Left &&
                                rect.Top <= monitorRect.Top &&
                                rect.Right >= monitorRect.Right &&
                                rect.Bottom >= monitorRect.Bottom;
            if (!isFullMonitor) return true;

            var style = GetWindowLongPtr(hWnd, GwlStyle);
            var hasWindowFrame = (style & (WsCaption | WsThickframe)) != 0;
            if (hasWindowFrame) return true;

            found = true;
            return false;
        }, nint.Zero);

        return found;
    }

    private static bool IsCaptureWindow(nint hWnd)
    {
        _ = GetWindowThreadProcessId(hWnd, out var processId);
        if (processId == 0) return false;

        try
        {
            using var process = Process.GetProcessById((int)processId);
            var processName = process.ProcessName;
            return processName is
                "SnippingTool" or
                "ScreenClippingHost" or
                "ScreenSketch" or
                "TextInputHost" or
                "XboxGameBar" or
                "GameBar";
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    public static bool GetMonitorRect(nint hMonitor, out Rect rect)
    {
        var info = new MonitorInfoInternal { Size = (uint)Marshal.SizeOf<MonitorInfoInternal>() };
        if (!GetMonitorInfoW(hMonitor, ref info))
        {
            rect = default;
            return false;
        }

        rect = info.Monitor;
        return true;
    }

    public static IReadOnlyList<nint> EnumerateTaskbarWindows()
    {
        var taskbars = new List<nint>();
        var primary = FindWindowW("Shell_TrayWnd", null);
        if (primary != nint.Zero)
            taskbars.Add(primary);

        var secondary = nint.Zero;
        while ((secondary = FindWindowExW(nint.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != nint.Zero)
            taskbars.Add(secondary);

        return taskbars;
    }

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
