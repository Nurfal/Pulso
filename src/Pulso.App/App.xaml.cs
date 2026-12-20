using System.Windows;
using System.Net.Http;
using System.Drawing;
using Forms = System.Windows.Forms;
using Pulso.App.Native;
using Pulso.App.ViewModels;
using Pulso.App.Views;
using Pulso.Core.Media;
using Pulso.Core.Spotify;
using Pulso.Core.Logging;
using Pulso.Core.Audio;

namespace Pulso.App;

public partial class App : System.Windows.Application
{
    private const string SpotifyClientId = "b1556e5378f74aa5ad3921334d9351a6";
    private readonly List<MainWindow> _windows = [];
    private SmtcMediaSessionService? _media;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ContextMenuStrip? _contextMenu;
    private Icon? _trayIcon;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CreateTrayIcon();

        var taskbars = NativeMethods.EnumerateTaskbarWindows();
        if (taskbars.Count == 0)
        {
            Shutdown();
            return;
        }

        _media = new SmtcMediaSessionService();
        var logger = new FileLoggingService();
        var oauth = new SpotifyOAuthService(SpotifyClientId);
        var spotifyHttpClient = new HttpClient();
        var viewModel = new PlayerViewModel(
            _media,
            new SpotifyFavoriteService(oauth, spotifyHttpClient, logger),
            new SpotifyVolumeService(
                new SpotifyWebApiVolumeProvider(oauth, spotifyHttpClient)),
            logger);

        foreach (var taskbar in taskbars)
        {
            var window = new MainWindow(viewModel, taskbar);
            _windows.Add(window);
            window.Show();
        }

        MainWindow = _windows[0];
        await viewModel.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _media?.Dispose();
        _notifyIcon?.Dispose();
        _contextMenu?.Dispose();
        _trayIcon?.Dispose();
        base.OnExit(e);
    }

    private void CreateTrayIcon()
    {
        var exitItem = new Forms.ToolStripMenuItem("Cerrar Pulso");
        exitItem.Click += (_, _) => Shutdown();

        _contextMenu = new Forms.ContextMenuStrip();
        _contextMenu.Items.Add(exitItem);

        _trayIcon = CreateTrayIconFromIco();
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Pulso",
            Visible = true,
            ContextMenuStrip = _contextMenu
        };
    }

    private static Icon CreateTrayIconFromIco()
    {
        using var stream = typeof(App).Assembly
            .GetManifestResourceStream("Pulso.icon.ico")
            ?? throw new InvalidOperationException(
                "The embedded Pulso icon resource was not found.");
        return new Icon(stream);
    }
}
