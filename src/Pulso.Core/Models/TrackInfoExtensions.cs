namespace Pulso.Core.Models;

/// <summary>
/// Métodos de extensión auxiliares para validar y generar claves de caché de <see cref="TrackInfo"/>.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Filtrar con <see cref="IsResolvable"/> anuncios, transiciones o metadatos genéricos para evitar peticiones inútiles a la API de Spotify.</item>
///   <item>Generar con <see cref="GetCacheKey"/> una clave normalizada (<c>ARTISTA|TÍTULO</c>) para la caché de IDs de canciones.</item>
/// </list>
/// </remarks>
public static class TrackInfoExtensions
{
    private static readonly string[] TransitionTitles =
    [
        "A continuación",
        "Ad",
        "Advertisement",
        "Anuncio",
        "Intro",
        "Jingle",
        "Next",
        "Outro",
        "Siguiente",
        "Transition"
    ];

    public static bool IsResolvable(this TrackInfo? track)
    {
        if (track is null ||
            string.IsNullOrWhiteSpace(track.Title) ||
            string.IsNullOrWhiteSpace(track.Artist))
            return false;

        if (string.Equals(track.Title, "Sin título", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(track.Artist, "Spotify", StringComparison.OrdinalIgnoreCase))
            return false;

        return !TransitionTitles.Any(title =>
            string.Equals(track.Title.Trim(), title, StringComparison.OrdinalIgnoreCase));
    }

    public static string GetCacheKey(this TrackInfo track)
        => $"{track.Artist.Trim().ToUpperInvariant()}|{track.Title.Trim().ToUpperInvariant()}";
}
