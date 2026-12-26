using System.Text.Json;
using Pulso.Core.Spotify;

namespace Pulso.Core.Audio;

/// <summary>
/// Proveedor de volumen que realiza las peticiones HTTP a la Web API de Spotify
/// para consultar y modificar el volumen del dispositivo activo.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Leer el volumen actual mediante <c>GET /v1/me/player</c> y devolverlo normalizado (0.0–1.0), o <c>null</c> si no hay sesión o dispositivo compatible.</item>
///   <item>Establecer el volumen mediante <c>PUT /v1/me/player/volume</c> convirtiendo el valor normalizado a porcentaje entero (0–100).</item>
///   <item>Adjuntar el token de acceso Bearer obtenido de <see cref="ISpotifyOAuthService"/> en cada petición.</item>
/// </list>
/// </remarks>
public sealed class SpotifyWebApiVolumeProvider : ISpotifyVolumeSessionProvider
{
    private readonly ISpotifyOAuthService _oauth;
    private readonly HttpClient _httpClient;

    public SpotifyWebApiVolumeProvider(
        ISpotifyOAuthService oauth,
        HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(oauth);
        ArgumentNullException.ThrowIfNull(httpClient);
        _oauth = oauth;
        _httpClient = httpClient;
    }

    public async Task<float?> GetVolumeAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_oauth.IsAuthenticated)
            return null;

        var accessToken = await _oauth.EnsureAccessTokenAsync(cancellationToken);
        using var request = CreateRequest(
            HttpMethod.Get,
            "https://api.spotify.com/v1/me/player",
            accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            return null;

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (!root.TryGetProperty("device", out var device) ||
            device.ValueKind == JsonValueKind.Null)
            return null;

        if (!device.TryGetProperty("supports_volume", out var supportsVolume) ||
            !supportsVolume.GetBoolean())
            return null;

        if (!device.TryGetProperty("volume_percent", out var volumePercent))
            return null;

        var percent = volumePercent.GetInt32();
        return Math.Clamp(percent, 0, 100) / 100f;
    }

    public async Task SetVolumeAsync(
        float volume,
        CancellationToken cancellationToken = default)
    {
        var accessToken = await _oauth.EnsureAccessTokenAsync(cancellationToken);
        var percent = (int)Math.Round(Math.Clamp(volume, 0, 1) * 100);
        var uri =
            "https://api.spotify.com/v1/me/player/volume" +
            $"?volume_percent={percent}";

        using var request = CreateRequest(HttpMethod.Put, uri, accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string uri,
        string accessToken)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                accessToken);
        return request;
    }
}
