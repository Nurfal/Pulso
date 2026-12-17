using System.Windows;
using System.Windows.Controls;

namespace Pulso.App.Controls;

public sealed class PlayerButton : Button
{
    static PlayerButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PlayerButton),
            new FrameworkPropertyMetadata(typeof(PlayerButton)));
    }
}
