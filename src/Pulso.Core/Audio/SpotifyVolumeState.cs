namespace Pulso.Core.Audio;

public sealed record SpotifyVolumeState(float Volume, bool IsAvailable)
{
    public static SpotifyVolumeState Unavailable
        => new(0, false);
}
