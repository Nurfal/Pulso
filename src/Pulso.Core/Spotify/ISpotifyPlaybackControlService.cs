using Pulso.Core.Models;

namespace Pulso.Core.Spotify;

public interface ISpotifyPlaybackControlService
{
    Task<(bool Shuffle, RepeatMode Repeat)?> GetPlaybackModesAsync(CancellationToken ct = default);
    Task<bool> SetShuffleAsync(bool enabled, CancellationToken ct = default);
    Task<bool> SetRepeatAsync(RepeatMode mode, CancellationToken ct = default);
}
