using System.Security.Cryptography;
using System.Text;

namespace Pulso.Core.Spotify;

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
