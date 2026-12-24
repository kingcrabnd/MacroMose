using System.Windows.Interop;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Interop;

/// <summary>
/// Manages global Windows hotkeys via RegisterHotKey and a hidden message-only HwndSource.
/// Must be constructed and used on the WPF UI thread.
/// </summary>
public sealed class GlobalHotkeyManager : IHotkeyManager
{
    private readonly HwndSource _hwndSource;
    private readonly Dictionary<int, Action> _callbacks = [];
    private bool _disposed;

    public GlobalHotkeyManager()
    {
        var parameters = new HwndSourceParameters("MacroMoseHotkeyWindow")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0,
            ParentWindow = NativeMethods.HWND_MESSAGE
        };

        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
    }

    public bool TryRegister(int id, HotkeyGesture gesture, Action callback)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(gesture);
        ArgumentNullException.ThrowIfNull(callback);

        Unregister(id);

        uint modifiers = (uint)gesture.Modifiers | NativeMethods.MOD_NOREPEAT;
        bool registered = NativeMethods.RegisterHotKey(
            _hwndSource.Handle,
            id,
            modifiers,
            (uint)gesture.VirtualKey);

        if (registered)
        {
            _callbacks[id] = callback;
        }

        return registered;
    }

    public void Unregister(int id)
    {
        if (_callbacks.Remove(id))
        {
            NativeMethods.UnregisterHotKey(_hwndSource.Handle, id);
        }
    }

    public void UnregisterAll()
    {
        foreach (int id in _callbacks.Keys.ToList())
        {
            NativeMethods.UnregisterHotKey(_hwndSource.Handle, id);
        }

        _callbacks.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        UnregisterAll();
        _hwndSource.RemoveHook(WndProc);
        _hwndSource.Dispose();
        _disposed = true;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (_callbacks.TryGetValue(id, out Action? callback))
            {
                handled = true;
                callback();
            }
        }

        return nint.Zero;
    }
}
