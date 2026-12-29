using Pulso.Core.Models;

namespace Pulso.Core.Settings;

public interface ISettingsService
{
    PulsoSettings Load();
    void Save(PulsoSettings settings);
}