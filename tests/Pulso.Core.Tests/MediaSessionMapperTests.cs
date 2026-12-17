using Pulso.Core.Media;
using Pulso.Core.Models;
using Windows.Media.Control;
using Xunit;

namespace Pulso.Core.Tests;

public class MediaSessionMapperTests
{
    [Theory]
    [InlineData("Spotify.exe", true)]
    [InlineData("SpotifyAB.SpotifyMusic", true)]
    [InlineData("Microsoft.ZuneMusic", false)]
    public void DetectsSpotifySessions(string sourceAppId, bool expected)
    {
        Assert.Equal(expected, MediaSessionMapper.IsSpotifySession(sourceAppId));
    }

    [Theory]
    [InlineData(GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing, PlayerState.Playing)]
    [InlineData(GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused, PlayerState.Paused)]
    [InlineData(GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped, PlayerState.Disabled)]
    public void MapsPlaybackStatus(
        GlobalSystemMediaTransportControlsSessionPlaybackStatus status,
        PlayerState expected)
    {
        Assert.Equal(expected, MediaSessionMapper.MapPlaybackStatus(status));
    }
}
