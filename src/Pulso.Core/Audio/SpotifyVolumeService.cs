namespace Pulso.Core.Audio;

/// <summary>
/// Servicio de volumen que actúa como capa intermedia entre la interfaz y el proveedor
/// de sesión (<see cref="ISpotifyVolumeSessionProvider"/>).
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Convertir el volumen entre la escala de la UI (0–100) y la escala normalizada del proveedor (0.0–1.0).</item>
///   <item>Asegurar que el valor enviado esté siempre dentro del rango válido mediante <see cref="Math.Clamp(float, float, float)"/>.</item>
///   <item>Devolver <see cref="SpotifyVolumeState.Unavailable"/> cuando el proveedor no tiene un volumen disponible.</item>
/// </list>
/// </remarks>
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
