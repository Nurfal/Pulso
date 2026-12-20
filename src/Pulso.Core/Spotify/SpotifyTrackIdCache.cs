using System.Collections.Concurrent;

namespace Pulso.Core.Spotify;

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
