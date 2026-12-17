using Pulso.Core.Models;

namespace Pulso.Core.Media;

public interface IMediaSessionService
{
    event EventHandler<TrackInfo?>? TrackChanged;
    event EventHandler<PlayerState>? StateChanged;
    Task StartAsync(CancellationToken cancellationToken = default);
    Task PlayPauseAsync();
    Task PreviousAsync();
    Task NextAsync();
}
