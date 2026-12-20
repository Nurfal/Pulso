using Pulso.Core.Models;
using Xunit;

namespace Pulso.Core.Tests;

public class TrackInfoResolutionTests
{
    [Theory]
    [InlineData("A continuación", "DJ Fabi")]
    [InlineData("Siguiente", "DJ Fabi")]
    [InlineData("Advertisement", "Spotify")]
    [InlineData("Sin título", "Artist")]
    [InlineData("", "Artist")]
    [InlineData("Track", "")]
    public void RejectsInvalidOrTransitionTracks(string title, string artist)
    {
        var track = new TrackInfo { Title = title, Artist = artist };

        Assert.False(track.IsResolvable());
    }

    [Fact]
    public void AcceptsNormalSpotifyTrack()
    {
        var track = new TrackInfo { Title = "Movements", Artist = "Pham" };

        Assert.True(track.IsResolvable());
    }
}
