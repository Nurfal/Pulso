using Pulso.Core.Models;
using Pulso.Core.Logging;
using System.Text.Json;

namespace Pulso.Core.Spotify;

/// <summary>
/// Servicio encargado de consultar y alternar el estado de favorito de una pista
/// en la biblioteca del usuario mediante la Web API de Spotify.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Resolver el ID de Spotify de la canción actual usando caché local (<see cref="SpotifyTrackIdCache"/>) o búsqueda en <c>/v1/search</c>.</item>
///   <item>Consultar si la pista está guardada mediante <c>GET /v1/me/library/contains</c>.</item>
///   <item>Añadir o eliminar la pista de favoritos mediante <c>PUT</c> / <c>DELETE /v1/me/library</c>.</item>
///   <item>Registrar advertencias cuando una pista no es resoluble y detallar el cuerpo de error ante respuestas HTTP fallidas.</item>
/// </list>
/// </remarks>
public sealed class SpotifyFavoriteService : ISpotifyFavoriteService
{
    private readonly ISpotifyOAuthService _oauth;
    private readonly HttpClient _httpClient;
    private readonly ILoggingService _logger;
    private readonly SpotifyTrackIdCache _trackIdCache;
    private readonly SpotifyTrackResolver _trackResolver;

    public SpotifyFavoriteService(
        string clientId,
        ILoggingService? logger = null)
        : this(
            new SpotifyOAuthService(clientId),
            new HttpClient(),
            logger ?? new FileLoggingService())
    {
    }

    public SpotifyFavoriteService(
        ISpotifyOAuthService oauth,
        HttpClient httpClient,
        ILoggingService? logger = null,
        SpotifyTrackIdCache? trackIdCache = null,
        SpotifyTrackResolver? trackResolver = null)
    {
        ArgumentNullException.ThrowIfNull(oauth);
        ArgumentNullException.ThrowIfNull(httpClient);
        _oauth = oauth;
        _httpClient = httpClient;
        _logger = logger ?? new FileLoggingService();
        _trackIdCache = trackIdCache ?? new SpotifyTrackIdCache();
        _trackResolver = trackResolver ?? new SpotifyTrackResolver(
            _httpClient,
            _logger,
            _trackIdCache);
    }

    public bool IsAuthenticated => _oauth.IsAuthenticated;

    public Task AuthenticateAsync(CancellationToken cancellationToken = default)
        => _oauth.AuthenticateAsync(cancellationToken);

    public async Task<bool> IsFavoriteAsync(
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
        using var request = CreateRequest(
            HttpMethod.Get,
            $"https://api.spotify.com/v1/me/library/contains" +
            $"?uris={Uri.EscapeDataString(trackUri)}",
            accessToken);
        using var response = await SendWithErrorDetailsAsync(
            request,
            cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        var values = document.RootElement;
        return values.GetArrayLength() > 0 && values[0].GetBoolean();
    }

    public async Task<bool> ToggleFavoriteAsync(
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
        var isFavorite = await IsFavoriteWithTokenAsync(
            trackUri,
            accessToken,
            cancellationToken);

        var method = isFavorite ? HttpMethod.Delete : HttpMethod.Put;
        using var request = CreateRequest(
            method,
            $"https://api.spotify.com/v1/me/library" +
            $"?uris={Uri.EscapeDataString(trackUri)}",
            accessToken);
        using var response = await SendWithErrorDetailsAsync(
            request,
            cancellationToken);
        return !isFavorite;
    }

    private async Task<bool> IsFavoriteWithTokenAsync(
        string trackUri,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"https://api.spotify.com/v1/me/library/contains" +
            $"?uris={Uri.EscapeDataString(trackUri)}",
            accessToken);
        using var response = await SendWithErrorDetailsAsync(
            request,
            cancellationToken);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        var values = document.RootElement;
        return values.GetArrayLength() > 0 && values[0].GetBoolean();
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string uri,
        string accessToken)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }

    private async Task<HttpResponseMessage> SendWithErrorDetailsAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return response;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var details = string.IsNullOrWhiteSpace(body) ? "No response body." : body;
        var statusCode = (int)response.StatusCode;
        var statusText = response.StatusCode.ToString();
        response.Dispose();
        throw new InvalidOperationException(
            $"Spotify request failed ({statusCode} {statusText}) " +
            $"at {request.RequestUri}: {details}");
    }
}
