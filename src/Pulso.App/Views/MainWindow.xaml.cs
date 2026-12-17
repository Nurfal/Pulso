using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Pulso.App.Native;
using Pulso.App.ViewModels;
using Pulso.Core.Media;
using Pulso.Core.Spotify;

namespace Pulso.App.Views;

public partial class MainWindow : Window
{
    private readonly TaskbarPositioner _positioner = new();

    public MainWindow()
    {
        InitializeComponent();
        var media = new SmtcMediaSessionService();
        var favorites = new SpotifyFavoriteService();
        var viewModel = new PlayerViewModel(media, favorites);
        DataContext = viewModel;

        SourceInitialized += OnSourceInitialized;
        Loaded += async (_, _) =>
        {
            await viewModel.InitializeAsync();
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
        timer.Tick += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (_positioner.IsExclusiveFullscreenLikely())
                NativeMethods.HideWindow(hwnd);
            else
            {
                _positioner.Position(hwnd);
                NativeMethods.ShowWithoutActivation(hwnd);
            }
        };
        timer.Start();
    }
}
