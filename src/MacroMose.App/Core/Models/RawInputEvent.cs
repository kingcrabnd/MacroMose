namespace MacroMose.App.Core.Models;

/// <summary>
/// Raw mouse or keyboard event captured inside a low-level hook callback.
/// Designed as a readonly value type to avoid heap allocations in hook callbacks.
/// </summary>
public readonly record struct RawInputEvent(
    MacroActionType ActionType,
    int X,
    int Y,
    int WheelDelta,
    int VirtualKey,
    long TimestampTicks);
