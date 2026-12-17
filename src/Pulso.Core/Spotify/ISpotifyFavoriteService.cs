using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

public interface ISpotifyFavoriteService
{
    bool IsAuthenticated { get; }
    Task AuthenticateAsync(CancellationToken cancellationToken = default);
    Task<bool> IsFavoriteAsync(TrackInfo track, CancellationToken cancellationToken = default);
    Task<bool> ToggleFavoriteAsync(TrackInfo track, CancellationToken cancellationToken = default);
}
