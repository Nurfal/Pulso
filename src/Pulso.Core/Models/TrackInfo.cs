namespace Pulso.Core.Models;

public sealed class TrackInfo
{
    public string Title { get; init; } = "Sin reproducción";
    public string Artist { get; init; } = "Spotify";
    public byte[]? Artwork { get; init; }
    public string? SpotifyTrackId { get; init; }
}
