using Pulso.Core.Models;
using System.Text.Json;

namespace Pulso.Core.Spotify;

public sealed class SpotifyFavoriteService : ISpotifyFavoriteService
{
    private readonly ISpotifyOAuthService _oauth;
    private readonly HttpClient _httpClient;

    public SpotifyFavoriteService(string clientId)
        : this(new SpotifyOAuthService(clientId), new HttpClient())
    {
    }

    public SpotifyFavoriteService(
        ISpotifyOAuthService oauth,
        HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(oauth);
        ArgumentNullException.ThrowIfNull(httpClient);
        _oauth = oauth;
        _httpClient = httpClient;
    }

    public bool IsAuthenticated => _oauth.IsAuthenticated;

    public Task AuthenticateAsync(CancellationToken cancellationToken = default)
        => _oauth.AuthenticateAsync(cancellationToken);

    public async Task<bool> IsFavoriteAsync(
        TrackInfo track,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(track);
        var accessToken = await _oauth.EnsureAccessTokenAsync(cancellationToken);
        var trackId = await ResolveTrackIdAsync(track, accessToken, cancellationToken);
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
        var accessToken = await _oauth.EnsureAccessTokenAsync(cancellationToken);
        var trackId = await ResolveTrackIdAsync(track, accessToken, cancellationToken);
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

    private async Task<string> ResolveTrackIdAsync(
        TrackInfo track,
        string accessToken,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(track.SpotifyTrackId))
            return track.SpotifyTrackId;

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
                    return id;
            }
        }

        throw new InvalidOperationException(
            $"Could not resolve the Spotify track: {track.Artist} - {track.Title}");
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
