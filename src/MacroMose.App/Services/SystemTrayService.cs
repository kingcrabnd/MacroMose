using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using MacroMose.App.ViewModels;
using MacroMose.App.Views;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MacroMose.App.Services;

/// <summary>
/// Manages the Windows System Tray icon and modern WPF flyout menu
/// so MacroMose keeps running macros and crosshair cleanly in the background.
/// </summary>
public sealed class SystemTrayService : IDisposable
{
    private readonly MainViewModel _viewModel;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Drawing.Icon? _ownedIcon;

    private TrayMenuWindow? _trayMenu;
    private Action? _openWindowAction;
    private Action? _exitAppAction;
    private bool _balloonShownOnce;
    private bool _disposed;

    public SystemTrayService(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;

        _ownedIcon = LoadEmbeddedAppIcon();

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _ownedIcon ?? Drawing.SystemIcons.Application,
            Text = "MacroMose",
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => InvokeOnUi(() => _openWindowAction?.Invoke());
        _notifyIcon.MouseUp += OnNotifyIconMouseUp;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateTooltip();
    }

    public void AttachHandlers(Action openWindow, Action exitApp)
    {
        _openWindowAction = openWindow;
        _exitAppAction = exitApp;
        _trayMenu?.AttachHandlers(openWindow, exitApp);
    }

    public void ShowMinimizedHintOnce()
    {
        if (_disposed || _balloonShownOnce)
        {
            return;
        }

        _balloonShownOnce = true;
        _notifyIcon.ShowBalloonTip(
            2500,
            "MacroMose đang chạy ngầm",
            "Nhấp đúp biểu tượng dưới khay hệ thống để mở lại, hoặc chuột phải để bật/tắt nhanh.",
            Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _notifyIcon.MouseUp -= OnNotifyIconMouseUp;

        if (_trayMenu is not null)
        {
            _trayMenu.AllowClose();
            _trayMenu.Close();
            _trayMenu = null;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _ownedIcon?.Dispose();
    }

    private void OnNotifyIconMouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button != Forms.MouseButtons.Right)
        {
            return;
        }

        InvokeOnUi(() =>
        {
            if (_disposed)
            {
                return;
            }

            if (_trayMenu is null)
            {
                _trayMenu = new TrayMenuWindow(_viewModel);
                if (_openWindowAction is not null && _exitAppAction is not null)
                {
                    _trayMenu.AttachHandlers(_openWindowAction, _exitAppAction);
                }
            }

            _trayMenu.ShowAtCursor();
        });
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsListening) or nameof(MainViewModel.ExecutionState))
        {
            UpdateTooltip();
        }
    }

    private void UpdateTooltip()
    {
        if (_disposed)
        {
            return;
        }

        string state = _viewModel.ExecutionState switch
        {
            Core.Models.MacroExecutionState.Recording => "Đang ghi thao tác",
            Core.Models.MacroExecutionState.Playing => "Đang chạy macro",
            _ when _viewModel.IsListening => "Đang hoạt động",
            _ => "Tạm dừng"
        };

        // WinForms NotifyIcon.Text is capped at 63 characters.
        string text = $"MacroMose — {state}";
        _notifyIcon.Text = text.Length <= 63 ? text : text[..63];
    }

    private static Drawing.Icon? LoadEmbeddedAppIcon()
    {
        try
        {
            StreamResourceInfo? resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
            if (resource?.Stream is Stream stream)
            {
                using (stream)
                {
                    return new Drawing.Icon(stream);
                }
            }
        }
        catch
        {
            // Fallback to default application icon if resource cannot be loaded.
        }

        return null;
    }

    private static void InvokeOnUi(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            if (dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.BeginInvoke(action);
            }
        }
    }
}
