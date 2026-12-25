using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using MacroMose.App.Core.Models;
using MacroMose.App.Services;
using MacroMose.App.ViewModels;

namespace MacroMose.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly SystemTrayService _trayService;
    private bool _allowClose;

    public MainWindow(MainViewModel viewModel, SystemTrayService trayService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _trayService = trayService;
        DataContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Crosshair.PreviewChanged += OnCrosshairPreviewChanged;
        Closed += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.Crosshair.PreviewChanged -= OnCrosshairPreviewChanged;
        };
    }

    public void AllowClose() => _allowClose = true;

    public void RestoreFromTray()
    {
        ShowInTaskbar = true;
        if (!IsVisible)
        {
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            ShowInTaskbar = false;
            Hide();
            _trayService.ShowMinimizedHintOnce();
            return;
        }

        base.OnClosing(e);
    }

    private void OnCrosshairPreviewChanged(object? sender, EventArgs e) => RedrawCrosshairPreview();

    private void CrosshairPreviewCanvas_Loaded(object sender, RoutedEventArgs e) => RedrawCrosshairPreview();

    private void CrosshairPreviewCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RedrawCrosshairPreview();

    private void RedrawCrosshairPreview()
    {
        if (CrosshairPreviewCanvas is null)
        {
            return;
        }

        CrosshairRenderer.Draw(
            CrosshairPreviewCanvas,
            _viewModel.Crosshair.Shape,
            _viewModel.Crosshair.Size,
            _viewModel.Crosshair.ColorHex);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedStep) &&
            _viewModel.IsRecording &&
            _viewModel.SelectedStep is { } latestStep)
        {
            StepsDataGrid.ScrollIntoView(latestStep);
        }
    }

    private void ChangeRecordHotkey_Click(object sender, RoutedEventArgs e) =>
        _viewModel.BeginHotkeyCapture(HotkeySlot.Record);

    private void ChangePlayHotkey_Click(object sender, RoutedEventArgs e) =>
        _viewModel.BeginHotkeyCapture(HotkeySlot.Play);

    private void ChangeEmergencyStopHotkey_Click(object sender, RoutedEventArgs e) =>
        _viewModel.BeginHotkeyCapture(HotkeySlot.EmergencyStop);

    private void AssignStepKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: MacroStepViewModel step })
        {
            _viewModel.BeginStepKeyCapture(step);
        }
    }

    private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_viewModel.CapturingSlot.HasValue && _viewModel.CapturingStepKey is null)
        {
            return;
        }

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        int virtualKey = KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey == 0)
        {
            return;
        }

        // Single-key capture for a macro step (allows assigning Shift/Ctrl/Alt directly too!)
        if (_viewModel.CapturingStepKey is not null)
        {
            e.Handled = true;
            _viewModel.ApplyCapturedStepKey(virtualKey);
            return;
        }

        // Ignore bare modifier presses until an actual key is pressed for global hotkeys.
        if (key is Key.LeftCtrl or Key.RightCtrl or
            Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or
            Key.LWin or Key.RWin)
        {
            e.Handled = true;
            return;
        }

        HotkeyModifiers modifiers = HotkeyModifiers.None;
        ModifierKeys currentModifiers = Keyboard.Modifiers;
        if (currentModifiers.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (currentModifiers.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (currentModifiers.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (currentModifiers.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Windows;
        }

        e.Handled = true;
        HotkeySlot slot = _viewModel.CapturingSlot!.Value;
        await _viewModel.ApplyCapturedHotkeyAsync(slot, new HotkeyGesture(modifiers, virtualKey));
    }
}
