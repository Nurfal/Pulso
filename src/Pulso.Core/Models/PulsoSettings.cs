namespace Pulso.Core.Settings;

public enum TaskbarTarget
{
    All,
    Primary,
    Secondary
}

public sealed class PulsoSettings
{
    public TaskbarTarget TaskbarTarget { get; set; } = TaskbarTarget.All;
    public bool StartWithWindows { get; set; } = false;
}