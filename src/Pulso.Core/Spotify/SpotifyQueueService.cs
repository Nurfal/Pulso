using System.Net.Http.Headers;
using Pulso.Core.Logging;
using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

/// <summary>
/// Servicio encargado de añadir pistas a la cola de reproducción del usuario
/// mediante la Web API de Spotify (<c>POST /v1/me/player/queue</c>).
/// </summary>
public sealed class SpotifyQueueService : ISpotifyQueueService
{
    private readonly ISpotifyOAuthService _oauth;
    private readonly HttpClient _httpClient;
    private readonly SpotifyTrackResolver _trackResolver;
    private readonly ILoggingService _logger;

    public SpotifyQueueService(
        ISpotifyOAuthService oauth,
        HttpClient httpClient,
        SpotifyTrackResolver trackResolver,
        ILoggingService logger)
    {
        ArgumentNullException.ThrowIfNull(oauth);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(trackResolver);
        ArgumentNullException.ThrowIfNull(logger);

        _oauth = oauth;
        _httpClient = httpClient;
        _trackResolver = trackResolver;
        _logger = logger;
    }

    public bool IsAuthenticated => _oauth.IsAuthenticated;

    public Task AuthenticateAsync(CancellationToken cancellationToken = default)
        => _oauth.AuthenticateAsync(cancellationToken);

    public async Task<bool> AddToQueueAsync(
        TrackInfo track,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (!track.IsResolvable())
        {
            _logger.LogWarning(
                $"Spotify track is not resolvable: {track.Artist} - {track.Title}");
            return false;
        }

        var accessToken = await _oauth.EnsureAccessTokenAsync(cancellationToken);
        var trackId = await _trackResolver.ResolveTrackIdOrFallbackAsync(
            track,
            accessToken,
            cancellationToken);
        if (trackId is null) return false;

        var trackUri = $"spotify:track:{trackId}";
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.spotify.com/v1/me/player/queue?uri={Uri.EscapeDataString(trackUri)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var details = string.IsNullOrWhiteSpace(body) ? "No response body." : body;
        throw new InvalidOperationException(
            $"Spotify queue request failed ({(int)response.StatusCode} {response.StatusCode}) " +
            $"at {request.RequestUri}: {details}");
    }
}