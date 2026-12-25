using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Abstractions;

public interface IKeyboardHook : IDisposable
{
    event EventHandler<RawInputEvent>? InputCaptured;

    bool IsRunning { get; }

    void Start();

    void Stop();
}
