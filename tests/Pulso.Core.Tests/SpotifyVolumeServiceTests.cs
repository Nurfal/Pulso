using Pulso.Core.Audio;
using Xunit;

namespace Pulso.Core.Tests;

public class SpotifyVolumeServiceTests
{
    [Fact]
    public async Task ReturnsAvailableVolumeFromSpotifySession()
    {
        var service = new SpotifyVolumeService(
            new StubProvider { Volume = 0.65f });

        var state = await service.GetVolumeAsync();

        Assert.True(state.IsAvailable);
        Assert.Equal(65, state.Volume);
    }

    [Fact]
    public async Task ReturnsUnavailableWhenSpotifySessionDoesNotExist()
    {
        var service = new SpotifyVolumeService(new StubProvider());

        var state = await service.GetVolumeAsync();

        Assert.False(state.IsAvailable);
        Assert.Equal(0, state.Volume);
    }

    [Fact]
    public async Task ConvertsUiPercentageToSessionVolume()
    {
        var provider = new StubProvider();
        var service = new SpotifyVolumeService(provider);

        await service.SetVolumeAsync(42);

        Assert.Equal(0.42f, provider.SetValue!.Value, 3);
    }

    private sealed class StubProvider : ISpotifyVolumeSessionProvider
    {
        public float? Volume { get; init; }
        public float? SetValue { get; private set; }

        public Task<float?> GetVolumeAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult(Volume);

        public Task SetVolumeAsync(
            float volume,
            CancellationToken cancellationToken = default)
        {
            SetValue = volume;
            return Task.CompletedTask;
        }
    }
}
