using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MacroMose.App.Core.Models;

namespace MacroMose.App.ViewModels;

public sealed partial class MacroItemViewModel : ObservableObject
{
    private readonly Action<MacroItemViewModel>? _onBindingChanged;

    public Guid Id { get; }

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private bool _isEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TriggerBadgeText))]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private MouseTriggerButton _triggerButton;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TriggerBadgeText))]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private TriggerActivationMode _activationMode;

    [ObservableProperty]
    private bool _suppressTriggerButton;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private int _repeatCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private bool _isInfiniteRepeat;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryText))]
    private double _playbackSpeed;

    [ObservableProperty]
    private DateTimeOffset _updatedAt;

    public ObservableCollection<MacroStepViewModel> Steps { get; } = [];

    public string TriggerBadgeText => TriggerButton == MouseTriggerButton.None
        ? "Chưa gán nút chuột"
        : $"{MacroDisplayHelper.GetTriggerLabel(TriggerButton)} • {MacroDisplayHelper.GetActivationModeLabel(ActivationMode)}";

    public string SummaryText => $"{Steps.Count} bước • {PlaybackSpeed:0.##}x";

    public MacroItemViewModel(Macro model, Action<MacroItemViewModel>? onBindingChanged = null)
    {
        ArgumentNullException.ThrowIfNull(model);

        _onBindingChanged = onBindingChanged;
        Id = model.Id == Guid.Empty ? Guid.NewGuid() : model.Id;
        _name = string.IsNullOrWhiteSpace(model.Name) ? "Macro mới" : model.Name;
        _isEnabled = model.IsEnabled;
        _triggerButton = model.TriggerButton;
        _activationMode = model.ActivationMode;
        _suppressTriggerButton = model.SuppressTriggerButton;
        _isInfiniteRepeat = model.RepeatCount == -1;
        _repeatCount = _isInfiniteRepeat ? 1 : Math.Max(1, model.RepeatCount);
        _playbackSpeed = model.PlaybackSpeed > 0 ? model.PlaybackSpeed : 1.0;
        _updatedAt = model.UpdatedAt;

        for (int i = 0; i < model.Steps.Count; i++)
        {
            Steps.Add(new MacroStepViewModel(model.Steps[i], i + 1));
        }

        Steps.CollectionChanged += (_, _) => OnPropertyChanged(nameof(SummaryText));
    }

    partial void OnIsEnabledChanged(bool value) => _onBindingChanged?.Invoke(this);

    partial void OnTriggerButtonChanged(MouseTriggerButton value) => _onBindingChanged?.Invoke(this);

    partial void OnActivationModeChanged(TriggerActivationMode value) => _onBindingChanged?.Invoke(this);

    partial void OnSuppressTriggerButtonChanged(bool value) => _onBindingChanged?.Invoke(this);

    partial void OnPlaybackSpeedChanged(double value)
    {
        if (value <= 0)
        {
            PlaybackSpeed = 1.0;
            return;
        }

        _onBindingChanged?.Invoke(this);
    }

    partial void OnRepeatCountChanged(int value)
    {
        if (value < 1)
        {
            RepeatCount = 1;
        }
    }

    public void ReindexSteps()
    {
        for (int i = 0; i < Steps.Count; i++)
        {
            Steps[i].Index = i + 1;
        }

        OnPropertyChanged(nameof(SummaryText));
        _onBindingChanged?.Invoke(this);
    }

    public void ReplaceSteps(IReadOnlyList<MacroStep> newSteps)
    {
        Steps.Clear();
        for (int i = 0; i < newSteps.Count; i++)
        {
            Steps.Add(new MacroStepViewModel(newSteps[i], i + 1));
        }

        OnPropertyChanged(nameof(SummaryText));
        _onBindingChanged?.Invoke(this);
    }

    public Macro ToModel() => new()
    {
        Id = Id,
        Name = string.IsNullOrWhiteSpace(Name) ? "Macro mới" : Name.Trim(),
        IsEnabled = IsEnabled,
        TriggerButton = TriggerButton,
        ActivationMode = ActivationMode,
        SuppressTriggerButton = SuppressTriggerButton,
        RepeatCount = IsInfiniteRepeat ? -1 : Math.Max(1, RepeatCount),
        PlaybackSpeed = PlaybackSpeed > 0 ? PlaybackSpeed : 1.0,
        UpdatedAt = UpdatedAt,
        Steps = Steps.Select(s => s.ToModel()).ToList()
    };
}
