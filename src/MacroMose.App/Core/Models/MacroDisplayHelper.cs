namespace MacroMose.App.Core.Models;

/// <summary>
/// Helper mapping between MouseTriggerButton and human-readable Vietnamese labels,
/// and common Win32 virtual key names.
/// </summary>
public static class MacroDisplayHelper
{
    public static string GetTriggerLabel(MouseTriggerButton trigger) => trigger switch
    {
        MouseTriggerButton.None => "Không gán nút",
        MouseTriggerButton.XButton1 => "Nút hông 4 (Back)",
        MouseTriggerButton.XButton2 => "Nút hông 5 (Forward)",
        MouseTriggerButton.Middle => "Nút giữa (Cuộn)",
        MouseTriggerButton.Right => "Chuột phải",
        MouseTriggerButton.Left => "Chuột trái",
        _ => trigger.ToString()
    };

    public static string GetActivationModeLabel(TriggerActivationMode mode) => mode switch
    {
        TriggerActivationMode.NoRepeat => "Chạy 1 lần",
        TriggerActivationMode.RepeatWhileHolding => "Giữ để lặp",
        TriggerActivationMode.Toggle => "Bật / Tắt (Toggle)",
        _ => mode.ToString()
    };

    public static string GetActionLabel(MacroActionType action) => action switch
    {
        MacroActionType.Move => "Di chuyển chuột",
        MacroActionType.Wheel => "Cuộn chuột",
        MacroActionType.LeftDown => "Nhấn chuột trái",
        MacroActionType.LeftUp => "Nhả chuột trái",
        MacroActionType.RightDown => "Nhấn chuột phải",
        MacroActionType.RightUp => "Nhả chuột phải",
        MacroActionType.MiddleDown => "Nhấn chuột giữa",
        MacroActionType.MiddleUp => "Nhả chuột giữa",
        MacroActionType.XButton1Down => "Nhấn nút hông 4",
        MacroActionType.XButton1Up => "Nhả nút hông 4",
        MacroActionType.XButton2Down => "Nhấn nút hông 5",
        MacroActionType.XButton2Up => "Nhả nút hông 5",
        MacroActionType.KeyDown => "Nhấn phím",
        MacroActionType.KeyUp => "Nhả phím",
        _ => action.ToString()
    };

    public static string GetCrosshairShapeLabel(CrosshairShape shape) => shape switch
    {
        CrosshairShape.Dot => "●  Chấm tròn",
        CrosshairShape.Plus => "+  Dấu cộng",
        CrosshairShape.Circle => "○  Vòng tròn",
        CrosshairShape.CircleCenter => "⊙  Vòng tròn có tâm",
        CrosshairShape.Cross => "×  Chữ X",
        _ => shape.ToString()
    };

    public static string FormatVirtualKey(int vk) => vk switch
    {
        0 => "-",
        0x08 => "Backspace",
        0x09 => "Tab",
        0x0D => "Enter",
        0x10 => "Shift",
        0x11 => "Ctrl",
        0x12 => "Alt",
        0x13 => "Pause",
        0x14 => "CapsLock",
        0x1B => "ESC",
        0x20 => "Space",
        0x21 => "PageUp",
        0x22 => "PageDown",
        0x23 => "End",
        0x24 => "Home",
        0x25 => "←",
        0x26 => "↑",
        0x27 => "→",
        0x28 => "↓",
        0x2D => "Insert",
        0x2E => "Delete",
        0x5B => "Left Win",
        0x5C => "Right Win",
        0xA0 => "Left Shift",
        0xA1 => "Right Shift",
        0xA2 => "Left Ctrl",
        0xA3 => "Right Ctrl",
        0xA4 => "Left Alt",
        0xA5 => "Right Alt",
        0xBA => ";",
        0xBB => "=",
        0xBC => ",",
        0xBD => "-",
        0xBE => ".",
        0xBF => "/",
        0xC0 => "`",
        0xDB => "[",
        0xDC => "\\",
        0xDD => "]",
        0xDE => "'",
        >= 0x60 and <= 0x69 => $"Num {vk - 0x60}",
        0x6A => "Num *",
        0x6B => "Num +",
        0x6D => "Num -",
        0x6E => "Num .",
        0x6F => "Num /",
        >= 0x70 and <= 0x87 => $"F{vk - 0x6F}",
        >= 0x30 and <= 0x39 => ((char)vk).ToString(),
        >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        _ => $"VK_0x{vk:X2}"
    };
}
