namespace MacroMose.App.Core.Models;

/// <summary>
/// Supported mouse and keyboard actions captured and replayed by MacroMose.
/// </summary>
public enum MacroActionType
{
    // Mouse movement & wheel
    Move,
    Wheel,

    // Mouse buttons
    LeftDown,
    LeftUp,
    RightDown,
    RightUp,
    MiddleDown,
    MiddleUp,
    XButton1Down,
    XButton1Up,
    XButton2Down,
    XButton2Up,

    // Keyboard
    KeyDown,
    KeyUp
}
