namespace Pulso.Core.Models;

/// <summary>
/// Representa los metadatos de la pista actual obtenida desde la sesión multimedia (SMTC).
/// </summary>
public sealed class TrackInfo
{
    public string Title { get; init; } = "Sin reproducción";
    public string Artist { get; init; } = "Spotify";
    public byte[]? Artwork { get; init; }
    public string? SpotifyTrackId { get; init; }
}
