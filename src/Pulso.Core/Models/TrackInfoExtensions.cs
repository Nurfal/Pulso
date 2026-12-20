namespace Pulso.Core.Models;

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
