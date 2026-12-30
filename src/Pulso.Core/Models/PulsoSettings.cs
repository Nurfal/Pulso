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
    public bool ShowQueueButton { get; set; } = true;
    public bool ShowShuffleButton { get; set; } = true;
    public bool ShowRepeatButton { get; set; } = true;
}