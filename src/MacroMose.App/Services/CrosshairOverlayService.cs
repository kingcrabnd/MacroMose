using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;
using MacroMose.App.Views;

namespace MacroMose.App.Services;

public sealed class CrosshairOverlayService : ICrosshairOverlayService
{
    private CrosshairOverlayWindow? _overlay;
    private bool _disposed;

    public void Apply(CrosshairSettings settings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.IsEnabled)
        {
            HideOverlay();
            return;
        }

        _overlay ??= new CrosshairOverlayWindow();
        _overlay.UpdateSettings(settings);

        if (!_overlay.IsVisible)
        {
            _overlay.Show();
        }
    }

    private void HideOverlay()
    {
        if (_overlay is { IsVisible: true })
        {
            _overlay.Hide();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_overlay is not null)
        {
            _overlay.Close();
            _overlay = null;
        }
    }
}
