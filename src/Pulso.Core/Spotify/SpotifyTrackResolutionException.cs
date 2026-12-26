namespace Pulso.Core.Spotify;

/// <summary>
/// Excepción lanzada cuando no es posible resolver el identificador de Spotify de una pista
/// a partir de sus metadatos (por no ser resoluble o no hallar coincidencia en la búsqueda).
/// </summary>
public sealed class SpotifyTrackResolutionException : Exception
{
    public SpotifyTrackResolutionException(string message)
        : base(message)
    {
    }
}
