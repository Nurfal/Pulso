namespace Pulso.App.Native;

/// <summary>
/// Clase auxiliar utilizada por <see cref="Views.MainWindow"/> para calcular la posición
/// del reproductor dentro de una barra de tareas y detectar pantalla completa.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Centrar verticalmente el overlay (430×48 px) dentro del rectángulo de la barra de tareas.</item>
///   <item>Colocarlo a la izquierda del área de notificación (<c>TrayNotifyWnd</c>) en la barra principal o reservando espacio para el reloj en barras secundarias.</item>
///   <item>Cachear el último layout aplicado (<c>_lastLayout</c>) para evitar llamadas innecesarias a <c>SetWindowPos</c>.</item>
///   <item>Delegar en <see cref="NativeMethods.IsFullscreenAppOnMonitor"/> la detección de aplicaciones a pantalla completa.</item>
/// </list>
/// </remarks>
public sealed class TaskbarPositioner
{
    private const int Width = 430;
    private const int Height = 48;
    private const int SecondaryClockWidth = 120;
    private const nint HwndTopmost = -1;
    private const uint SwpNoactivate = 0x0010;
    private const uint SwpNosendchanging = 0x0400;
    private TaskbarLayout? _lastLayout;

    public bool Position(nint windowHandle, nint taskbarHandle)
    {
        if (!NativeMethods.GetWindowRect(taskbarHandle, out var taskbarRect))
            return false;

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
        var layout = new TaskbarLayout(x, y, Width, Height);
        if (_lastLayout == layout)
            return false;

        NativeMethods.SetWindowPos(windowHandle, HwndTopmost, x, y, Width, Height,
            SwpNoactivate | SwpNosendchanging);
        _lastLayout = layout;
        return true;
    }

    public bool IsExclusiveFullscreenLikely(nint taskbarHandle)
        => NativeMethods.IsFullscreenAppOnMonitor(taskbarHandle);

    private sealed record TaskbarLayout(int X, int Y, int Width, int Height);
}
