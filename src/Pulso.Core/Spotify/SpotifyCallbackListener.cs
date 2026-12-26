using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Pulso.Core.Spotify;

/// <summary>
/// Servidor TCP/HTTP local temporal utilizado durante el flujo OAuth para capturar
/// la redirección (callback) de Spotify en <c>127.0.0.1</c>.
/// </summary>
/// <remarks>
/// Espera una única petición <c>GET</c> con el código de autorización, devuelve una
/// página HTML de confirmación al navegador y libera el puerto al finalizar.
/// </remarks>
internal sealed class SpotifyCallbackListener : IDisposable
{
    private readonly TcpListener _listener;

    public SpotifyCallbackListener(int port)
    {
        _listener = new TcpListener(IPAddress.Loopback, port);
    }

    public void Start() => _listener.Start();

    public async Task<Uri> WaitForCallbackAsync(
        Uri callbackUri,
        CancellationToken cancellationToken)
    {
        using var client = await _listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);

        var requestLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(requestLine))
            throw new InvalidOperationException("The Spotify callback request was empty.");

        var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || parts[0] != "GET")
            throw new InvalidOperationException("The Spotify callback must use GET.");

        while (await reader.ReadLineAsync(cancellationToken) is { Length: > 0 })
        {
        }

        var callback = new Uri(callbackUri.GetLeftPart(UriPartial.Authority) + parts[1]);
        await WriteResponseAsync(stream, cancellationToken);
        return callback;
    }

    private static async Task WriteResponseAsync(
        NetworkStream stream,
        CancellationToken cancellationToken)
    {
        var body = Encoding.UTF8.GetBytes(
            "<!doctype html><html><body><h1>Pulso autorizado</h1>" +
            "<p>Puedes cerrar esta ventana.</p></body></html>");
        var headers = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\n" +
            "Content-Type: text/html; charset=utf-8\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            "Connection: close\r\n\r\n");

        await stream.WriteAsync(headers, cancellationToken);
        await stream.WriteAsync(body, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public void Dispose() => _listener.Stop();
}
