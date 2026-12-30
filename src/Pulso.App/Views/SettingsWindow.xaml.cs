using System.Windows;
using System.Windows.Input;
using Pulso.App.Native;
using Pulso.Core.Models;
using Pulso.Core.Settings;

namespace Pulso.App;

public partial class SettingsWindow : Window
{
    private readonly ISettingsService _settingsService;
    private readonly PulsoSettings _settings;
    private readonly Action<TaskbarTarget> _onTaskbarTargetChanged;
    private readonly Action<PulsoSettings> _onButtonsVisibilityChanged;
    private readonly StartupService _startupService = new();
    private bool _isInitializing = true;

    public SettingsWindow(
        ISettingsService settingsService,
        PulsoSettings settings,
        Action<TaskbarTarget> onTaskbarTargetChanged,
        Action<PulsoSettings> onButtonsVisibilityChanged)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _settings = settings;
        _onTaskbarTargetChanged = onTaskbarTargetChanged;
        _onButtonsVisibilityChanged = onButtonsVisibilityChanged;

        switch (_settings.TaskbarTarget)
        {
            case TaskbarTarget.Primary:
                PrimaryScreenRadio.IsChecked = true;
                break;
            case TaskbarTarget.Secondary:
                SecondaryScreenRadio.IsChecked = true;
                break;
            default:
                AllScreensRadio.IsChecked = true;
                break;
        }
        StartWithWindowsCheck.IsChecked = _settings.StartWithWindows;
        ShowQueueCheck.IsChecked = _settings.ShowQueueButton;
        ShowShuffleCheck.IsChecked = _settings.ShowShuffleButton;
        ShowRepeatCheck.IsChecked = _settings.ShowRepeatButton;
        _isInitializing = false;
    }

    private void TaskbarTarget_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;

        var target = PrimaryScreenRadio.IsChecked == true
            ? TaskbarTarget.Primary
            : SecondaryScreenRadio.IsChecked == true
                ? TaskbarTarget.Secondary
                : TaskbarTarget.All;

        _settings.TaskbarTarget = target;
        _settingsService.Save(_settings);
        _onTaskbarTargetChanged(target);
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void StartWithWindows_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;

        var enabled = StartWithWindowsCheck.IsChecked == true;
        _settings.StartWithWindows = enabled;
        _settingsService.Save(_settings);
        _startupService.SetEnabled(enabled);
    }
    private void ButtonVisibility_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;

        _settings.ShowQueueButton = ShowQueueCheck.IsChecked == true;
        _settings.ShowShuffleButton = ShowShuffleCheck.IsChecked == true;
        _settings.ShowRepeatButton = ShowRepeatCheck.IsChecked == true;
        _settingsService.Save(_settings);
        _onButtonsVisibilityChanged(_settings);
    }
}