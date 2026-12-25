using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Abstractions;

public interface IHotkeyManager : IDisposable
{
    bool TryRegister(int id, HotkeyGesture gesture, Action callback);

    void Unregister(int id);

    void UnregisterAll();
}
