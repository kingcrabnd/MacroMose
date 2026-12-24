using CommunityToolkit.Mvvm.ComponentModel;
using MacroMose.App.Core.Models;

namespace MacroMose.App.ViewModels;

public sealed partial class MacroStepViewModel : ObservableObject
{
    [ObservableProperty]
    private int _index;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKeyboardAction))]
    [NotifyPropertyChangedFor(nameof(KeyDisplayText))]
    [NotifyPropertyChangedFor(nameof(DetailText))]
    private MacroActionType _actionType;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DetailText))]
    private int _x;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DetailText))]
    private int _y;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DetailText))]
    private int _wheelDelta;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeyDisplayText))]
    [NotifyPropertyChangedFor(nameof(DetailText))]
    private int _virtualKey;

    [ObservableProperty]
    private int _delayBeforeMs;

    public bool IsKeyboardAction => ActionType is MacroActionType.KeyDown or MacroActionType.KeyUp;

    public string KeyDisplayText => IsKeyboardAction ? MacroDisplayHelper.FormatVirtualKey(VirtualKey) : "-";

    public string DetailText => ActionType switch
    {
        MacroActionType.KeyDown or MacroActionType.KeyUp => MacroDisplayHelper.FormatVirtualKey(VirtualKey),
        MacroActionType.Wheel => $"Delta {WheelDelta}",
        MacroActionType.Move => $"({X}, {Y})",
        _ when X == 0 && Y == 0 => "Tại vị trí chuột",
        _ => $"({X}, {Y})"
    };

    public MacroStepViewModel(MacroStep step, int index)
    {
        ArgumentNullException.ThrowIfNull(step);

        _index = index;
        _actionType = step.ActionType;
        _x = step.X;
        _y = step.Y;
        _wheelDelta = step.WheelDelta;
        _virtualKey = step.VirtualKey;
        _delayBeforeMs = Math.Max(0, step.DelayBeforeMs);
    }

    public MacroStep ToModel() => new()
    {
        ActionType = ActionType,
        X = X,
        Y = Y,
        WheelDelta = WheelDelta,
        VirtualKey = VirtualKey,
        DelayBeforeMs = Math.Max(0, DelayBeforeMs)
    };
}
