using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

public interface ISpotifyQueueService
{
    bool IsAuthenticated { get; }
    Task AuthenticateAsync(CancellationToken cancellationToken = default);
    Task<bool> AddToQueueAsync(TrackInfo track, CancellationToken cancellationToken = default);
}