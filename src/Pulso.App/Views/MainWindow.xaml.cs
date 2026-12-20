using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulso.App.Native;
using Pulso.App.ViewModels;

namespace Pulso.App.Views;

public partial class MainWindow : Window
{
    private readonly TaskbarPositioner _positioner = new();
    private readonly nint _taskbarHandle;

    public MainWindow(PlayerViewModel viewModel, nint taskbarHandle)
    {
        InitializeComponent();
        _taskbarHandle = taskbarHandle;
        DataContext = viewModel;

        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) =>
        {
            Position();
            StartPositionMonitor();
        };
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
        var hwnd = new WindowInteropHelper(this).Handle;
        if (_positioner.IsExclusiveFullscreenLikely(_taskbarHandle))
        {
            Visibility = Visibility.Visible;
            Opacity = 0;
        }
        else
        {
            var layoutChanged = _positioner.Position(hwnd, _taskbarHandle);
            Visibility = Visibility.Visible;
            if (layoutChanged ||
                !NativeMethods.IsWindowAboveTaskbar(hwnd, _taskbarHandle))
                NativeMethods.ReassertTopmost(hwnd);
            Opacity = 1;
        }
    }
}
