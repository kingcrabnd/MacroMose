namespace MacroMose.App.Core.Models;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8
}

/// <summary>
/// Platform-neutral global hotkey definition using Win32 modifier flags and virtual key code.
/// </summary>
public sealed record HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKey)
{
    public static HotkeyGesture DefaultRecord { get; } = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x52); // Ctrl+Shift+R
    public static HotkeyGesture DefaultPlay { get; } = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x50); // Ctrl+Shift+P
    public static HotkeyGesture DefaultEmergencyStop { get; } = new(HotkeyModifiers.None, 0x1B); // ESC

    public string ToDisplayString()
    {
        var parts = new List<string>(4);
        if (Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(MacroDisplayHelper.FormatVirtualKey(VirtualKey));
        return string.Join(" + ", parts);
    }
}
