using System.Windows;
using System.Windows.Interop;
using Pulso.App.Native;

namespace Pulso.App.Views;

public partial class SecondaryOverlayWindow : Window
{
    public SecondaryOverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
            NativeMethods.ApplyToolWindowStyles(new WindowInteropHelper(this).Handle);
    }
}
