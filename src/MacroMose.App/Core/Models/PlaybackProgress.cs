using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Models;

public enum MacroExecutionState
{
    Idle,
    Recording,
    Playing
}

public sealed record PlaybackProgress(
    int CurrentIteration,
    int TotalIterations,
    int CurrentStepIndex,
    int TotalSteps,
    bool IsCompleted,
    bool IsCancelled,
    string? ErrorMessage = null,
    string? MacroName = null);
