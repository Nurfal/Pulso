using System.Windows;
using System.IO;
using System.Drawing;
using Forms = System.Windows.Forms;
using Pulso.App.Native;
using Pulso.App.ViewModels;
using Pulso.App.Views;
using Pulso.Core.Media;
using Pulso.Core.Spotify;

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
        var viewModel = new PlayerViewModel(
            _media,
            new SpotifyFavoriteService(SpotifyClientId));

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

        _trayIcon = CreateTrayIconFromPng();
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Pulso",
            Visible = true,
            ContextMenuStrip = _contextMenu
        };
    }

    private static Icon CreateTrayIconFromPng()
    {
        var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "icon.png");
        using var source = new Bitmap(iconPath);
        using var resized = new Bitmap(source, new System.Drawing.Size(32, 32));
        return Icon.FromHandle(resized.GetHicon());
    }
}
