using System.Windows;
using System.Windows.Controls;

namespace Pulso.App.Controls;

/// <summary>
/// Botón personalizado para los controles del reproductor (obsoleto / sin uso).
/// </summary>
/// <remarks>
/// TODO: Eliminar este archivo. Las vistas utilizan <c>Button</c> estándar con el estilo
/// <c>PlayerButtonStyle</c> definido en <c>PulsoTheme.xaml</c>, por lo que esta clase no se
/// instancia en ningún sitio. (No eliminar <c>PlayerButtonStyle</c>).
/// </remarks>
public sealed class PlayerButton : System.Windows.Controls.Button
{
    static PlayerButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PlayerButton),
            new FrameworkPropertyMetadata(typeof(PlayerButton)));
    }
}
