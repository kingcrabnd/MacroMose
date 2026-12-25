using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MacroMose.App.Interop;
using MacroMose.App.ViewModels;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MacroMose.App.Views;

/// <summary>
/// Modern rounded WPF flyout menu displayed when right-clicking the System Tray icon.
/// </summary>
public partial class TrayMenuWindow : Window
{
    private readonly MainViewModel _viewModel;
    private Action? _openWindowAction;
    private Action? _exitAppAction;
    private bool _allowClose;

    public TrayMenuWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Deactivated += (_, _) => Hide();
    }

    public void AttachHandlers(Action openWindow, Action exitApp)
    {
        _openWindowAction = openWindow;
        _exitAppAction = exitApp;
    }

    public void AllowClose() => _allowClose = true;

    public void ShowAtCursor()
    {
        Drawing.Point cursor = Forms.Control.MousePosition;
        Drawing.Rectangle workArea = Forms.Screen.FromPoint(cursor).WorkingArea;

        // Show hidden first so WPF computes exact ActualHeight and DPI transform without jump/flicker.
        Opacity = 0;
        if (!IsVisible)
        {
            Show();
        }

        UpdateLayout();

        double scaleX = 1.0;
        double scaleY = 1.0;
        if (PresentationSource.FromVisual(this)?.CompositionTarget is { } target)
        {
            Matrix m = target.TransformFromDevice;
            scaleX = m.M11;
            scaleY = m.M22;
        }

        double cursorX = cursor.X * scaleX;
        double cursorY = cursor.Y * scaleY;
        double workLeft = workArea.Left * scaleX;
        double workTop = workArea.Top * scaleY;
        double workRight = workArea.Right * scaleX;
        double workBottom = workArea.Bottom * scaleY;

        double targetLeft = cursorX - ActualWidth + 16;
        double targetTop = cursorY - ActualHeight + 8;

        const double edgeMargin = 4.0;
        Left = Math.Clamp(targetLeft, workLeft + edgeMargin, Math.Max(workLeft + edgeMargin, workRight - ActualWidth - edgeMargin));
        Top = Math.Clamp(targetTop, workTop + edgeMargin, Math.Max(workTop + edgeMargin, workBottom - ActualHeight - edgeMargin));

        Opacity = 1;

        nint hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != nint.Zero)
        {
            _ = NativeMethods.SetForegroundWindow(hwnd);
        }

        Activate();
        Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Hide();
        }
    }

    private void OpenApp_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _openWindowAction?.Invoke();
    }

    private void ToggleMacro_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _viewModel.PrimaryStatusActionCommand.Execute(null);
    }

    private void ToggleCrosshair_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _viewModel.Crosshair.ToggleEnabledCommand.Execute(null);
    }

    private void ExitApp_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        _exitAppAction?.Invoke();
    }
}
