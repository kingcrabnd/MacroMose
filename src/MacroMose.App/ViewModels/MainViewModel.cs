using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroMose.App.Services;

namespace MacroMose.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _subtitle;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetCountCommand))]
    private int _clickCount;

    public MainViewModel(IAppInfoService appInfoService)
    {
        ArgumentNullException.ThrowIfNull(appInfoService);

        _title = appInfoService.AppName;
        _subtitle = $"Phiên bản {appInfoService.Version} • .NET 8 WPF + MVVM";
    }

    [RelayCommand]
    private void IncrementCount()
    {
        ClickCount++;
    }

    [RelayCommand(CanExecute = nameof(CanResetCount))]
    private void ResetCount()
    {
        ClickCount = 0;
    }

    private bool CanResetCount() => ClickCount > 0;
}
