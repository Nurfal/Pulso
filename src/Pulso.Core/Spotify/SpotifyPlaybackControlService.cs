using System.Net.Http.Headers;
using System.Text.Json;
using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

public sealed class SpotifyPlaybackControlService : ISpotifyPlaybackControlService
{
    private readonly HttpClient _httpClient;
    private readonly ISpotifyOAuthService _oauth;

    public SpotifyPlaybackControlService(HttpClient httpClient, ISpotifyOAuthService oauth)
    {
        _httpClient = httpClient;
        _oauth = oauth;
    }

    public async Task<(bool Shuffle, RepeatMode Repeat)?> GetPlaybackModesAsync(CancellationToken ct = default)
    {
        var token = await _oauth.EnsureAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return null;

        using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.spotify.com/v1/me/player");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var res = await _httpClient.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return null;

        var json = await res.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(json)) return null;

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var shuffle = root.TryGetProperty("shuffle_state", out var sh) && sh.GetBoolean();
        var repeatStr = root.TryGetProperty("repeat_state", out var rp) ? rp.GetString() : "off";

        var repeat = repeatStr switch
        {
            "context" => RepeatMode.Context,
            "track" => RepeatMode.Track,
            _ => RepeatMode.Off
        };

        return (shuffle, repeat);
    }

    public async Task<bool> SetShuffleAsync(bool enabled, CancellationToken ct = default)
    {
        var token = await _oauth.EnsureAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return false;

        var state = enabled ? "true" : "false";
        using var req = new HttpRequestMessage(HttpMethod.Put, $"https://api.spotify.com/v1/me/player/shuffle?state={state}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var res = await _httpClient.SendAsync(req, ct);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> SetRepeatAsync(RepeatMode mode, CancellationToken ct = default)
    {
        var token = await _oauth.EnsureAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return false;

        var state = mode switch
        {
            RepeatMode.Context => "context",
            RepeatMode.Track => "track",
            _ => "off"
        };

        using var req = new HttpRequestMessage(HttpMethod.Put, $"https://api.spotify.com/v1/me/player/repeat?state={state}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var res = await _httpClient.SendAsync(req, ct);
        return res.IsSuccessStatusCode;
    }
}
