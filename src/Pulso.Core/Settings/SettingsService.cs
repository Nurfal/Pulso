using System.Text.Json;

namespace Pulso.Core.Settings;

public sealed class SettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public SettingsService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Pulso");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "settings.json");
    }

    public PulsoSettings Load()
    {
        if (!File.Exists(_filePath))
            return new PulsoSettings();

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<PulsoSettings>(json, JsonOptions)
                ?? new PulsoSettings();
        }
        catch
        {
            // Si el JSON está corrupto, arrancamos con valores por defecto sin romper la app
            return new PulsoSettings();
        }
    }

    public void Save(PulsoSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_filePath, json);
    }
}