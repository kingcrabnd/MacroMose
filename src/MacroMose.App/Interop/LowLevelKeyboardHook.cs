using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Interop;

/// <summary>
/// Global low-level keyboard hook (WH_KEYBOARD_LL) used during recording to capture mixed
/// keyboard + mouse macros cleanly while ignoring synthetic injected events.
/// </summary>
public sealed class LowLevelKeyboardHook : IKeyboardHook
{
    private readonly NativeMethods.LowLevelHookProc _callback;
    private nint _hookHandle;
    private bool _disposed;

    public LowLevelKeyboardHook()
    {
        _callback = HookCallback;
    }

    public event EventHandler<RawInputEvent>? InputCaptured;

    public bool IsRunning => _hookHandle != nint.Zero;

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_hookHandle != nint.Zero)
        {
            return;
        }

        using Process currentProcess = Process.GetCurrentProcess();
        using ProcessModule? mainModule = currentProcess.MainModule;
        nint moduleHandle = NativeMethods.GetModuleHandle(mainModule?.ModuleName);

        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _callback,
            moduleHandle,
            0);

        if (_hookHandle == nint.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Không thể cài đặt hook bàn phím toàn cục (WH_KEYBOARD_LL).");
        }
    }

    public void Stop()
    {
        if (_hookHandle == nint.Zero)
        {
            return;
        }

        NativeMethods.UnhookWindowsHookEx(_hookHandle);
        _hookHandle = nint.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0)
        {
            var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);

            // Ignore synthetic injected events so simulated input never pollutes recordings.
            if ((data.Flags & NativeMethods.LLKHF_INJECTED) == 0)
            {
                var msg = (int)wParam;
                MacroActionType? action = msg switch
                {
                    NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN => MacroActionType.KeyDown,
                    NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP => MacroActionType.KeyUp,
                    _ => null
                };

                if (action.HasValue)
                {
                    var rawEvent = new RawInputEvent(
                        action.Value,
                        X: null,
                        Y: null,
                        WheelDelta: 0,
                        VirtualKey: (int)data.VkCode,
                        Stopwatch.GetTimestamp());

                    InputCaptured?.Invoke(this, rawEvent);
                }
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }
}
