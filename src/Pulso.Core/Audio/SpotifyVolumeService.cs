namespace Pulso.Core.Audio;

public sealed class SpotifyVolumeService : ISpotifyVolumeService
{
    private readonly ISpotifyVolumeSessionProvider _provider;

    public SpotifyVolumeService(ISpotifyVolumeSessionProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _provider = provider;
    }

    public async Task<SpotifyVolumeState> GetVolumeAsync(
        CancellationToken cancellationToken = default)
    {
        var volume = await _provider.GetVolumeAsync(cancellationToken);
        return volume.HasValue
            ? new SpotifyVolumeState(volume.Value * 100, true)
            : SpotifyVolumeState.Unavailable;
    }

    public Task SetVolumeAsync(
        float volume,
        CancellationToken cancellationToken = default)
    {
        var normalized = Math.Clamp(volume, 0, 100) / 100;
        return _provider.SetVolumeAsync(normalized, cancellationToken);
    }
}
