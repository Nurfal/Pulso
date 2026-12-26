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

/// <summary>
/// Punto de entrada y orquestador principal de la aplicación Pulso.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Crear y gestionar el icono y el menú contextual de la bandeja del sistema (system tray).</item>
///   <item>Inicializar los servicios principales (SMTC, logging, OAuth, favoritos y volumen de Spotify) y el <see cref="PlayerViewModel"/> compartido.</item>
///   <item>Detectar las barras de tareas disponibles y crear una instancia de <see cref="MainWindow"/> para cada una.</item>
///   <item>Liberar los recursos (sesión de medios, icono y menú del tray) al cerrar la aplicación.</item>
/// </list>
/// </remarks>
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

    // TODO: añadir un archivo de recursos para permitir varios idiomas
    private void CreateTrayIcon()
    {
        var exitItem = new Forms.ToolStripMenuItem("Cerrar Pulso");
        var optionsItem = new Forms.ToolStripMenuItem("Opciones");
        exitItem.Click += (_, _) => Shutdown();
        // TODO: hacer ventana para opciones
        optionsItem.Click += (_, _) => { };

        _contextMenu = new Forms.ContextMenuStrip();
        _contextMenu.Items.Add(exitItem);
        _contextMenu.Items.Add(optionsItem);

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
