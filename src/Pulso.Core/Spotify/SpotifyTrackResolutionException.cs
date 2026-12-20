namespace Pulso.Core.Spotify;

public sealed class SpotifyTrackResolutionException : Exception
{
    public SpotifyTrackResolutionException(string message)
        : base(message)
    {
    }
}
