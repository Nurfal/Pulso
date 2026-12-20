using System.Globalization;

namespace Pulso.Core.Logging;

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
