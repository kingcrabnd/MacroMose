using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Engine;

/// <summary>
/// Logitech G HUB-style trigger engine that listens globally for assigned mouse buttons
/// and dispatches mixed keyboard/mouse macros on a background thread.
/// Supports NoRepeat, RepeatWhileHolding, and Toggle modes, plus synchronous button suppression.
/// </summary>
public sealed class MacroTriggerEngine : IDisposable
{
    private readonly IMouseHook _mouseHook;
    private readonly MacroPlayer _player;
    private readonly Func<bool> _canTrigger;
    private readonly object _holdLock = new();
    private readonly HashSet<MouseTriggerButton> _heldButtons = [];

    private IReadOnlyDictionary<MouseTriggerButton, Macro> _bindings =
        new Dictionary<MouseTriggerButton, Macro>();

    private bool _isListening;
    private bool _disposed;

    public MacroTriggerEngine(IMouseHook mouseHook, MacroPlayer player, Func<bool>? canTrigger = null)
    {
        ArgumentNullException.ThrowIfNull(mouseHook);
        ArgumentNullException.ThrowIfNull(player);

        _mouseHook = mouseHook;
        _player = player;
        _canTrigger = canTrigger ?? (() => true);
    }

    public bool IsListening => _isListening;

    public event EventHandler<Macro>? MacroTriggered;

    public event EventHandler<PlaybackProgress>? TriggerPlaybackProgress;

    public event EventHandler<Macro>? TriggerPlaybackFinished;

    public void UpdateBindings(IEnumerable<Macro> macros)
    {
        ArgumentNullException.ThrowIfNull(macros);

        var next = new Dictionary<MouseTriggerButton, Macro>();
        foreach (Macro macro in macros)
        {
            if (macro.IsEnabled &&
                macro.TriggerButton != MouseTriggerButton.None &&
                macro.Steps.Count > 0)
            {
                // Keep first enabled macro per trigger button if duplicated.
                next.TryAdd(macro.TriggerButton, macro);
            }
        }

        // Atomic reference swap so hook callback reads bindings without locks.
        Volatile.Write(ref _bindings, next);
    }

    public void StartListening()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_isListening)
        {
            return;
        }

        _mouseHook.ButtonFilter = OnMouseButton;
        _mouseHook.Start();
        _isListening = true;
    }

    public void StopListening()
    {
        if (!_isListening)
        {
            return;
        }

        _isListening = false;
        _mouseHook.ButtonFilter = null;
        _mouseHook.Stop();

        lock (_holdLock)
        {
            _heldButtons.Clear();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopListening();
        _disposed = true;
    }

    /// <summary>
    /// Runs synchronously inside WH_MOUSE_LL callback — MUST stay ultra-fast and never block!
    /// </summary>
    private bool OnMouseButton(MouseTriggerButton button, bool isDown)
    {
        if (!_isListening || !_canTrigger())
        {
            return false;
        }

        IReadOnlyDictionary<MouseTriggerButton, Macro> bindings = Volatile.Read(ref _bindings);
        if (!bindings.TryGetValue(button, out Macro? macro))
        {
            return false;
        }

        if (isDown)
        {
            bool isFirstDown;
            lock (_holdLock)
            {
                isFirstDown = _heldButtons.Add(button);
            }

            if (isFirstDown)
            {
                ThreadPool.QueueUserWorkItem(_ => HandleTriggerDown(macro, button));
            }
        }
        else
        {
            lock (_holdLock)
            {
                _heldButtons.Remove(button);
            }

            if (macro.ActivationMode == TriggerActivationMode.RepeatWhileHolding)
            {
                ThreadPool.QueueUserWorkItem(_ => HandleHoldRelease(macro));
            }
        }

        return macro.SuppressTriggerButton;
    }

    private void HandleTriggerDown(Macro macro, MouseTriggerButton button)
    {
        if (!_isListening || !_canTrigger())
        {
            return;
        }

        switch (macro.ActivationMode)
        {
            case TriggerActivationMode.NoRepeat:
                if (_player.IsPlaying)
                {
                    return;
                }

                StartMacroPlayback(macro, repeatCountOverride: 1);
                break;

            case TriggerActivationMode.RepeatWhileHolding:
                // Guard against race where user already released before ThreadPool ran this item.
                lock (_holdLock)
                {
                    if (!_heldButtons.Contains(button))
                    {
                        return;
                    }
                }

                if (_player.IsPlaying)
                {
                    return;
                }

                StartMacroPlayback(macro, repeatCountOverride: -1);
                break;

            case TriggerActivationMode.Toggle:
                if (_player.IsPlaying && _player.ActiveMacroId == macro.Id)
                {
                    _player.Stop();
                    return;
                }

                if (_player.IsPlaying)
                {
                    return;
                }

                StartMacroPlayback(macro, repeatCountOverride: -1);
                break;
        }
    }

    private void HandleHoldRelease(Macro macro)
    {
        if (_player.IsPlaying && _player.ActiveMacroId == macro.Id)
        {
            _player.Stop();
        }
    }

    private void StartMacroPlayback(Macro macro, int repeatCountOverride)
    {
        var progress = new Progress<PlaybackProgress>(p => TriggerPlaybackProgress?.Invoke(this, p));
        Task playTask;
        try
        {
            playTask = _player.PlayAsync(macro, progress, repeatCountOverride);
        }
        catch
        {
            TriggerPlaybackFinished?.Invoke(this, macro);
            return;
        }

        // Re-check hold state after PlayAsync sets _activeCts so ultra-fast tap releases never leak an infinite loop.
        if (macro.ActivationMode == TriggerActivationMode.RepeatWhileHolding)
        {
            bool stillHeld;
            lock (_holdLock)
            {
                stillHeld = _heldButtons.Contains(macro.TriggerButton);
            }

            if (!stillHeld && _player.ActiveMacroId == macro.Id)
            {
                _player.Stop();
            }
        }

        MacroTriggered?.Invoke(this, macro);

        _ = playTask.ContinueWith(
            _ => TriggerPlaybackFinished?.Invoke(this, macro),
            TaskScheduler.Default);
    }
}
