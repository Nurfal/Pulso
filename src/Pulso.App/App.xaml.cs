using System.Windows;
using Forms = System.Windows.Forms;
using Pulso.App.Native;
using Pulso.App.ViewModels;
using Pulso.App.Views;
using Pulso.Core.Media;
using Pulso.Core.Spotify;

namespace Pulso.App;

public partial class App : System.Windows.Application
{
    private readonly List<MainWindow> _windows = [];
    private SmtcMediaSessionService? _media;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ContextMenuStrip? _contextMenu;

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
        var viewModel = new PlayerViewModel(_media, new SpotifyFavoriteService());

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
        base.OnExit(e);
    }

    private void CreateTrayIcon()
    {
        var exitItem = new Forms.ToolStripMenuItem("Cerrar Pulso");
        exitItem.Click += (_, _) => Shutdown();

        _contextMenu = new Forms.ContextMenuStrip();
        _contextMenu.Items.Add(exitItem);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.WinLogo,
            Text = "Pulso",
            Visible = true,
            ContextMenuStrip = _contextMenu
        };
    }
}
