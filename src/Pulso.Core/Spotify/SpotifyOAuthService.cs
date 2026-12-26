using System.Diagnostics;
using System.Text.Json;

namespace Pulso.Core.Spotify;

/// <summary>
/// Servicio encargado de gestionar el ciclo completo de autenticación OAuth 2.0 con PKCE
/// frente a la API de Spotify.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Verificar que la sesión cuente con los permisos (<c>RequiredScopes</c>) necesarios para biblioteca y reproducción.</item>
///   <item>Reutilizar el token de acceso vigente o renovarlo automáticamente mediante <c>refresh_token</c>.</item>
///   <item>Ejecutar el flujo interactivo en el navegador utilizando <see cref="SpotifyPkce"/> y <see cref="SpotifyCallbackListener"/> cuando no hay sesión válida.</item>
///   <item>Persistir los tokens actualizados en <see cref="ISpotifyTokenStore"/>.</item>
/// </list>
/// </remarks>
public sealed class SpotifyOAuthService : ISpotifyOAuthService
{
    private const string AuthorizationEndpoint = "https://accounts.spotify.com/authorize";
    private const string TokenEndpoint = "https://accounts.spotify.com/api/token";
    private static readonly Uri CallbackUri =
        new("http://127.0.0.1:47832/callback");
    private static readonly string[] RequiredScopes =
    [
        "user-library-read",
        "user-library-modify",
        "user-read-playback-state",
        "user-modify-playback-state"
    ];

    private readonly string _clientId;
    private readonly HttpClient _httpClient;
    private readonly ISpotifyTokenStore _tokenStore;
    private readonly Func<Uri, CancellationToken, Task> _openBrowser;
    private SpotifyTokenData? _token;

    public SpotifyOAuthService(string clientId)
        : this(
            clientId,
            new HttpClient(),
            new ProtectedSpotifyTokenStore(),
            OpenBrowserAsync)
    {
    }

    public SpotifyOAuthService(
        string clientId,
        HttpClient httpClient,
        ISpotifyTokenStore tokenStore,
        Func<Uri, CancellationToken, Task> openBrowser)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(tokenStore);
        ArgumentNullException.ThrowIfNull(openBrowser);

        _clientId = clientId;
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _openBrowser = openBrowser;
        _token = tokenStore.Load();
    }

    public bool IsAuthenticated =>
        _token is not null &&
        HasRequiredScopes(_token) &&
        (!string.IsNullOrWhiteSpace(_token.AccessToken) ||
         !string.IsNullOrWhiteSpace(_token.RefreshToken));

    public async Task AuthenticateAsync(CancellationToken cancellationToken = default)
    {
        if (_token is not null &&
            HasRequiredScopes(_token) &&
            _token.ExpiresAtUtc > DateTimeOffset.UtcNow &&
            !string.IsNullOrWhiteSpace(_token.AccessToken))
            return;

        if (_token is not null &&
            HasRequiredScopes(_token) &&
            !string.IsNullOrWhiteSpace(_token.RefreshToken))
        {
            await RefreshAsync(_token.RefreshToken, cancellationToken);
            return;
        }

        if (_token is not null)
        {
            _tokenStore.Clear();
            _token = null;
        }

        var pkce = SpotifyPkce.Generate();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));

        using var callback = new SpotifyCallbackListener(CallbackUri.Port);
        callback.Start();

        var authorizationUri = BuildAuthorizationUri(pkce);
        await _openBrowser(authorizationUri, timeout.Token);

        var callbackUri = await callback.WaitForCallbackAsync(
            CallbackUri,
            timeout.Token);
        var query = ParseQuery(callbackUri);

        if (query.TryGetValue("error", out var error))
            throw new InvalidOperationException(
                $"Spotify authorization failed: {error}");

        if (!query.TryGetValue("state", out var returnedState) ||
            returnedState != pkce.State)
            throw new InvalidOperationException("Spotify OAuth state validation failed.");

        if (!query.TryGetValue("code", out var code))
            throw new InvalidOperationException("Spotify did not return an authorization code.");

        await ExchangeCodeAsync(code, pkce.Verifier, timeout.Token);
    }

    public async Task<string> EnsureAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        if (_token is not null &&
            HasRequiredScopes(_token) &&
            _token.ExpiresAtUtc > DateTimeOffset.UtcNow &&
            !string.IsNullOrWhiteSpace(_token.AccessToken))
            return _token.AccessToken;

        if (_token is not null &&
            HasRequiredScopes(_token) &&
            !string.IsNullOrWhiteSpace(_token.RefreshToken))
        {
            await RefreshAsync(_token.RefreshToken, cancellationToken);
            return _token!.AccessToken;
        }

        await AuthenticateAsync(cancellationToken);
        return _token!.AccessToken;
    }

    private async Task ExchangeCodeAsync(
        string code,
        string codeVerifier,
        CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = CallbackUri.AbsoluteUri,
            ["client_id"] = _clientId,
            ["code_verifier"] = codeVerifier
        };

        await RequestTokenAsync(values, cancellationToken);
    }

    private async Task RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _clientId
        };

        await RequestTokenAsync(values, cancellationToken);
    }

    private async Task RequestTokenAsync(
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(values);
        using var response = await _httpClient.PostAsync(
            TokenEndpoint,
            content,
            cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var details = string.IsNullOrWhiteSpace(json)
                ? "No response body."
                : json;
            throw new InvalidOperationException(
                $"Spotify token request failed ({(int)response.StatusCode} " +
                $"{response.StatusCode}): {details}");
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var accessToken = root.GetProperty("access_token").GetString();
        if (string.IsNullOrWhiteSpace(accessToken))
            throw new InvalidOperationException("Spotify returned an empty access token.");

        var refreshToken = root.TryGetProperty("refresh_token", out var refresh)
            ? refresh.GetString()
            : _token?.RefreshToken;
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new InvalidOperationException("Spotify returned no refresh token.");

        var expiresIn = root.GetProperty("expires_in").GetInt32();
        var grantedScopes = root.TryGetProperty("scope", out var scope)
            ? scope.GetString()?.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            : _token?.GrantedScopes;

        _token = new SpotifyTokenData(
            accessToken,
            refreshToken,
            DateTimeOffset.UtcNow.AddSeconds(expiresIn))
        {
            GrantedScopes = grantedScopes ?? []
        };
        _tokenStore.Save(_token);
    }

    private Uri BuildAuthorizationUri(SpotifyPkce pkce)
    {
        var scope = string.Join(' ', RequiredScopes);
        var query =
            $"client_id={Uri.EscapeDataString(_clientId)}" +
            "&response_type=code" +
            $"&redirect_uri={Uri.EscapeDataString(CallbackUri.AbsoluteUri)}" +
            $"&code_challenge_method=S256" +
            $"&code_challenge={Uri.EscapeDataString(pkce.Challenge)}" +
            $"&state={Uri.EscapeDataString(pkce.State)}" +
            $"&scope={Uri.EscapeDataString(scope)}";
        return new Uri($"{AuthorizationEndpoint}?{query}");
    }

    private static Dictionary<string, string> ParseQuery(Uri uri)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var query = uri.Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            var key = separator < 0 ? pair : pair[..separator];
            var value = separator < 0 ? string.Empty : pair[(separator + 1)..];
            result[Uri.UnescapeDataString(key)] = Uri.UnescapeDataString(value);
        }
        return result;
    }

    private static bool HasRequiredScopes(SpotifyTokenData token)
    {
        var grantedScopes = token.GrantedScopes
            .ToHashSet(StringComparer.Ordinal);
        return RequiredScopes.All(grantedScopes.Contains);
    }

    private static Task OpenBrowserAsync(Uri uri, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var process = Process.Start(new ProcessStartInfo
        {
            FileName = uri.AbsoluteUri,
            UseShellExecute = true
        });
        if (process is null)
            throw new InvalidOperationException("Could not open the Spotify authorization browser.");
        return Task.CompletedTask;
    }
}
