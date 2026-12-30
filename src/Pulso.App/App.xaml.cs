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
using Pulso.Core.Settings;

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
    private SettingsWindow? _settingsWindow;
    private HttpClient? _spotifyHttpClient;
    private SmtcMediaSessionService? _media;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ContextMenuStrip? _contextMenu;
    private Icon? _trayIcon;
    private ISettingsService? _settingsService;
    private PulsoSettings _settings = new();
    private PlayerViewModel? _viewModel;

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

        _settingsService = new SettingsService();
        _settings = _settingsService.Load();
        _media = new SmtcMediaSessionService();
        var logger = new FileLoggingService();
        var oauth = new SpotifyOAuthService(SpotifyClientId);
        _spotifyHttpClient = new HttpClient();
        var trackIdCache = new SpotifyTrackIdCache();
        var trackResolver = new SpotifyTrackResolver(
            _spotifyHttpClient,
            logger,
            trackIdCache);

        _viewModel = new PlayerViewModel(
            _media,
            new SpotifyFavoriteService(
                oauth,
                _spotifyHttpClient,
                logger,
                trackIdCache,
                trackResolver),
            new SpotifyQueueService(
                oauth,
                _spotifyHttpClient,
                trackResolver,
                logger),
            new SpotifyVolumeService(
                new SpotifyWebApiVolumeProvider(oauth, _spotifyHttpClient)),
            new SpotifyPlaybackControlService(_spotifyHttpClient, oauth),
            logger);

        foreach (var taskbar in taskbars)
        {
            var window = new MainWindow(_viewModel, taskbar);
            _windows.Add(window);
            window.Show();
        }

        ApplyTaskbarTarget(_settings.TaskbarTarget);
        if (_windows.Count > 0)
            MainWindow = _windows[0];

        _viewModel.ShowQueueButton = _settings.ShowQueueButton;
        _viewModel.ShowShuffleButton = _settings.ShowShuffleButton;
        _viewModel.ShowRepeatButton = _settings.ShowRepeatButton;
        await _viewModel.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _media?.Dispose();
        _notifyIcon?.Dispose();
        _contextMenu?.Dispose();
        _trayIcon?.Dispose();
        _spotifyHttpClient?.Dispose();
        base.OnExit(e);
    }

    // TODO: añadir un archivo de recursos para permitir varios idiomas
    private void CreateTrayIcon()
    {
        var optionsItem = new Forms.ToolStripMenuItem("Opciones");
        var exitItem = new Forms.ToolStripMenuItem("Cerrar Pulso");
        optionsItem.Click += (_, _) => ShowSettingsWindow();
        exitItem.Click += (_, _) => Shutdown();

        _contextMenu = new Forms.ContextMenuStrip();
        _contextMenu.Items.Add(optionsItem);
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

    private void ShowSettingsWindow()
    {
        if (_settingsWindow is not null)
            {
                _settingsWindow.Activate();
                return;
            }

            if (_settingsService is null || _viewModel is null)
                return;

            _settingsWindow = new SettingsWindow(
                _settingsService,
                _settings,
                ApplyTaskbarTarget,
                settings =>
                {
                    _viewModel.ShowQueueButton = settings.ShowQueueButton;
                    _viewModel.ShowShuffleButton = settings.ShowShuffleButton;
                    _viewModel.ShowRepeatButton = settings.ShowRepeatButton;
                });
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
            _settingsWindow.Activate();
    }

    private void ApplyTaskbarTarget(TaskbarTarget target)
    {
        for (int i = 0; i < _windows.Count; i++)
        {
            bool shouldShow = target switch
            {
                TaskbarTarget.Primary => i == 0,
                TaskbarTarget.Secondary => i > 0,
                _ => true
            };

            _windows[i].SetEnabledBySettings(shouldShow);
        }
    }
}
