namespace MacroMose.App.Core.Models;

/// <summary>
/// Represents a G HUB-style macro bound to a mouse button trigger, containing a mixed
/// sequence of keyboard and mouse actions.
/// </summary>
public sealed class Macro
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "Macro mới";

    /// <summary>Whether this macro responds to its mouse button trigger when listening is enabled.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Mouse button that triggers this macro globally when listening mode is ON.</summary>
    public MouseTriggerButton TriggerButton { get; set; } = MouseTriggerButton.XButton1;

    /// <summary>How the macro behaves when its trigger button is pressed.</summary>
    public TriggerActivationMode ActivationMode { get; set; } = TriggerActivationMode.NoRepeat;

    /// <summary>Suppresses the original mouse button click from reaching Windows/apps while assigned.</summary>
    public bool SuppressTriggerButton { get; set; } = true;

    public List<MacroStep> Steps { get; set; } = [];

    /// <summary>
    /// Repeat count for manual Play (or NoRepeat fallback). Use -1 for infinite loop until stopped.
    /// </summary>
    public int RepeatCount { get; set; } = 1;

    /// <summary>
    /// Speed multiplier (e.g., 0.5, 1.0, 2.0, 5.0).
    /// </summary>
    public double PlaybackSpeed { get; set; } = 1.0;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Macro Clone(string? newName = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = newName ?? $"{Name} (bản sao)",
        IsEnabled = false, // Avoid duplicate active trigger on the same mouse button
        TriggerButton = TriggerButton,
        ActivationMode = ActivationMode,
        SuppressTriggerButton = SuppressTriggerButton,
        RepeatCount = RepeatCount,
        PlaybackSpeed = PlaybackSpeed,
        UpdatedAt = DateTimeOffset.UtcNow,
        Steps = Steps.Select(step => step.Clone()).ToList()
    };
}
