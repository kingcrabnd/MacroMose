using System.Windows;
using System.Windows.Interop;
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

    private void Redraw() =>
        CrosshairRenderer.Draw(
            DrawingCanvas,
            _current.Shape,
            _current.Size,
            _current.ColorHex,
            _current.OffsetX,
            _current.OffsetY);
}
