using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pulso.App.Native;
using Pulso.App.ViewModels;

namespace Pulso.App.Views;

/// <summary>
/// Ventana overlay que muestra el reproductor acoplado a una barra de tareas concreta.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Enlazar la vista con el <see cref="PlayerViewModel"/> compartido mediante <c>DataContext</c>.</item>
///   <item>Aplicar los estilos nativos de ventana flotante (<c>WS_EX_TOOLWINDOW</c> y <c>WS_EX_NOACTIVATE</c>) al crearse el handle HWND.</item>
///   <item>Monitorizar cada segundo la posición de su barra de tareas asociada y mantener la ventana por encima de ella.</item>
///   <item>Ocultarse visualmente (<c>Opacity = 0</c>) cuando se detecta una aplicación a pantalla completa en ese monitor.</item>
/// </list>
/// </remarks>
public partial class MainWindow : Window
{
    private readonly TaskbarPositioner _positioner = new();
    private readonly nint _taskbarHandle;
    private bool _isEnabledBySettings = true;

    public MainWindow(PlayerViewModel viewModel, nint taskbarHandle)
    {
        InitializeComponent();
        _taskbarHandle = taskbarHandle;
        DataContext = viewModel;

        SourceInitialized += OnSourceInitialized;
        SizeChanged += (_, _) => Position();
        Loaded += (_, _) =>
        {
            Position();
            StartPositionMonitor();
        };
    }

    public void SetEnabledBySettings(bool enabled)
    {
        _isEnabledBySettings = enabled;

        if (!enabled)
        {
            Opacity = 0;
            Hide();
            return;
        }

        Show();
        Position();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyToolWindowStyles(hwnd);
    }

    private void StartPositionMonitor()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Position();
        timer.Start();
    }

    private void Position()
    {
        // Si está desactivada por las opciones del usuario, no la volvemos a mostrar
        if (!_isEnabledBySettings)
            return;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (_positioner.IsExclusiveFullscreenLikely(_taskbarHandle))
        {
            Visibility = Visibility.Visible;
            Opacity = 0;
        }
        else
        {
            var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
            var logicalWidth = DataContext is PlayerViewModel vm ? vm.PlayerWidth : 400;
            var physicalWidth = (int)Math.Round(logicalWidth * dpi);
            var layoutChanged = _positioner.Position(hwnd, _taskbarHandle, physicalWidth);
            Visibility = Visibility.Visible;
            if (layoutChanged ||
                !NativeMethods.IsWindowAboveTaskbar(hwnd, _taskbarHandle))
                NativeMethods.ReassertTopmost(hwnd);
            Opacity = 1;
        }
    }
}
