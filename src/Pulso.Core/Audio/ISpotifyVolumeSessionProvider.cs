namespace Pulso.Core.Audio;

public interface ISpotifyVolumeSessionProvider
{
    Task<float?> GetVolumeAsync(CancellationToken cancellationToken = default);
    Task SetVolumeAsync(float volume, CancellationToken cancellationToken = default);
}
