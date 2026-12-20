namespace Pulso.Core.Audio;

public interface ISpotifyVolumeService
{
    Task<SpotifyVolumeState> GetVolumeAsync(CancellationToken cancellationToken = default);
    Task SetVolumeAsync(float volume, CancellationToken cancellationToken = default);
}
