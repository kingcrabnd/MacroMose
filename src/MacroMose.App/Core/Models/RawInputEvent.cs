namespace MacroMose.App.Core.Models;

/// <summary>
/// Raw mouse or keyboard event captured inside a low-level hook callback.
/// Mouse X/Y are pixel offsets relative to the primary screen center where (0, 0) is center.
/// </summary>
public readonly record struct RawInputEvent(
    MacroActionType ActionType,
    int? X,
    int? Y,
    int WheelDelta,
    int VirtualKey,
    long TimestampTicks);
