using System.Security.Cryptography;
using System.Text;

namespace Pulso.Core.Spotify;

/// <summary>
/// Modelo criptográfico inmutable que genera los parámetros PKCE (<c>Verifier</c>,
/// <c>Challenge</c> y <c>State</c>) para proteger el flujo OAuth 2.0 de Spotify.
/// </summary>
/// <param name="Verifier">Secreto aleatorio en Base64URL utilizado al intercambiar el código de autorización por el token.</param>
/// <param name="Challenge">Hash SHA-256 en Base64URL del verificador, enviado al iniciar la autorización.</param>
/// <param name="State">Token aleatorio para validar la integridad del callback y prevenir ataques CSRF.</param>
public sealed record SpotifyPkce(string Verifier, string Challenge, string State)
{
    public static SpotifyPkce Generate()
    {
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(64));
        var challenge = CreateChallenge(verifier);
        var state = Base64Url(RandomNumberGenerator.GetBytes(32));
        return new SpotifyPkce(verifier, challenge, state);
    }

    public static string CreateChallenge(string verifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(verifier);
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        return Base64Url(hash);
    }

    private static string Base64Url(byte[] value)
        => Convert.ToBase64String(value)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
