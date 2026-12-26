namespace Pulso.Core.Spotify;

/// <summary>
/// Modelo inmutable que almacena las credenciales y metadatos de la sesión OAuth de Spotify.
/// </summary>
/// <param name="AccessToken">Token de acceso Bearer vigente para autenticar peticiones a la Web API.</param>
/// <param name="RefreshToken">Token utilizado para renovar el acceso sin repetir el inicio de sesión.</param>
/// <param name="ExpiresAtUtc">Fecha y hora en UTC en que expira el token de acceso.</param>
public sealed record SpotifyTokenData(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc)
{
    public string[] GrantedScopes { get; init; } = [];
}
