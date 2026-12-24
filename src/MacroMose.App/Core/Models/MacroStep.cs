namespace MacroMose.App.Core.Models;

/// <summary>
/// A single recorded or manually edited mouse/keyboard step within a macro.
/// </summary>
public sealed class MacroStep
{
    public MacroActionType ActionType { get; set; }

    /// <summary>Virtual screen X coordinate (mouse actions).</summary>
    public int X { get; set; }

    /// <summary>Virtual screen Y coordinate (mouse actions).</summary>
    public int Y { get; set; }

    /// <summary>Scroll wheel delta (Wheel action).</summary>
    public int WheelDelta { get; set; }

    /// <summary>Win32 virtual key code (KeyDown / KeyUp actions).</summary>
    public int VirtualKey { get; set; }

    /// <summary>Delay in milliseconds before executing this step.</summary>
    public int DelayBeforeMs { get; set; }

    public bool IsKeyboardAction => ActionType is MacroActionType.KeyDown or MacroActionType.KeyUp;

    public bool IsMouseMoveOrWheel => ActionType is MacroActionType.Move or MacroActionType.Wheel;

    public MacroStep Clone() => new()
    {
        ActionType = ActionType,
        X = X,
        Y = Y,
        WheelDelta = WheelDelta,
        VirtualKey = VirtualKey,
        DelayBeforeMs = DelayBeforeMs
    };
}
