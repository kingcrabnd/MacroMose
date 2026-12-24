using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Abstractions;

public interface IInputSimulator
{
    void MoveTo(int x, int y);

    void MouseDown(MouseButtonKind button);

    void MouseUp(MouseButtonKind button);

    void Scroll(int delta);

    void KeyDown(int virtualKey);

    void KeyUp(int virtualKey);
}
