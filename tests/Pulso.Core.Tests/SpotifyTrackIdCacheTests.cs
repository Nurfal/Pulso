using Pulso.Core.Spotify;
using Xunit;

namespace Pulso.Core.Tests;

public class SpotifyTrackIdCacheTests
{
    [Fact]
    public void StoresAndReturnsLastResolvedTrackId()
    {
        var cache = new SpotifyTrackIdCache();

        cache.Store("ARTIST|TRACK", "track-id");

        Assert.True(cache.TryGet("ARTIST|TRACK", out var trackId));
        Assert.Equal("track-id", trackId);
    }

    [Fact]
    public void DoesNotReturnATrackForAnotherKey()
    {
        var cache = new SpotifyTrackIdCache();
        cache.Store("ARTIST|TRACK", "track-id");

        Assert.False(cache.TryGet("OTHER|TRACK", out _));
    }
}
