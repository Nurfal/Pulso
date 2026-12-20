namespace Pulso.Core.Spotify;

public sealed record SpotifyTokenData(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc)
{
    public string[] GrantedScopes { get; init; } = [];
}
