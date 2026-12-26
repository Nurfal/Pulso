using System.Globalization;

namespace Pulso.Core.Logging;

/// <summary>
/// Implementación de <see cref="ILoggingService"/> que registra eventos, advertencias
/// y errores de la aplicación en un archivo de texto local.
/// </summary>
/// <remarks>
/// Se encarga de:
/// <list type="bullet">
///   <item>Escribir los registros en <c>%LOCALAPPDATA%\Pulso\pulso.log</c> por defecto (o en una ruta personalizada).</item>
///   <item>Formatear cada entrada con fecha/hora ISO 8601 y nivel de severidad (<c>INFO</c>, <c>WARN</c>, <c>ERROR</c>).</item>
///   <item>Garantizar escritura segura entre hilos mediante bloqueo (<c>lock</c>).</item>
/// </list>
/// </remarks>
public sealed class FileLoggingService : ILoggingService
{
    private readonly object _sync = new();
    private readonly string _path;

    public FileLoggingService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Pulso",
            "pulso.log"))
    {
    }

    public FileLoggingService(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public void LogInformation(string message) => Write("INFO", message);
    public void LogWarning(string message) => Write("WARN", message);

    public void LogError(string message, Exception? exception = null)
        => Write("ERROR", exception is null ? message : $"{message}{Environment.NewLine}{exception}");

    private void Write(string level, string message)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var line =
            $"[{DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture)}] " +
            $"{level}: {message}{Environment.NewLine}";

        lock (_sync)
            File.AppendAllText(_path, line);
    }
}
