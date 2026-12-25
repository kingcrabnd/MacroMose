using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using MacroMose.App.ViewModels;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MacroMose.App.Services;

/// <summary>
/// Manages the Windows System Tray icon, context menu, and minimize-to-tray behavior
/// so MacroMose keeps running macros and crosshair cleanly in the background.
/// </summary>
public sealed class SystemTrayService : IDisposable
{
    private readonly MainViewModel _viewModel;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ContextMenuStrip _contextMenu;
    private readonly Forms.ToolStripMenuItem _toggleProgramItem;
    private readonly Forms.ToolStripMenuItem _toggleCrosshairItem;
    private readonly Drawing.Icon? _ownedIcon;
    private readonly Drawing.Font _boldMenuFont;

    private Action? _openWindowAction;
    private Action? _exitAppAction;
    private bool _balloonShownOnce;
    private bool _disposed;

    public SystemTrayService(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;

        _ownedIcon = LoadEmbeddedAppIcon();

        _contextMenu = new Forms.ContextMenuStrip();
        var openItem = new Forms.ToolStripMenuItem("Mở MacroMose");
        _boldMenuFont = new Drawing.Font(openItem.Font, Drawing.FontStyle.Bold);
        openItem.Font = _boldMenuFont;
        openItem.Click += (_, _) => InvokeOnUi(() => _openWindowAction?.Invoke());

        _toggleProgramItem = new Forms.ToolStripMenuItem("Bật chương trình");
        _toggleProgramItem.Click += (_, _) => InvokeOnUi(() => _viewModel.PrimaryStatusActionCommand.Execute(null));

        _toggleCrosshairItem = new Forms.ToolStripMenuItem("Bật tâm ngắm");
        _toggleCrosshairItem.Click += (_, _) => InvokeOnUi(() => _viewModel.Crosshair.ToggleEnabledCommand.Execute(null));

        var exitItem = new Forms.ToolStripMenuItem("Thoát hoàn toàn");
        exitItem.Click += (_, _) => InvokeOnUi(() => _exitAppAction?.Invoke());

        _contextMenu.Items.Add(openItem);
        _contextMenu.Items.Add(new Forms.ToolStripSeparator());
        _contextMenu.Items.Add(_toggleProgramItem);
        _contextMenu.Items.Add(_toggleCrosshairItem);
        _contextMenu.Items.Add(new Forms.ToolStripSeparator());
        _contextMenu.Items.Add(exitItem);
        _contextMenu.Opening += OnContextMenuOpening;

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _ownedIcon ?? Drawing.SystemIcons.Application,
            Text = "MacroMose",
            ContextMenuStrip = _contextMenu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => InvokeOnUi(() => _openWindowAction?.Invoke());
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateTooltip();
    }

    public void AttachHandlers(Action openWindow, Action exitApp)
    {
        _openWindowAction = openWindow;
        _exitAppAction = exitApp;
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
            "Nhấp đúp biểu tượng dưới khay hệ thống để mở lại, hoặc chuột phải để thoát hoàn toàn.",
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
        _contextMenu.Opening -= OnContextMenuOpening;

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _boldMenuFont.Dispose();
        _ownedIcon?.Dispose();
    }

    private void OnContextMenuOpening(object? sender, CancelEventArgs e)
    {
        _toggleProgramItem.Text = _viewModel.IsListening || _viewModel.IsBusy
            ? "■ Tắt / Dừng chương trình"
            : "● Bật chương trình";

        _toggleCrosshairItem.Text = _viewModel.Crosshair.IsEnabled
            ? "■ Tắt tâm ngắm"
            : "● Bật tâm ngắm";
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
