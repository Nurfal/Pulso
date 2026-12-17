using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

public sealed class SpotifyFavoriteService : ISpotifyFavoriteService
{
    // TODO: Add your Spotify application Client ID to the secure configuration.
    // TODO: Implement Authorization Code with PKCE and redirect to http://127.0.0.1:<port>/callback.
    // Required scopes: user-library-read user-library-modify
    public bool IsAuthenticated => false;

    public Task<bool> IsFavoriteAsync(TrackInfo track, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    public Task<bool> ToggleFavoriteAsync(TrackInfo track, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
