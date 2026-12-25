namespace MacroMose.App.Core.Models;

/// <summary>
/// A single recorded or manually edited mouse/keyboard step within a macro.
/// Mouse X/Y coordinates are pixel offsets relative to the primary screen center where (0, 0) is center.
/// Null X/Y means "do not move cursor" (or non-positional keyboard actions).
/// </summary>
public sealed class MacroStep
{
    public MacroActionType ActionType { get; set; }

    /// <summary>Horizontal pixel offset from the primary screen center (0 = center).</summary>
    public int? X { get; set; }

    /// <summary>Vertical pixel offset from the primary screen center (0 = center).</summary>
    public int? Y { get; set; }

    /// <summary>Scroll wheel delta (Wheel action).</summary>
    public int WheelDelta { get; set; }

    /// <summary>Win32 virtual key code (KeyDown / KeyUp actions).</summary>
    public int VirtualKey { get; set; }

    /// <summary>Delay in milliseconds before executing this step.</summary>
    public int DelayBeforeMs { get; set; }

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
