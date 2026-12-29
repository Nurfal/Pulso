using System.Text.Json;
using Pulso.Core.Logging;
using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

public sealed class SpotifyTrackResolver
{
    private readonly HttpClient _httpClient;
    private readonly ILoggingService _logger;
    private readonly SpotifyTrackIdCache _trackIdCache;

    public SpotifyTrackResolver(
        HttpClient httpClient,
        ILoggingService logger,
        SpotifyTrackIdCache trackIdCache)
    {
        _httpClient = httpClient;
        _logger = logger;
        _trackIdCache = trackIdCache;
    }

    public async Task<string?> ResolveTrackIdOrFallbackAsync(
        TrackInfo track,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        if (!track.IsResolvable())
        {
            _logger.LogWarning($"Spotify track is not resolvable: {track.Artist} - {track.Title}");
            return null;
        }

        if (!string.IsNullOrWhiteSpace(track.SpotifyTrackId))
        {
            _trackIdCache.Store(track.GetCacheKey(), track.SpotifyTrackId);
            return track.SpotifyTrackId;
        }

        var cacheKey = track.GetCacheKey();
        if (_trackIdCache.TryGet(cacheKey, out var cachedTrackId))
            return cachedTrackId;

        var query = $"track:\"{track.Title}\" artist:\"{track.Artist}\"";
        var url =
            "https://api.spotify.com/v1/search" +
            $"?q={Uri.EscapeDataString(query)}" +
            "&type=track&limit=10";
        using var request = CreateRequest(HttpMethod.Get, url, accessToken);
        using var response = await SendWithErrorDetailsAsync(
            request,
            cancellationToken);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        var items = document.RootElement
            .GetProperty("tracks")
            .GetProperty("items");

        foreach (var item in items.EnumerateArray())
        {
            var title = item.GetProperty("name").GetString();
            var artists = item.GetProperty("artists")
                .EnumerateArray()
                .Select(artist => artist.GetProperty("name").GetString())
                .Where(name => !string.IsNullOrWhiteSpace(name));

            if (string.Equals(title, track.Title, StringComparison.OrdinalIgnoreCase) &&
                artists.Any(name =>
                    string.Equals(name, track.Artist, StringComparison.OrdinalIgnoreCase)))
            {
                var id = item.GetProperty("id").GetString();
                if (!string.IsNullOrWhiteSpace(id))
                {
                    _trackIdCache.Store(cacheKey, id);
                    return id;
                }
            }
        }

        _logger.LogWarning($"Could not resolve the Spotify track: {track.Artist} - {track.Title}");
        return null;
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