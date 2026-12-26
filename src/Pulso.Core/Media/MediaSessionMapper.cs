using Windows.Media.Control;
using Pulso.Core.Models;

namespace Pulso.Core.Media;

/// <summary>
/// Utilidad de mapeo utilizada por <see cref="SmtcMediaSessionService"/> para filtrar
/// sesiones de Spotify y convertir estados de Windows SMTC a <see cref="PlayerState"/>.
/// </summary>
public static class MediaSessionMapper
{
    public static bool IsSpotifySession(string sourceAppUserModelId)
        => sourceAppUserModelId.Contains("Spotify", StringComparison.OrdinalIgnoreCase);

    public static PlayerState MapPlaybackStatus(GlobalSystemMediaTransportControlsSessionPlaybackStatus status)
        => status switch
        {
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing => PlayerState.Playing,
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused => PlayerState.Paused,
            _ => PlayerState.Disabled
        };
}
