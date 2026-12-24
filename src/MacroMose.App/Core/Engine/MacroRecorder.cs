using System.Threading.Channels;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Engine;

/// <summary>
/// Captures mixed mouse and keyboard events via lock-free Channels and processes them on a
/// background thread so Win32 low-level hook callbacks return immediately.
/// </summary>
public sealed class MacroRecorder : IDisposable
{
    private readonly IMouseHook _mouseHook;
    private readonly IKeyboardHook _keyboardHook;
    private readonly ITimeProvider _timeProvider;
    private readonly object _stateLock = new();

    private Channel<RawInputEvent>? _channel;
    private Task<List<MacroStep>>? _consumerTask;
    private volatile int _recordedStepCount;
    private bool _isRecording;
    private bool _hookStartedByRecorder;
    private bool _recordKeyboardActive;
    private bool _disposed;

    public MacroRecorder(IMouseHook mouseHook, IKeyboardHook keyboardHook, ITimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(mouseHook);
        ArgumentNullException.ThrowIfNull(keyboardHook);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _mouseHook = mouseHook;
        _keyboardHook = keyboardHook;
        _timeProvider = timeProvider;
    }

    public bool IsRecording
    {
        get
        {
            lock (_stateLock)
            {
                return _isRecording;
            }
        }
    }

    public int RecordedStepCount => _recordedStepCount;

    public event EventHandler<int>? StepCountChanged;

    /// <summary>
    /// Raised on the background consumer thread immediately after each step is processed.
    /// Never raised from inside the Win32 hook callback.
    /// </summary>
    public event EventHandler<MacroStep>? StepCaptured;

    public void Start(
        bool recordKeyboard = true,
        bool recordMouseMoves = false,
        int minimumMoveIntervalMs = 12)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        lock (_stateLock)
        {
            if (_isRecording)
            {
                return;
            }

            int safeMinMoveInterval = Math.Max(0, minimumMoveIntervalMs);
            _recordedStepCount = 0;

            var channel = Channel.CreateUnbounded<RawInputEvent>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

            _channel = channel;
            _consumerTask = Task.Run(() => ConsumeEventsAsync(channel.Reader, recordMouseMoves, safeMinMoveInterval));

            _recordKeyboardActive = recordKeyboard;
            _mouseHook.InputCaptured += OnInputCaptured;

            try
            {
                // If trigger listening already started the mouse hook, share it cleanly without restarting.
                if (!_mouseHook.IsRunning)
                {
                    _mouseHook.Start();
                    _hookStartedByRecorder = true;
                }
                else
                {
                    _hookStartedByRecorder = false;
                }

                if (_recordKeyboardActive)
                {
                    _keyboardHook.InputCaptured += OnInputCaptured;
                    _keyboardHook.Start();
                }

                _isRecording = true;
            }
            catch
            {
                _mouseHook.InputCaptured -= OnInputCaptured;
                _keyboardHook.InputCaptured -= OnInputCaptured;
                if (_hookStartedByRecorder)
                {
                    _mouseHook.Stop();
                    _hookStartedByRecorder = false;
                }

                _keyboardHook.Stop();
                channel.Writer.TryComplete();
                _consumerTask = null;
                _channel = null;
                throw;
            }
        }
    }

    public List<MacroStep> Stop()
    {
        Channel<RawInputEvent>? channel;
        Task<List<MacroStep>>? consumerTask;

        lock (_stateLock)
        {
            if (!_isRecording)
            {
                return [];
            }

            _isRecording = false;
            _mouseHook.InputCaptured -= OnInputCaptured;
            if (_hookStartedByRecorder)
            {
                _mouseHook.Stop();
                _hookStartedByRecorder = false;
            }

            if (_recordKeyboardActive)
            {
                _keyboardHook.InputCaptured -= OnInputCaptured;
                _keyboardHook.Stop();
                _recordKeyboardActive = false;
            }

            channel = _channel;
            consumerTask = _consumerTask;
            _channel = null;
            _consumerTask = null;
        }

        channel?.Writer.TryComplete();

        if (consumerTask is null)
        {
            return [];
        }

        return consumerTask.GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (IsRecording)
        {
            _ = Stop();
        }

        _disposed = true;
    }

    private void OnInputCaptured(object? sender, RawInputEvent rawEvent)
    {
        // Keep the hook callback path allocation-free and lock-free: just enqueue the struct.
        _channel?.Writer.TryWrite(rawEvent);
    }

    private async Task<List<MacroStep>> ConsumeEventsAsync(
        ChannelReader<RawInputEvent> reader,
        bool recordMouseMoves,
        int minimumMoveIntervalMs)
    {
        var steps = new List<MacroStep>();
        var pressedKeys = new HashSet<int>();
        long? lastRecordedTimestamp = null;
        long? lastMoveTimestamp = null;

        await foreach (RawInputEvent ev in reader.ReadAllAsync().ConfigureAwait(false))
        {
            if (ev.ActionType == MacroActionType.Move)
            {
                if (!recordMouseMoves)
                {
                    continue;
                }

                if (lastMoveTimestamp.HasValue && minimumMoveIntervalMs > 0)
                {
                    double sinceLastMove = _timeProvider.GetElapsedMilliseconds(lastMoveTimestamp.Value, ev.TimestampTicks);
                    if (sinceLastMove < minimumMoveIntervalMs)
                    {
                        continue;
                    }
                }

                lastMoveTimestamp = ev.TimestampTicks;
            }
            else if (ev.ActionType == MacroActionType.KeyDown)
            {
                // Skip OS key auto-repeat while a key is already held down.
                if (!pressedKeys.Add(ev.VirtualKey))
                {
                    continue;
                }
            }
            else if (ev.ActionType == MacroActionType.KeyUp)
            {
                pressedKeys.Remove(ev.VirtualKey);
            }

            int delayMs = 0;
            if (lastRecordedTimestamp.HasValue)
            {
                double elapsedMs = _timeProvider.GetElapsedMilliseconds(lastRecordedTimestamp.Value, ev.TimestampTicks);
                delayMs = Math.Max(0, (int)Math.Round(elapsedMs));
            }

            lastRecordedTimestamp = ev.TimestampTicks;

            var step = new MacroStep
            {
                ActionType = ev.ActionType,
                X = ev.X,
                Y = ev.Y,
                WheelDelta = ev.WheelDelta,
                VirtualKey = ev.VirtualKey,
                DelayBeforeMs = delayMs
            };

            steps.Add(step);

            int count = steps.Count;
            _recordedStepCount = count;

            StepCaptured?.Invoke(this, step.Clone());

            if (ev.ActionType != MacroActionType.Move || count % 5 == 0)
            {
                StepCountChanged?.Invoke(this, count);
            }
        }

        return steps;
    }
}
