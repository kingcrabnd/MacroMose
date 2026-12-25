using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using MacroMose.App.Core.Models;
using MacroMose.App.Interop;
using MacroMose.App.Services;

namespace MacroMose.App.Views;

/// <summary>
/// Full-screen transparent, click-through topmost overlay window that renders the screen crosshair.
/// </summary>
public partial class CrosshairOverlayWindow : Window
{
    private CrosshairSettings _current = new();

    public CrosshairOverlayWindow()
    {
        InitializeComponent();

        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        Left = 0;
        Top = 0;

        Loaded += (_, _) => Redraw();
        SizeChanged += (_, _) => Redraw();
        SourceInitialized += OnSourceInitialized;
    }

    public void UpdateSettings(CrosshairSettings settings)
    {
        _current = settings.Clone();
        Redraw();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        nint hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
        exStyle |= NativeMethods.WS_EX_TRANSPARENT
                   | NativeMethods.WS_EX_LAYERED
                   | NativeMethods.WS_EX_TOOLWINDOW
                   | NativeMethods.WS_EX_NOACTIVATE;

        _ = NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle);
    }

    private void Redraw()
    {
        // Convert physical pixel offsets into WPF DIPs so (OffsetX, OffsetY) matches macro X/Y 1-to-1 at any DPI scale.
        double scaleX = 1.0;
        double scaleY = 1.0;
        if (PresentationSource.FromVisual(this)?.CompositionTarget is { } target)
        {
            Matrix m = target.TransformFromDevice;
            scaleX = m.M11;
            scaleY = m.M22;
        }

        CrosshairRenderer.Draw(
            DrawingCanvas,
            _current.Shape,
            _current.Size,
            _current.ColorHex,
            _current.OffsetX * scaleX,
            _current.OffsetY * scaleY);
    }
}
