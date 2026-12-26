using Pulso.Core.Models;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Pulso.Core.Media;

/// <summary>
/// Implementación de <see cref="IMediaSessionService"/> basada en Windows SMTC
/// (Global System Media Transport Controls) para leer metadatos y controlar Spotify localmente.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Detectar y suscribirse automáticamente a la sesión activa de Spotify en Windows.</item>
///   <item>Notificar cambios de estado (<see cref="StateChanged"/>) y de canción, incluyendo la descarga de la carátula en bytes (<see cref="TrackChanged"/>).</item>
///   <item>Ejecutar los controles de reproducción (play/pause, anterior y siguiente) sin consumir la API web de Spotify.</item>
///   <item>Liberar las suscripciones a eventos de Windows al invocar <see cref="Dispose"/>.</item>
/// </list>
/// </remarks>
public sealed class SmtcMediaSessionService : IMediaSessionService, IDisposable
{
    private readonly object _sync = new();
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _spotifySession;

    public event EventHandler<TrackInfo?>? TrackChanged;
    public event EventHandler<PlayerState>? StateChanged;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _manager.SessionsChanged += OnSessionsChanged;
        await SelectSpotifySessionAsync();
    }

    public async Task PlayPauseAsync()
    {
        if (_spotifySession is null) return;
        await _spotifySession.TryTogglePlayPauseAsync();
    }

    public async Task PreviousAsync()
    {
        if (_spotifySession is null) return;
        await _spotifySession.TrySkipPreviousAsync();
    }

    public async Task NextAsync()
    {
        if (_spotifySession is null) return;
        await _spotifySession.TrySkipNextAsync();
    }

    private async void OnSessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
        => await SelectSpotifySessionAsync();

    private async Task SelectSpotifySessionAsync()
    {
        lock (_sync)
        {
            if (_spotifySession is not null)
            {
                _spotifySession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                _spotifySession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            }
        }

        _spotifySession = _manager?.GetSessions()
            .FirstOrDefault(session => MediaSessionMapper.IsSpotifySession(session.SourceAppUserModelId));

        if (_spotifySession is null)
        {
            StateChanged?.Invoke(this, PlayerState.Disabled);
            TrackChanged?.Invoke(this, null);
            return;
        }

        _spotifySession.MediaPropertiesChanged += OnMediaPropertiesChanged;
        _spotifySession.PlaybackInfoChanged += OnPlaybackInfoChanged;
        await RefreshAsync();
    }

    private async void OnMediaPropertiesChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args)
        => await RefreshAsync();

    private async void OnPlaybackInfoChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args)
        => await RefreshAsync();

    private async Task RefreshAsync()
    {
        if (_spotifySession is null) return;

        var status = _spotifySession.GetPlaybackInfo().PlaybackStatus;
        StateChanged?.Invoke(this, MediaSessionMapper.MapPlaybackStatus(status));

        var properties = await _spotifySession.TryGetMediaPropertiesAsync();
        byte[]? artwork = null;
        if (properties.Thumbnail is not null)
        {
            try
            {
                using var stream = await properties.Thumbnail.OpenReadAsync();
                if (stream.Size > 0 && stream.Size <= uint.MaxValue)
                {
                    using var reader = new DataReader(stream);
                    await reader.LoadAsync((uint)stream.Size);
                    artwork = new byte[(int)stream.Size];
                    reader.ReadBytes(artwork);
                }
            }
            catch
            {
                artwork = null;
            }
        }

        TrackChanged?.Invoke(this, new TrackInfo
        {
            Title = string.IsNullOrWhiteSpace(properties.Title) ? "Sin título" : properties.Title,
            Artist = string.IsNullOrWhiteSpace(properties.Artist) ? "Spotify" : properties.Artist,
            Artwork = artwork
        });
    }

    public void Dispose()
    {
        if (_manager is not null)
            _manager.SessionsChanged -= OnSessionsChanged;
        if (_spotifySession is not null)
        {
            _spotifySession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
            _spotifySession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
        }
    }
}
