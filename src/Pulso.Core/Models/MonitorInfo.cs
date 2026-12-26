namespace Pulso.Core.Models;

/// <summary>
/// Modelo inmutable que representa la geometría e identificador de un monitor conectado.
/// </summary>
/// <param name="Handle">Handle nativo (HMONITOR) del monitor.</param>
/// <param name="Left">Coordenada X del borde izquierdo en píxeles.</param>
/// <param name="Top">Coordenada Y del borde superior en píxeles.</param>
/// <param name="Width">Ancho del monitor en píxeles.</param>
/// <param name="Height">Alto del monitor en píxeles.</param>
/// <param name="IsPrimary">Indica si es el monitor principal del sistema.</param>
public sealed record MonitorInfo(
    nint Handle,
    int Left,
    int Top,
    int Width,
    int Height,
    bool IsPrimary);
