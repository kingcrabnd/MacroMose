using CommunityToolkit.Mvvm.ComponentModel;
using MacroMose.App.Core.Models;

namespace MacroMose.App.ViewModels;

/// <summary>
/// Represents one clickable button slot on the interactive visual mouse diagram.
/// </summary>
public sealed partial class MouseButtonSlotViewModel : ObservableObject
{
    public MouseTriggerButton Button { get; }

    public string Title { get; }

    public string Hint { get; }

    [ObservableProperty]
    private string _assignedMacroName = "Chưa gán macro";

    [ObservableProperty]
    private string _statusDetail = "Bấm để thiết lập";

    [ObservableProperty]
    private bool _hasMacro;

    [ObservableProperty]
    private bool _isActive;

    public MouseButtonSlotViewModel(MouseTriggerButton button, string title, string hint)
    {
        Button = button;
        Title = title;
        Hint = hint;
    }

    public void UpdateFromMacro(MacroItemViewModel? macro)
    {
        if (macro is null)
        {
            HasMacro = false;
            IsActive = false;
            AssignedMacroName = "Chưa gán macro";
            StatusDetail = "Bấm để thiết lập";
            return;
        }

        HasMacro = true;
        IsActive = macro.IsEnabled && macro.Steps.Count > 0;
        AssignedMacroName = macro.Name;

        string mode = MacroDisplayHelper.GetActivationModeLabel(macro.ActivationMode);
        if (!macro.IsEnabled)
        {
            StatusDetail = $"Đang tắt • {macro.Steps.Count} bước";
        }
        else if (macro.Steps.Count == 0)
        {
            StatusDetail = "Chưa có thao tác • Bấm để ghi";
        }
        else
        {
            StatusDetail = $"{macro.Steps.Count} bước • {mode}";
        }
    }
}
