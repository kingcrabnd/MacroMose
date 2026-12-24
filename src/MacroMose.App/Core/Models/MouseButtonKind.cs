namespace MacroMose.App.Core.Models;

public enum MouseButtonKind
{
    Left,
    Right,
    Middle,
    XButton1,
    XButton2
}

/// <summary>
/// Mouse button that activates a macro (Logitech G HUB style).
/// </summary>
public enum MouseTriggerButton
{
    None,
    XButton1,
    XButton2,
    Middle,
    Right,
    Left
}

/// <summary>
/// Macro execution mode when its trigger button is pressed.
/// </summary>
public enum TriggerActivationMode
{
    /// <summary>Run the full sequence once per press.</summary>
    NoRepeat,

    /// <summary>Repeat continuously while the trigger button is held down; stop immediately on release.</summary>
    RepeatWhileHolding,

    /// <summary>Press once to start repeating; press again to stop.</summary>
    Toggle
}
