using System.Security.Cryptography;
using System.Text.Json;

namespace Pulso.Core.Spotify;

/// <summary>
/// Implementación de <see cref="ISpotifyTokenStore"/> que persiste los tokens OAuth
/// de Spotify cifrados en disco mediante DPAPI de Windows.
/// </summary>
/// <remarks>
/// Almacena los datos serializados en JSON dentro de <c>%LOCALAPPDATA%\Pulso\spotify-token.dat</c>
/// utilizando el ámbito <see cref="DataProtectionScope.CurrentUser"/> para proteger las credenciales.
/// </remarks>
public sealed class ProtectedSpotifyTokenStore : ISpotifyTokenStore
{
    private readonly string _path;

    public ProtectedSpotifyTokenStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Pulso",
            "spotify-token.dat"))
    {
    }

    public ProtectedSpotifyTokenStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public SpotifyTokenData? Load()
    {
        if (!File.Exists(_path)) return null;

        var protectedBytes = File.ReadAllBytes(_path);
        var jsonBytes = ProtectedData.Unprotect(
            protectedBytes,
            null,
            DataProtectionScope.CurrentUser);
        var json = System.Text.Encoding.UTF8.GetString(jsonBytes);
        return JsonSerializer.Deserialize<SpotifyTokenData>(json);
    }

    public void Save(SpotifyTokenData token)
    {
        ArgumentNullException.ThrowIfNull(token);
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(token);
        var protectedBytes = ProtectedData.Protect(
            jsonBytes,
            null,
            DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_path, protectedBytes);
    }

    public void Clear()
    {
        if (File.Exists(_path))
            File.Delete(_path);
    }
}
