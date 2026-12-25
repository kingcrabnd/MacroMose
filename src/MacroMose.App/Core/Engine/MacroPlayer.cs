using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Engine;

/// <summary>
/// Plays back a Macro containing mixed keyboard and mouse steps on a background thread.
/// Guarantees release of all held mouse buttons AND keyboard keys in a finally block on stop or error.
/// </summary>
public sealed class MacroPlayer : IDisposable
{
    private readonly IInputSimulator _inputSimulator;
    private readonly ITimeProvider _timeProvider;
    private readonly object _stateLock = new();

    private CancellationTokenSource? _activeCts;
    private Guid? _activeMacroId;
    private bool _isPlaying;
    private bool _disposed;

    public MacroPlayer(IInputSimulator inputSimulator, ITimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(inputSimulator);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _inputSimulator = inputSimulator;
        _timeProvider = timeProvider;
    }

    public bool IsPlaying
    {
        get
        {
            lock (_stateLock)
            {
                return _isPlaying;
            }
        }
    }

    public Guid? ActiveMacroId
    {
        get
        {
            lock (_stateLock)
            {
                return _activeMacroId;
            }
        }
    }

    public void Stop()
    {
        lock (_stateLock)
        {
            _activeCts?.Cancel();
        }
    }

    public Task PlayAsync(
        Macro macro,
        IProgress<PlaybackProgress>? progress = null,
        int? repeatCountOverride = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(macro);

        if (macro.Steps.Count == 0)
        {
            progress?.Report(new PlaybackProgress(0, 0, 0, 0, IsCompleted: true, IsCancelled: false));
            return Task.CompletedTask;
        }

        int requestedRepeat = repeatCountOverride ?? macro.RepeatCount;
        int repeatCount = requestedRepeat == -1 ? -1 : Math.Max(1, requestedRepeat);
        List<MacroStep> stepsSnapshot = macro.Steps.Select(s => s.Clone()).ToList();

        CancellationTokenSource linkedCts;
        lock (_stateLock)
        {
            if (_isPlaying)
            {
                throw new InvalidOperationException("Macro khác đang chạy. Vui lòng dừng trước khi phát lại.");
            }

            linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _activeCts = linkedCts;
            _activeMacroId = macro.Id;
            _isPlaying = true;
        }

        return Task.Run(
            () => ExecutePlayback(stepsSnapshot, repeatCount, progress, linkedCts),
            CancellationToken.None);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    private void ExecutePlayback(
        List<MacroStep> steps,
        int repeatCount,
        IProgress<PlaybackProgress>? progress,
        CancellationTokenSource cts)
    {
        CancellationToken token = cts.Token;
        var heldMouseButtons = new HashSet<MouseButtonKind>();
        var heldKeys = new HashSet<int>();
        int currentIteration = 0;
        int currentStepIndex = 0;

        try
        {
            while (repeatCount == -1 || currentIteration < repeatCount)
            {
                token.ThrowIfCancellationRequested();
                currentIteration++;

                int? lastX = null;
                int? lastY = null;

                for (int i = 0; i < steps.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    currentStepIndex = i + 1;

                    MacroStep step = steps[i];
                    if (step.DelayBeforeMs > 0)
                    {
                        _timeProvider.WaitMilliseconds(step.DelayBeforeMs, token);
                    }

                    token.ThrowIfCancellationRequested();

                    ExecuteStep(step, heldMouseButtons, heldKeys, ref lastX, ref lastY);

                    if (step.ActionType != MacroActionType.Move || i == steps.Count - 1 || i % 10 == 0)
                    {
                        progress?.Report(new PlaybackProgress(
                            currentIteration,
                            repeatCount,
                            currentStepIndex,
                            steps.Count,
                            IsCompleted: false,
                            IsCancelled: false));
                    }
                }
            }

            progress?.Report(new PlaybackProgress(
                currentIteration,
                repeatCount,
                steps.Count,
                steps.Count,
                IsCompleted: true,
                IsCancelled: false));
        }
        catch (OperationCanceledException)
        {
            progress?.Report(new PlaybackProgress(
                currentIteration,
                repeatCount,
                currentStepIndex,
                steps.Count,
                IsCompleted: false,
                IsCancelled: true));
        }
        catch (Exception ex)
        {
            progress?.Report(new PlaybackProgress(
                currentIteration,
                repeatCount,
                currentStepIndex,
                steps.Count,
                IsCompleted: false,
                IsCancelled: false,
                ErrorMessage: ex.Message));
        }
        finally
        {
            ReleaseAllHeldInputs(heldMouseButtons, heldKeys);

            lock (_stateLock)
            {
                if (ReferenceEquals(_activeCts, cts))
                {
                    _activeCts = null;
                    _activeMacroId = null;
                }

                _isPlaying = false;
            }

            cts.Dispose();
        }
    }

    private void ExecuteStep(
        MacroStep step,
        HashSet<MouseButtonKind> heldMouseButtons,
        HashSet<int> heldKeys,
        ref int? lastX,
        ref int? lastY)
    {
        switch (step.ActionType)
        {
            case MacroActionType.Move:
            {
                int targetX = step.X ?? 0;
                int targetY = step.Y ?? 0;
                _inputSimulator.MoveTo(targetX, targetY);
                lastX = targetX;
                lastY = targetY;
                break;
            }

            case MacroActionType.Wheel:
                EnsurePositionIfSpecified(step, ref lastX, ref lastY);
                _inputSimulator.Scroll(step.WheelDelta);
                break;

            case MacroActionType.LeftDown:
                PressMouse(MouseButtonKind.Left, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.LeftUp:
                ReleaseMouse(MouseButtonKind.Left, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.RightDown:
                PressMouse(MouseButtonKind.Right, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.RightUp:
                ReleaseMouse(MouseButtonKind.Right, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.MiddleDown:
                PressMouse(MouseButtonKind.Middle, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.MiddleUp:
                ReleaseMouse(MouseButtonKind.Middle, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.XButton1Down:
                PressMouse(MouseButtonKind.XButton1, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.XButton1Up:
                ReleaseMouse(MouseButtonKind.XButton1, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.XButton2Down:
                PressMouse(MouseButtonKind.XButton2, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.XButton2Up:
                ReleaseMouse(MouseButtonKind.XButton2, step, heldMouseButtons, ref lastX, ref lastY);
                break;

            case MacroActionType.KeyDown:
                if (step.VirtualKey > 0)
                {
                    heldKeys.Add(step.VirtualKey);
                    _inputSimulator.KeyDown(step.VirtualKey);
                }
                break;

            case MacroActionType.KeyUp:
                if (step.VirtualKey > 0)
                {
                    _inputSimulator.KeyUp(step.VirtualKey);
                    heldKeys.Remove(step.VirtualKey);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(step), step.ActionType, "Loại thao tác không hợp lệ.");
        }
    }

    private void PressMouse(
        MouseButtonKind button,
        MacroStep step,
        HashSet<MouseButtonKind> heldMouseButtons,
        ref int? lastX,
        ref int? lastY)
    {
        EnsurePositionIfSpecified(step, ref lastX, ref lastY);
        heldMouseButtons.Add(button);
        _inputSimulator.MouseDown(button);
    }

    private void ReleaseMouse(
        MouseButtonKind button,
        MacroStep step,
        HashSet<MouseButtonKind> heldMouseButtons,
        ref int? lastX,
        ref int? lastY)
    {
        EnsurePositionIfSpecified(step, ref lastX, ref lastY);
        _inputSimulator.MouseUp(button);
        heldMouseButtons.Remove(button);
    }

    private void EnsurePositionIfSpecified(MacroStep step, ref int? lastX, ref int? lastY)
    {
        // Null X or Y means "click/scroll at current cursor position". (0, 0) is the center of the primary screen.
        if (!step.X.HasValue || !step.Y.HasValue)
        {
            return;
        }

        if (lastX != step.X.Value || lastY != step.Y.Value)
        {
            _inputSimulator.MoveTo(step.X.Value, step.Y.Value);
            lastX = step.X.Value;
            lastY = step.Y.Value;
        }
    }

    private void ReleaseAllHeldInputs(HashSet<MouseButtonKind> heldMouseButtons, HashSet<int> heldKeys)
    {
        foreach (int vk in heldKeys.ToList())
        {
            try
            {
                _inputSimulator.KeyUp(vk);
            }
            catch
            {
                // Best-effort release to prevent stuck keyboard keys on shutdown/error.
            }
        }

        heldKeys.Clear();

        foreach (MouseButtonKind button in heldMouseButtons.ToList())
        {
            try
            {
                _inputSimulator.MouseUp(button);
            }
            catch
            {
                // Best-effort release to prevent stuck mouse buttons on shutdown/error.
            }
        }

        heldMouseButtons.Clear();
    }
}
