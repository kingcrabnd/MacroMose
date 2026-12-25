using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Abstractions;

public interface IMouseHook : IDisposable
{
    event EventHandler<RawInputEvent>? InputCaptured;

    /// <summary>
    /// Optional ultra-fast filter invoked synchronously in the hook callback for button down/up events.
    /// Return true to suppress the event from reaching Windows/target applications.
    /// </summary>
    Func<MouseTriggerButton, bool, bool>? ButtonFilter { get; set; }

    bool IsRunning { get; }

    void Start();

    void Stop();
}
