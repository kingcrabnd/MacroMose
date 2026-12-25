using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Abstractions;

public interface ICrosshairOverlayService : IDisposable
{
    void Apply(CrosshairSettings settings);

    void Hide();
}
