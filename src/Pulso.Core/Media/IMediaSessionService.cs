using Pulso.Core.Models;

namespace Pulso.Core.Media;

/// <summary>
/// Contrato del servicio de sesión multimedia que consume <c>PlayerViewModel</c> para
/// recibir cambios de pista/estado y enviar comandos de reproducción.
/// </summary>
public interface IMediaSessionService
{
    event EventHandler<TrackInfo?>? TrackChanged;
    event EventHandler<PlayerState>? StateChanged;
    Task StartAsync(CancellationToken cancellationToken = default);
    Task PlayPauseAsync();
    Task PreviousAsync();
    Task NextAsync();
}
