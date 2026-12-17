namespace Pulso.Core.Spotify;

public interface ISpotifyTokenStore
{
    SpotifyTokenData? Load();
    void Save(SpotifyTokenData token);
    void Clear();
}
