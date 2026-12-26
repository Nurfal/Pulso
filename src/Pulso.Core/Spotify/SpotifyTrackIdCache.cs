using System.Collections.Concurrent;

namespace Pulso.Core.Spotify;

/// <summary>
/// Caché en memoria segura entre hilos que asocia claves de pista normalizadas
/// (<c>ARTISTA|TÍTULO</c>) con su identificador interno de Spotify.
/// </summary>
/// <remarks>
/// Utilizada por <see cref="SpotifyFavoriteService"/> para evitar búsquedas repetidas
/// en el endpoint <c>/v1/search</c> de la Web API de Spotify.
public sealed class SpotifyTrackIdCache
{
    private readonly ConcurrentDictionary<string, string> _values = new();

    public bool TryGet(string key, out string trackId)
        => _values.TryGetValue(key, out trackId!);

    public void Store(string key, string trackId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(trackId);
        _values[key] = trackId;
    }
}
