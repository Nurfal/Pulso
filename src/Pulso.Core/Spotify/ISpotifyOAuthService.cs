namespace Pulso.Core.Spotify;

public interface ISpotifyOAuthService
{
    bool IsAuthenticated { get; }
    Task AuthenticateAsync(CancellationToken cancellationToken = default);
    Task<string> EnsureAccessTokenAsync(CancellationToken cancellationToken = default);
}
