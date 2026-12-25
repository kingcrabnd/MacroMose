using System.Runtime.InteropServices;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Interop;

/// <summary>
/// Simulates mouse (including XButton1/XButton2) and keyboard input using Win32 SendInput
/// with virtual-desktop absolute coordinates and hardware scan codes.
/// </summary>
public sealed class SendInputSimulator : IInputSimulator
{
    private static readonly int InputStructSize = Marshal.SizeOf<NativeMethods.INPUT>();

    public void MoveTo(int x, int y)
    {
        (int screenX, int screenY) = ScreenCoordinateHelper.ToScreenAbsolute(x, y);

        int left = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
        int top = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
        int width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
        int height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);

        int normalizedX = width <= 1
            ? 0
            : Math.Clamp((int)Math.Round((screenX - left) * 65535.0 / (width - 1)), 0, 65535);

        int normalizedY = height <= 1
            ? 0
            : Math.Clamp((int)Math.Round((screenY - top) * 65535.0 / (height - 1)), 0, 65535);

        SendMouseInput(
            normalizedX,
            normalizedY,
            0,
            NativeMethods.MOUSEEVENTF_MOVE | NativeMethods.MOUSEEVENTF_ABSOLUTE | NativeMethods.MOUSEEVENTF_VIRTUALDESK);
    }

    public void MouseDown(MouseButtonKind button)
    {
        (uint flag, uint mouseData) = button switch
        {
            MouseButtonKind.Left => (NativeMethods.MOUSEEVENTF_LEFTDOWN, 0u),
            MouseButtonKind.Right => (NativeMethods.MOUSEEVENTF_RIGHTDOWN, 0u),
            MouseButtonKind.Middle => (NativeMethods.MOUSEEVENTF_MIDDLEDOWN, 0u),
            MouseButtonKind.XButton1 => (NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON1),
            MouseButtonKind.XButton2 => (NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON2),
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
        };

        SendMouseInput(0, 0, mouseData, flag);
    }

    public void MouseUp(MouseButtonKind button)
    {
        (uint flag, uint mouseData) = button switch
        {
            MouseButtonKind.Left => (NativeMethods.MOUSEEVENTF_LEFTUP, 0u),
            MouseButtonKind.Right => (NativeMethods.MOUSEEVENTF_RIGHTUP, 0u),
            MouseButtonKind.Middle => (NativeMethods.MOUSEEVENTF_MIDDLEUP, 0u),
            MouseButtonKind.XButton1 => (NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1),
            MouseButtonKind.XButton2 => (NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON2),
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
        };

        SendMouseInput(0, 0, mouseData, flag);
    }

    public void Scroll(int delta)
    {
        SendMouseInput(0, 0, unchecked((uint)delta), NativeMethods.MOUSEEVENTF_WHEEL);
    }

    public void KeyDown(int virtualKey) => SendKeyboardInput(virtualKey, isKeyUp: false);

    public void KeyUp(int virtualKey) => SendKeyboardInput(virtualKey, isKeyUp: true);

    private static void SendMouseInput(int dx, int dy, uint mouseData, uint flags)
    {
        var inputs = new NativeMethods.INPUT[1];
        inputs[0] = new NativeMethods.INPUT
        {
            Type = NativeMethods.INPUT_MOUSE,
            Data = new NativeMethods.InputUnion
            {
                Mouse = new NativeMethods.MOUSEINPUT
                {
                    Dx = dx,
                    Dy = dy,
                    MouseData = mouseData,
                    DwFlags = flags,
                    Time = 0,
                    DwExtraInfo = 0
                }
            }
        };

        _ = NativeMethods.SendInput(1, inputs, InputStructSize);
    }

    private static void SendKeyboardInput(int virtualKey, bool isKeyUp)
    {
        uint scanCode = NativeMethods.MapVirtualKey((uint)virtualKey, NativeMethods.MAPVK_VK_TO_VSC);
        uint flags = IsExtendedKey(virtualKey) ? NativeMethods.KEYEVENTF_EXTENDEDKEY : 0;
        if (isKeyUp)
        {
            flags |= NativeMethods.KEYEVENTF_KEYUP;
        }

        var inputs = new NativeMethods.INPUT[1];
        inputs[0] = new NativeMethods.INPUT
        {
            Type = NativeMethods.INPUT_KEYBOARD,
            Data = new NativeMethods.InputUnion
            {
                Keyboard = new NativeMethods.KEYBDINPUT
                {
                    WVk = (ushort)virtualKey,
                    WScan = (ushort)scanCode,
                    DwFlags = flags,
                    Time = 0,
                    DwExtraInfo = 0
                }
            }
        };

        _ = NativeMethods.SendInput(1, inputs, InputStructSize);
    }

    private static bool IsExtendedKey(int vk) => vk is
        0x21 or // PageUp
        0x22 or // PageDown
        0x23 or // End
        0x24 or // Home
        0x25 or // Left
        0x26 or // Up
        0x27 or // Right
        0x28 or // Down
        0x2D or // Insert
        0x2E or // Delete
        0x5B or // Left Win
        0x5C or // Right Win
        0x6F or // Numpad Divide
        0x90 or // NumLock
        0xA3 or // Right Ctrl
        0xA5;   // Right Alt
}
