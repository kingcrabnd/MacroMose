using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;
using MacroMose.App.Services;

namespace MacroMose.App.Tests;

internal sealed class FakeMouseHook : IMouseHook
{
    public event EventHandler<RawInputEvent>? InputCaptured;

    public Func<MouseTriggerButton, bool, bool>? ButtonFilter { get; set; }

    public bool IsRunning { get; private set; }

    public void Start() => IsRunning = true;

    public void Stop() => IsRunning = false;

    public void Emit(MacroActionType actionType, int x, int y, long timestampMs, int wheelDelta = 0)
    {
        InputCaptured?.Invoke(this, new RawInputEvent(actionType, x, y, wheelDelta, VirtualKey: 0, timestampMs));
    }

    public bool SimulateTriggerButton(MouseTriggerButton button, bool isDown) =>
        ButtonFilter?.Invoke(button, isDown) ?? false;

    public void Dispose() => Stop();
}

internal sealed class FakeKeyboardHook : IKeyboardHook
{
    public event EventHandler<RawInputEvent>? InputCaptured;

    public bool IsRunning { get; private set; }

    public void Start() => IsRunning = true;

    public void Stop() => IsRunning = false;

    public void EmitKey(MacroActionType actionType, int virtualKey, long timestampMs)
    {
        InputCaptured?.Invoke(this, new RawInputEvent(actionType, 0, 0, 0, virtualKey, timestampMs));
    }

    public void Dispose() => Stop();
}

internal sealed class FakeTimeProvider : ITimeProvider
{
    public long CurrentTimestampMs { get; set; }

    public List<double> WaitedMilliseconds { get; } = [];

    public Action<double>? OnWait { get; set; }

    public long GetTimestamp() => CurrentTimestampMs;

    public long TimestampFrequency => 1000;

    public double GetElapsedMilliseconds(long startTimestamp, long endTimestamp) => endTimestamp - startTimestamp;

    public void WaitMilliseconds(double milliseconds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        WaitedMilliseconds.Add(milliseconds);
        OnWait?.Invoke(milliseconds);
        cancellationToken.ThrowIfCancellationRequested();
    }
}

internal sealed class RecordingInputSimulator : IInputSimulator
{
    public List<string> Actions { get; } = [];

    public HashSet<MouseButtonKind> PressedMouseButtons { get; } = [];

    public HashSet<int> PressedKeys { get; } = [];

    public Action? OnAction { get; set; }

    public void MoveTo(int x, int y)
    {
        OnAction?.Invoke();
        Actions.Add($"Move({x},{y})");
    }

    public void MouseDown(MouseButtonKind button)
    {
        OnAction?.Invoke();
        PressedMouseButtons.Add(button);
        Actions.Add($"MouseDown({button})");
    }

    public void MouseUp(MouseButtonKind button)
    {
        OnAction?.Invoke();
        PressedMouseButtons.Remove(button);
        Actions.Add($"MouseUp({button})");
    }

    public void Scroll(int delta)
    {
        OnAction?.Invoke();
        Actions.Add($"Scroll({delta})");
    }

    public void KeyDown(int virtualKey)
    {
        OnAction?.Invoke();
        PressedKeys.Add(virtualKey);
        Actions.Add($"KeyDown({virtualKey})");
    }

    public void KeyUp(int virtualKey)
    {
        OnAction?.Invoke();
        PressedKeys.Remove(virtualKey);
        Actions.Add($"KeyUp({virtualKey})");
    }
}

internal sealed class FakeHotkeyManager : IHotkeyManager
{
    public Dictionary<int, (HotkeyGesture Gesture, Action Callback)> Registered { get; } = [];

    public bool TryRegister(int id, HotkeyGesture gesture, Action callback)
    {
        Registered[id] = (gesture, callback);
        return true;
    }

    public void Unregister(int id) => Registered.Remove(id);

    public void UnregisterAll() => Registered.Clear();

    public void Dispose() => UnregisterAll();
}

internal sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;

    public string? OpenJsonResult { get; set; }

    public string? SaveJsonResult { get; set; }

    public List<string> Errors { get; } = [];

    public List<string> Warnings { get; } = [];

    public void ShowInfo(string title, string message)
    {
    }

    public void ShowWarning(string title, string message) => Warnings.Add(message);

    public void ShowError(string title, string message) => Errors.Add(message);

    public bool Confirm(string title, string message) => ConfirmResult;

    public string? ShowOpenJsonDialog(string title) => OpenJsonResult;

    public string? ShowSaveJsonDialog(string title, string defaultFileName) => SaveJsonResult;
}

internal sealed class FakeAppInfoService : IAppInfoService
{
    public string AppName => "MacroMose Test";

    public string Version => "0.2.0";
}

internal sealed class InMemoryMacroRepository : IMacroRepository
{
    private readonly Dictionary<Guid, Macro> _store = [];

    public Task<IReadOnlyList<Macro>> LoadAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Macro>>(_store.Values.Select(m => m.Clone(m.Name)).ToList());

    public Task SaveAsync(Macro macro, CancellationToken cancellationToken = default)
    {
        _store[macro.Id] = macro;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.Remove(id);
        return Task.CompletedTask;
    }

    public Task ExportAsync(Macro macro, string filePath, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<Macro> ImportAsync(string filePath, CancellationToken cancellationToken = default) =>
        Task.FromResult(new Macro { Name = "Imported" });
}

internal sealed class InMemorySettingsStore : IAppSettingsStore
{
    public AppSettings Settings { get; set; } = new();

    public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Settings);

    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        Settings = settings;
        return Task.CompletedTask;
    }
}
