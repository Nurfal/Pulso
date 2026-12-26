using System.Windows;
using System.Windows.Interop;
using Pulso.App.Native;

namespace Pulso.App.Views;

/// <summary>
/// Ventana overlay secundaria sin uso actual en la aplicación.
/// </summary>
/// <remarks>
/// Solo aplica los estilos nativos de ventana flotante (<c>WS_EX_TOOLWINDOW</c> y <c>WS_EX_NOACTIVATE</c>)
/// al inicializarse el handle HWND. Actualmente <see cref="App"/> instancia <see cref="MainWindow"/>
/// para todas las barras de tareas (principal y secundarias).
/// </remarks>
public partial class SecondaryOverlayWindow : Window
{
    public SecondaryOverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
            NativeMethods.ApplyToolWindowStyles(new WindowInteropHelper(this).Handle);
    }
}
