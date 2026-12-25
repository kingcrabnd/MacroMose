using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Interop;

/// <summary>
/// Global low-level mouse hook (WH_MOUSE_LL) supporting Left/Right/Middle/XButton1/XButton2,
/// Wheel, Move, and optional synchronous button suppression for G HUB-style mouse triggers.
/// </summary>
public sealed class LowLevelMouseHook : IMouseHook
{
    private readonly NativeMethods.LowLevelHookProc _callback;
    private nint _hookHandle;
    private bool _disposed;

    public LowLevelMouseHook()
    {
        // Keep delegate alive in a field so GC does not collect it while registered with user32.dll.
        _callback = HookCallback;
    }

    public event EventHandler<RawInputEvent>? InputCaptured;

    public Func<MouseTriggerButton, bool, bool>? ButtonFilter { get; set; }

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
            NativeMethods.WH_MOUSE_LL,
            _callback,
            moduleHandle,
            0);

        if (_hookHandle == nint.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Không thể cài đặt hook chuột toàn cục (WH_MOUSE_LL).");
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
            var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

            // Ignore synthetic injected events so simulated input never triggers macros or pollutes recordings.
            if ((data.Flags & NativeMethods.LLMHF_INJECTED) == 0)
            {
                var msg = (int)wParam;
                ushort highWord = unchecked((ushort)((data.MouseData >> 16) & 0xFFFF));

                MacroActionType? action = msg switch
                {
                    NativeMethods.WM_MOUSEMOVE => MacroActionType.Move,
                    NativeMethods.WM_MOUSEWHEEL => MacroActionType.Wheel,
                    NativeMethods.WM_LBUTTONDOWN => MacroActionType.LeftDown,
                    NativeMethods.WM_LBUTTONUP => MacroActionType.LeftUp,
                    NativeMethods.WM_RBUTTONDOWN => MacroActionType.RightDown,
                    NativeMethods.WM_RBUTTONUP => MacroActionType.RightUp,
                    NativeMethods.WM_MBUTTONDOWN => MacroActionType.MiddleDown,
                    NativeMethods.WM_MBUTTONUP => MacroActionType.MiddleUp,
                    NativeMethods.WM_XBUTTONDOWN => highWord == NativeMethods.XBUTTON1
                        ? MacroActionType.XButton1Down
                        : highWord == NativeMethods.XBUTTON2 ? MacroActionType.XButton2Down : null,
                    NativeMethods.WM_XBUTTONUP => highWord == NativeMethods.XBUTTON1
                        ? MacroActionType.XButton1Up
                        : highWord == NativeMethods.XBUTTON2 ? MacroActionType.XButton2Up : null,
                    _ => null
                };

                if (action.HasValue)
                {
                    // Check synchronous trigger filter first for ultra-fast G HUB-style suppression.
                    if (ButtonFilter is { } filter && TryMapTrigger(action.Value, out MouseTriggerButton trigger, out bool isDown))
                    {
                        if (filter(trigger, isDown))
                        {
                            return 1;
                        }
                    }

                    int wheelDelta = action.Value == MacroActionType.Wheel
                        ? unchecked((short)highWord)
                        : 0;

                    (int offsetX, int offsetY) = ScreenCoordinateHelper.ToCenterRelative(data.Pt.X, data.Pt.Y);

                    var rawEvent = new RawInputEvent(
                        action.Value,
                        offsetX,
                        offsetY,
                        wheelDelta,
                        VirtualKey: 0,
                        Stopwatch.GetTimestamp());

                    InputCaptured?.Invoke(this, rawEvent);
                }
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private static bool TryMapTrigger(MacroActionType action, out MouseTriggerButton trigger, out bool isDown)
    {
        switch (action)
        {
            case MacroActionType.LeftDown: trigger = MouseTriggerButton.Left; isDown = true; return true;
            case MacroActionType.LeftUp: trigger = MouseTriggerButton.Left; isDown = false; return true;
            case MacroActionType.RightDown: trigger = MouseTriggerButton.Right; isDown = true; return true;
            case MacroActionType.RightUp: trigger = MouseTriggerButton.Right; isDown = false; return true;
            case MacroActionType.MiddleDown: trigger = MouseTriggerButton.Middle; isDown = true; return true;
            case MacroActionType.MiddleUp: trigger = MouseTriggerButton.Middle; isDown = false; return true;
            case MacroActionType.XButton1Down: trigger = MouseTriggerButton.XButton1; isDown = true; return true;
            case MacroActionType.XButton1Up: trigger = MouseTriggerButton.XButton1; isDown = false; return true;
            case MacroActionType.XButton2Down: trigger = MouseTriggerButton.XButton2; isDown = true; return true;
            case MacroActionType.XButton2Up: trigger = MouseTriggerButton.XButton2; isDown = false; return true;
            default:
                trigger = MouseTriggerButton.None;
                isDown = false;
                return false;
        }
    }
}
