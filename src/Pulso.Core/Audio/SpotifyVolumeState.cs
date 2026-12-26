namespace Pulso.Core.Audio;

/// <summary>
/// Representa el estado actual del volumen de Spotify (modelo inmutable de datos).
/// </summary>
/// <param name="Volume">Nivel de volumen actual en escala de 0 a 100.</param>
/// <param name="IsAvailable">Indica si el control de volumen está disponible en el dispositivo activo.</param>
public sealed record SpotifyVolumeState(float Volume, bool IsAvailable)
{
    public static SpotifyVolumeState Unavailable
        => new(0, false);
}
