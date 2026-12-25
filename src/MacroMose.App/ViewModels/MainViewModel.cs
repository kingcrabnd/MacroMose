using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Engine;
using MacroMose.App.Core.Models;
using MacroMose.App.Interop;
using MacroMose.App.Services;
using Microsoft.Extensions.Logging;

namespace MacroMose.App.ViewModels;

public enum HotkeySlot
{
    Record,
    Play,
    EmergencyStop
}

public sealed partial class MainViewModel : ObservableObject
{
    private const int RecordHotkeyId = 1001;
    private const int PlayHotkeyId = 1002;
    private const int EmergencyStopHotkeyId = 1003;

    private readonly MacroRecorder _recorder;
    private readonly MacroPlayer _player;
    private readonly MacroTriggerEngine _triggerEngine;
    private readonly IHotkeyManager _hotkeyManager;
    private readonly IMacroRepository _macroRepository;
    private readonly IAppSettingsStore _settingsStore;
    private readonly IDialogService _dialogService;
    private readonly IAppInfoService _appInfoService;
    private readonly ILogger<MainViewModel> _logger;
    private readonly Action<Action> _dispatchToUi;

    private AppSettings _settings = new();
    private bool _isInitializing;
    private bool _suppressAutoSave;
    private int _saveFeedbackVersion;
    private int _settingsFeedbackVersion;
    private List<MacroStep>? _stepsBackupBeforeRecord;
    private bool _createdMacroForCurrentRecord;

    public ObservableCollection<MacroItemViewModel> Macros { get; } = [];

    public IReadOnlyList<MacroActionType> ActionTypes { get; } = Enum.GetValues<MacroActionType>();

    public IReadOnlyList<MouseTriggerButton> TriggerButtons { get; } = Enum.GetValues<MouseTriggerButton>();

    public IReadOnlyList<TriggerActivationMode> ActivationModes { get; } = Enum.GetValues<TriggerActivationMode>();

    public MouseButtonSlotViewModel LeftButtonSlot { get; } =
        new(MouseTriggerButton.Left, "Chuột trái", "Nút nhấn chính bên trái");

    public MouseButtonSlotViewModel RightButtonSlot { get; } =
        new(MouseTriggerButton.Right, "Chuột phải", "Nút nhấn phụ bên phải");

    public MouseButtonSlotViewModel MiddleButtonSlot { get; } =
        new(MouseTriggerButton.Middle, "Nút giữa (Cuộn)", "Nhấn con lăn chuột");

    public MouseButtonSlotViewModel XButton2Slot { get; } =
        new(MouseTriggerButton.XButton2, "Nút hông 5 (Forward)", "Nút ngón cái phía trên");

    public MouseButtonSlotViewModel XButton1Slot { get; } =
        new(MouseTriggerButton.XButton1, "Nút hông 4 (Back)", "Nút ngón cái phía dưới");

    public CrosshairViewModel Crosshair { get; }

    public string AppTitle => _appInfoService.AppName;

    public string VersionText => $"v{_appInfoService.Version}";

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand))]
    [NotifyCanExecuteChangedFor(nameof(DuplicateMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddStepCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddKeyComboCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddMouseClickCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearStepsCommand))]
    private MacroItemViewModel? _selectedMacro;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteStepCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveStepUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveStepDownCommand))]
    private MacroStepViewModel? _selectedStep;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyPropertyChangedFor(nameof(IsRecording))]
    [NotifyPropertyChangedFor(nameof(IsPlaying))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(MainStatusButtonText))]
    [NotifyCanExecuteChangedFor(nameof(StartRecordCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopRecordCommand))]
    [NotifyCanExecuteChangedFor(nameof(PlayCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopPlayCommand))]
    [NotifyCanExecuteChangedFor(nameof(SelectMouseButtonCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(DuplicateMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveMacroCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddStepCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddKeyComboCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddMouseClickCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteStepCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveStepUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveStepDownCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearStepsCommand))]
    private MacroExecutionState _executionState = MacroExecutionState.Idle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MainStatusButtonText))]
    private bool _isListening;

    [ObservableProperty]
    private string _statusText = "Sẵn sàng.";

    [ObservableProperty]
    private string _progressText = string.Empty;

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private bool _showUipiWarning;

    [ObservableProperty]
    private bool _recordKeyboard = true;

    [ObservableProperty]
    private bool _recordMouseMoves;

    [ObservableProperty]
    private int _minimumMoveIntervalMs = 12;

    [ObservableProperty]
    private bool _autoSave = true;

    [ObservableProperty]
    private bool _startListeningOnLaunch;

    [ObservableProperty]
    private string _recordHotkeyText = HotkeyGesture.DefaultRecord.ToDisplayString();

    [ObservableProperty]
    private string _playHotkeyText = HotkeyGesture.DefaultPlay.ToDisplayString();

    [ObservableProperty]
    private string _emergencyStopHotkeyText = HotkeyGesture.DefaultEmergencyStop.ToDisplayString();

    [ObservableProperty]
    private HotkeySlot? _capturingSlot;

    [ObservableProperty]
    private MacroStepViewModel? _capturingStepKey;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    private bool _isSaveConfirmed;

    [ObservableProperty]
    private string _saveFeedbackText = string.Empty;

    public string SaveButtonText => IsSaveConfirmed ? "✓ Đã lưu" : "Lưu macro";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveSettingsButtonText))]
    private bool _isSettingsSaved;

    public string SaveSettingsButtonText => IsSettingsSaved ? "✓ Đã lưu" : "Lưu cài đặt";

    public bool IsIdle => ExecutionState == MacroExecutionState.Idle;

    public bool IsRecording => ExecutionState == MacroExecutionState.Recording;

    public bool IsPlaying => ExecutionState == MacroExecutionState.Playing;

    public bool IsBusy => !IsIdle;

    public string MainStatusButtonText => ExecutionState switch
    {
        MacroExecutionState.Recording => "● Macro: Đang ghi",
        MacroExecutionState.Playing => "▶ Macro: Đang chạy",
        _ when IsListening => "● Macro: Bật",
        _ => "○ Macro: Tắt"
    };

    public MainViewModel(
        MacroRecorder recorder,
        MacroPlayer player,
        MacroTriggerEngine triggerEngine,
        IHotkeyManager hotkeyManager,
        IMacroRepository macroRepository,
        IAppSettingsStore settingsStore,
        IDialogService dialogService,
        IAppInfoService appInfoService,
        CrosshairViewModel crosshair,
        ILogger<MainViewModel> logger,
        Action<Action>? dispatchToUi = null)
    {
        ArgumentNullException.ThrowIfNull(recorder);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(triggerEngine);
        ArgumentNullException.ThrowIfNull(hotkeyManager);
        ArgumentNullException.ThrowIfNull(macroRepository);
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(dialogService);
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(crosshair);
        ArgumentNullException.ThrowIfNull(logger);

        _recorder = recorder;
        _player = player;
        _triggerEngine = triggerEngine;
        _hotkeyManager = hotkeyManager;
        _macroRepository = macroRepository;
        _settingsStore = settingsStore;
        _dialogService = dialogService;
        _appInfoService = appInfoService;
        Crosshair = crosshair;
        _logger = logger;
        _dispatchToUi = dispatchToUi ?? DefaultDispatch;

        _showUipiWarning = !PrivilegeHelper.IsRunningAsAdministrator();
        _recorder.StepCaptured += OnRecorderStepCaptured;
        _triggerEngine.MacroTriggered += OnMacroTriggered;
        _triggerEngine.TriggerPlaybackProgress += OnTriggerPlaybackProgress;
        _triggerEngine.TriggerPlaybackFinished += OnTriggerPlaybackFinished;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _isInitializing = true;
        try
        {
            _settings = await _settingsStore.LoadAsync(cancellationToken);
            ApplySettingsToUi();
            RegisterPersistentHotkeys();

            IReadOnlyList<Macro> savedMacros = await _macroRepository.LoadAllAsync(cancellationToken);
            Macros.Clear();
            foreach (Macro macro in savedMacros)
            {
                Macros.Add(new MacroItemViewModel(macro, OnMacroBindingChanged));
            }

            SyncTriggerBindings();

            if (Macros.Count > 0)
            {
                SelectedMacro = Macros[0];
                StatusText = $"Đã tải {Macros.Count} macro. Chọn nút trên hình chuột để thiết lập hoặc bấm \"Bật / Tắt macro\".";
            }
            else
            {
                StatusText = "Chọn bất kỳ nút nào trên hình chuột để bắt đầu cài đặt macro.";
            }

            if (StartListeningOnLaunch)
            {
                StartListening();
            }
        }
        finally
        {
            _isInitializing = false;
        }
    }

    [RelayCommand]
    private async Task PrimaryStatusActionAsync()
    {
        if (IsRecording)
        {
            await StopRecordAsync();
            return;
        }

        if (IsPlaying)
        {
            StopPlay();
            return;
        }

        if (IsListening)
        {
            StopListening();
        }
        else
        {
            StartListening();
        }
    }

    private void StartListening()
    {
        try
        {
            SyncTriggerBindings();
            _triggerEngine.StartListening();
            IsListening = true;
            StatusText = "Đang lắng nghe nút chuột kích hoạt macro... Bấm nút chuột đã gán để chạy.";
            _logger.LogInformation("Trigger listening started.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể bật chế độ lắng nghe nút chuột.");
            _dialogService.ShowError("Lỗi lắng nghe", ex.Message);
        }
    }

    private void StopListening()
    {
        _triggerEngine.StopListening();
        IsListening = false;
        StatusText = "Đã tắt lắng nghe nút chuột.";
        _logger.LogInformation("Trigger listening stopped.");
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void StartRecord()
    {
        try
        {
            if (SelectedMacro is null)
            {
                var newMacro = new MacroItemViewModel(new Macro
                {
                    Name = $"Macro {DateTime.Now:HH-mm-ss}",
                    TriggerButton = PickUnusedTriggerButton(),
                    ActivationMode = TriggerActivationMode.NoRepeat,
                    SuppressTriggerButton = true,
                    IsEnabled = true
                }, OnMacroBindingChanged);

                Macros.Insert(0, newMacro);
                SelectedMacro = newMacro;
                _stepsBackupBeforeRecord = null;
                _createdMacroForCurrentRecord = true;
            }
            else
            {
                _stepsBackupBeforeRecord = SelectedMacro.Steps.Select(s => s.ToModel()).ToList();
                _createdMacroForCurrentRecord = false;
                SelectedMacro.Steps.Clear();
                SelectedStep = null;
            }

            _recorder.Start(RecordKeyboard, RecordMouseMoves, Math.Max(0, MinimumMoveIntervalMs));
            ExecutionState = MacroExecutionState.Recording;
            RegisterEmergencyStopHotkey();

            ProgressPercent = 0;
            ProgressText = "0 bước đã ghi";
            StatusText = $"Đang ghi phím & chuột (hiển thị trực tiếp)... Bấm {RecordHotkeyText} hoặc {EmergencyStopHotkeyText} để dừng.";
            _logger.LogInformation("Recording started (keyboard={Keyboard}, moves={Moves}).", RecordKeyboard, RecordMouseMoves);
        }
        catch (Exception ex)
        {
            if (SelectedMacro is not null && _stepsBackupBeforeRecord is not null)
            {
                SelectedMacro.ReplaceSteps(_stepsBackupBeforeRecord);
            }
            else if (_createdMacroForCurrentRecord && SelectedMacro is not null)
            {
                Macros.Remove(SelectedMacro);
                SelectedMacro = Macros.FirstOrDefault();
            }

            _stepsBackupBeforeRecord = null;
            _createdMacroForCurrentRecord = false;

            _logger.LogError(ex, "Không thể bắt đầu ghi macro.");
            _dialogService.ShowError("Lỗi ghi macro", $"Không thể bắt đầu ghi:\n{ex.Message}");
            StatusText = "Lỗi khi bắt đầu ghi macro.";
        }
    }

    [RelayCommand(CanExecute = nameof(IsRecording))]
    private async Task StopRecordAsync()
    {
        if (!IsRecording)
        {
            return;
        }

        List<MacroStep> recordedSteps = _recorder.Stop();
        UnregisterEmergencyStopHotkey();
        ExecutionState = MacroExecutionState.Idle;
        ProgressText = string.Empty;

        if (recordedSteps.Count == 0)
        {
            if (SelectedMacro is not null && _stepsBackupBeforeRecord is not null)
            {
                SelectedMacro.ReplaceSteps(_stepsBackupBeforeRecord);
            }
            else if (_createdMacroForCurrentRecord && SelectedMacro is not null)
            {
                Macros.Remove(SelectedMacro);
                SelectedMacro = Macros.FirstOrDefault();
            }

            _stepsBackupBeforeRecord = null;
            _createdMacroForCurrentRecord = false;
            StatusText = "Đã dừng ghi (không có thao tác nào được ghi lại).";
            return;
        }

        _stepsBackupBeforeRecord = null;
        _createdMacroForCurrentRecord = false;

        if (SelectedMacro is not null)
        {
            _suppressAutoSave = true;
            try
            {
                SelectedMacro.ReplaceSteps(recordedSteps);
            }
            finally
            {
                _suppressAutoSave = false;
            }

            SelectedStep = SelectedMacro.Steps.LastOrDefault();
        }

        SyncTriggerBindings();

        if (AutoSave && SelectedMacro is not null)
        {
            await SaveMacroCoreAsync(SelectedMacro);
            StatusText = $"Đã ghi và lưu {recordedSteps.Count} bước vào \"{SelectedMacro.Name}\".";
        }
        else
        {
            StatusText = $"Đã ghi {recordedSteps.Count} bước. Nhớ bấm \"Lưu macro\" để lưu lại.";
        }

        PlayCommand.NotifyCanExecuteChanged();
        ClearStepsCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanPlay))]
    private async Task PlayAsync()
    {
        if (SelectedMacro is null || SelectedMacro.Steps.Count == 0)
        {
            return;
        }

        Macro snapshot = SelectedMacro.ToModel();
        ExecutionState = MacroExecutionState.Playing;
        RegisterEmergencyStopHotkey();

        ProgressPercent = 0;
        ProgressText = "Đang chuẩn bị...";
        StatusText = $"Đang chạy thử \"{snapshot.Name}\"... Bấm {EmergencyStopHotkeyText} để dừng khẩn cấp.";

        var progress = new Progress<PlaybackProgress>(OnPlaybackProgress);
        try
        {
            await _player.PlayAsync(snapshot, progress);
        }
        finally
        {
            UnregisterEmergencyStopHotkey();
            ExecutionState = MacroExecutionState.Idle;
        }
    }

    private bool CanPlay() => IsIdle && SelectedMacro is not null;

    [RelayCommand(CanExecute = nameof(IsPlaying))]
    private void StopPlay()
    {
        if (!IsPlaying)
        {
            return;
        }

        StatusText = "Đang dừng phát macro...";
        _player.Stop();
    }

    private async Task EmergencyStopAsync()
    {
        if (IsRecording)
        {
            await StopRecordAsync();
        }
        else if (IsPlaying)
        {
            StopPlay();
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task SelectMouseButtonAsync(MouseTriggerButton button)
    {
        if (button == MouseTriggerButton.None)
        {
            return;
        }

        MacroItemViewModel? existing = Macros.FirstOrDefault(m => m.TriggerButton == button && m.IsEnabled)
            ?? Macros.FirstOrDefault(m => m.TriggerButton == button);

        if (existing is null)
        {
            existing = new MacroItemViewModel(new Macro
            {
                Name = $"Macro {MacroDisplayHelper.GetTriggerLabel(button)}",
                TriggerButton = button,
                ActivationMode = TriggerActivationMode.NoRepeat,
                SuppressTriggerButton = button != MouseTriggerButton.Left,
                IsEnabled = true
            }, OnMacroBindingChanged);

            Macros.Insert(0, existing);
            SyncTriggerBindings();

            if (AutoSave)
            {
                await SaveMacroCoreAsync(existing);
            }

            StatusText = $"Đã tạo macro mới cho {MacroDisplayHelper.GetTriggerLabel(button)}. Hãy ghi hoặc thêm thao tác.";
        }
        else
        {
            StatusText = $"Đang thiết lập macro cho {MacroDisplayHelper.GetTriggerLabel(button)} (\"{existing.Name}\").";
        }

        SelectedMacro = existing;
        SelectedTabIndex = 1;
    }

    [RelayCommand]
    private void BackToMouseView() => SelectedTabIndex = 0;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CreateMacroAsync()
    {
        var item = new MacroItemViewModel(new Macro
        {
            Name = $"Macro {Macros.Count + 1}",
            TriggerButton = PickUnusedTriggerButton(),
            ActivationMode = TriggerActivationMode.NoRepeat,
            SuppressTriggerButton = true,
            IsEnabled = true
        }, OnMacroBindingChanged);

        Macros.Insert(0, item);
        SelectedMacro = item;
        SyncTriggerBindings();

        if (AutoSave)
        {
            await SaveMacroCoreAsync(item);
        }

        StatusText = $"Đã tạo \"{item.Name}\".";
    }

    [RelayCommand(CanExecute = nameof(CanManipulateSelectedMacro))]
    private async Task DuplicateMacroAsync()
    {
        if (SelectedMacro is null)
        {
            return;
        }

        Macro copyModel = SelectedMacro.ToModel().Clone();
        var copyVm = new MacroItemViewModel(copyModel, OnMacroBindingChanged);
        Macros.Insert(0, copyVm);
        SelectedMacro = copyVm;
        SyncTriggerBindings();

        if (AutoSave)
        {
            await SaveMacroCoreAsync(copyVm);
        }

        StatusText = $"Đã nhân bản thành \"{copyVm.Name}\" (đang tạm tắt để tránh trùng nút).";
    }

    [RelayCommand(CanExecute = nameof(CanManipulateSelectedMacro))]
    private async Task DeleteMacroAsync()
    {
        if (SelectedMacro is null)
        {
            return;
        }

        MacroItemViewModel target = SelectedMacro;
        if (!_dialogService.Confirm("Xoá macro", $"Bạn có chắc muốn xoá \"{target.Name}\" không?"))
        {
            return;
        }

        try
        {
            await _macroRepository.DeleteAsync(target.Id);
            Macros.Remove(target);
            SelectedMacro = Macros.FirstOrDefault();
            SyncTriggerBindings();
            StatusText = $"Đã xoá \"{target.Name}\".";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xoá macro {MacroId}.", target.Id);
            _dialogService.ShowError("Lỗi xoá macro", ex.Message);
        }
    }

    [RelayCommand(CanExecute = nameof(CanManipulateSelectedMacro))]
    private async Task SaveMacroAsync()
    {
        if (SelectedMacro is null)
        {
            return;
        }

        WarnIfDangerousTrigger(SelectedMacro);
        SyncTriggerBindings();
        if (await SaveMacroCoreAsync(SelectedMacro))
        {
            _ = ShowSaveConfirmationAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanManipulateSelectedMacro))]
    private void AddKeyCombo()
    {
        if (SelectedMacro is null)
        {
            return;
        }

        var down = new MacroStepViewModel(new MacroStep
        {
            ActionType = MacroActionType.KeyDown,
            VirtualKey = 0x41, // A
            DelayBeforeMs = 30
        }, SelectedMacro.Steps.Count + 1);

        var up = new MacroStepViewModel(new MacroStep
        {
            ActionType = MacroActionType.KeyUp,
            VirtualKey = 0x41, // A
            DelayBeforeMs = 40
        }, SelectedMacro.Steps.Count + 2);

        SelectedMacro.Steps.Add(down);
        SelectedMacro.Steps.Add(up);
        SelectedMacro.ReindexSteps();
        SelectedStep = down;
        ClearStepsCommand.NotifyCanExecuteChanged();
        StatusText = "Đã thêm cặp Nhấn/Nhả phím. Bấm 'Gán phím' để đổi phím mong muốn.";
    }

    [RelayCommand(CanExecute = nameof(CanManipulateSelectedMacro))]
    private void AddMouseClick()
    {
        if (SelectedMacro is null)
        {
            return;
        }

        var down = new MacroStepViewModel(new MacroStep
        {
            ActionType = MacroActionType.LeftDown,
            X = 0,
            Y = 0,
            DelayBeforeMs = 30
        }, SelectedMacro.Steps.Count + 1);

        var up = new MacroStepViewModel(new MacroStep
        {
            ActionType = MacroActionType.LeftUp,
            X = 0,
            Y = 0,
            DelayBeforeMs = 40
        }, SelectedMacro.Steps.Count + 2);

        SelectedMacro.Steps.Add(down);
        SelectedMacro.Steps.Add(up);
        SelectedMacro.ReindexSteps();
        SelectedStep = down;
        ClearStepsCommand.NotifyCanExecuteChanged();
        StatusText = "Đã thêm cặp Nhấn/Nhả chuột trái tại tâm màn hình (0, 0). Để trống X, Y để click tại chỗ.";
    }

    [RelayCommand(CanExecute = nameof(CanManipulateSelectedMacro))]
    private void AddStep()
    {
        if (SelectedMacro is null)
        {
            return;
        }

        var step = new MacroStep
        {
            ActionType = MacroActionType.KeyDown,
            VirtualKey = 0x20, // Space
            DelayBeforeMs = 50
        };

        var stepVm = new MacroStepViewModel(step, SelectedMacro.Steps.Count + 1);
        SelectedMacro.Steps.Add(stepVm);
        SelectedMacro.ReindexSteps();
        SelectedStep = stepVm;
        ClearStepsCommand.NotifyCanExecuteChanged();
        StatusText = "Đã thêm một bước mới.";
    }

    [RelayCommand(CanExecute = nameof(CanEditSelectedStep))]
    private void DeleteStep()
    {
        if (SelectedMacro is null || SelectedStep is null)
        {
            return;
        }

        int index = SelectedMacro.Steps.IndexOf(SelectedStep);
        if (index < 0)
        {
            return;
        }

        SelectedMacro.Steps.RemoveAt(index);
        SelectedMacro.ReindexSteps();
        SelectedStep = index < SelectedMacro.Steps.Count
            ? SelectedMacro.Steps[index]
            : SelectedMacro.Steps.LastOrDefault();

        ClearStepsCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanMoveStepUp))]
    private void MoveStepUp()
    {
        if (SelectedMacro is null || SelectedStep is null)
        {
            return;
        }

        int index = SelectedMacro.Steps.IndexOf(SelectedStep);
        if (index <= 0)
        {
            return;
        }

        SelectedMacro.Steps.Move(index, index - 1);
        SelectedMacro.ReindexSteps();
        MoveStepUpCommand.NotifyCanExecuteChanged();
        MoveStepDownCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanMoveStepDown))]
    private void MoveStepDown()
    {
        if (SelectedMacro is null || SelectedStep is null)
        {
            return;
        }

        int index = SelectedMacro.Steps.IndexOf(SelectedStep);
        if (index < 0 || index >= SelectedMacro.Steps.Count - 1)
        {
            return;
        }

        SelectedMacro.Steps.Move(index, index + 1);
        SelectedMacro.ReindexSteps();
        MoveStepUpCommand.NotifyCanExecuteChanged();
        MoveStepDownCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanClearSteps))]
    private void ClearSteps()
    {
        if (SelectedMacro is null || SelectedMacro.Steps.Count == 0)
        {
            return;
        }

        if (!_dialogService.Confirm("Xoá tất cả bước", $"Xoá toàn bộ {SelectedMacro.Steps.Count} bước trong \"{SelectedMacro.Name}\"?"))
        {
            return;
        }

        SelectedMacro.Steps.Clear();
        SelectedMacro.ReindexSteps();
        SelectedStep = null;
        ClearStepsCommand.NotifyCanExecuteChanged();
        StatusText = "Đã xoá toàn bộ các bước.";
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        _settings.RecordKeyboard = RecordKeyboard;
        _settings.RecordMouseMoves = RecordMouseMoves;
        _settings.MinimumMoveIntervalMs = Math.Max(0, MinimumMoveIntervalMs);
        _settings.AutoSave = AutoSave;
        _settings.StartListeningOnLaunch = StartListeningOnLaunch;
        _settings.Crosshair = Crosshair.ToSettings();

        try
        {
            await _settingsStore.SaveAsync(_settings);
            StatusText = "Đã lưu cài đặt.";
            _ = ShowSettingsSavedConfirmationAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể lưu cài đặt.");
            _dialogService.ShowError("Lỗi lưu cài đặt", ex.Message);
        }
    }

    [RelayCommand]
    private void DismissUipiWarning() => ShowUipiWarning = false;

    public void BeginHotkeyCapture(HotkeySlot slot)
    {
        CapturingStepKey = null;
        CapturingSlot = slot;
        StatusText = "Nhấn tổ hợp phím mới để gán phím tắt...";
    }

    public void BeginStepKeyCapture(MacroStepViewModel step)
    {
        if (!IsIdle || !step.IsKeyboardAction)
        {
            return;
        }

        CapturingSlot = null;
        CapturingStepKey = step;
        StatusText = "Nhấn một phím bất kỳ trên bàn phím để gán cho bước này...";
    }

    public void ApplyCapturedStepKey(int virtualKey)
    {
        if (CapturingStepKey is null)
        {
            return;
        }

        MacroStepViewModel target = CapturingStepKey;
        CapturingStepKey = null;
        target.VirtualKey = virtualKey;
        SyncTriggerBindings();
        StatusText = $"Đã gán phím: {MacroDisplayHelper.FormatVirtualKey(virtualKey)}.";
    }

    public async Task ApplyCapturedHotkeyAsync(HotkeySlot slot, HotkeyGesture gesture)
    {
        CapturingSlot = null;

        if (slot == HotkeySlot.Record && gesture == _settings.PlayHotkey ||
            slot == HotkeySlot.Play && gesture == _settings.RecordHotkey)
        {
            _dialogService.ShowWarning("Trùng phím tắt", "Phím tắt Ghi và Phát không được giống nhau.");
            return;
        }

        switch (slot)
        {
            case HotkeySlot.Record:
                _settings.RecordHotkey = gesture;
                break;
            case HotkeySlot.Play:
                _settings.PlayHotkey = gesture;
                break;
            case HotkeySlot.EmergencyStop:
                _settings.EmergencyStopHotkey = gesture;
                break;
        }

        ApplySettingsToUi();
        RegisterPersistentHotkeys();

        if (IsBusy)
        {
            RegisterEmergencyStopHotkey();
        }

        await SaveSettingsAsync();
        StatusText = $"Đã cập nhật phím tắt: {gesture.ToDisplayString()}.";
    }

    private bool CanManipulateSelectedMacro() => IsIdle && SelectedMacro is not null;

    private bool CanEditSelectedStep() => IsIdle && SelectedMacro is not null && SelectedStep is not null;

    private bool CanMoveStepUp() => IsIdle && SelectedMacro is not null && SelectedStep is not null && SelectedMacro.Steps.IndexOf(SelectedStep) > 0;

    private bool CanMoveStepDown() => IsIdle && SelectedMacro is not null && SelectedStep is not null && SelectedMacro.Steps.IndexOf(SelectedStep) < SelectedMacro.Steps.Count - 1;

    private bool CanClearSteps() => IsIdle && SelectedMacro is not null && SelectedMacro.Steps.Count > 0;

    private void OnMacroBindingChanged(MacroItemViewModel item)
    {
        if (_isInitializing || _suppressAutoSave)
        {
            return;
        }

        SyncTriggerBindings();
        if (AutoSave)
        {
            _ = SaveMacroCoreAsync(item);
        }
    }

    private void SyncTriggerBindings()
    {
        _triggerEngine.UpdateBindings(Macros.Select(m => m.ToModel()));
        RefreshMouseSlots();
    }

    private void RefreshMouseSlots()
    {
        MouseButtonSlotViewModel[] slots =
        [
            LeftButtonSlot,
            RightButtonSlot,
            MiddleButtonSlot,
            XButton2Slot,
            XButton1Slot
        ];

        foreach (MouseButtonSlotViewModel slot in slots)
        {
            MacroItemViewModel? assigned = Macros.FirstOrDefault(m => m.TriggerButton == slot.Button && m.IsEnabled)
                ?? Macros.FirstOrDefault(m => m.TriggerButton == slot.Button);
            slot.UpdateFromMacro(assigned);
        }
    }

    private MouseTriggerButton PickUnusedTriggerButton()
    {
        var used = Macros
            .Where(m => m.IsEnabled)
            .Select(m => m.TriggerButton)
            .ToHashSet();

        MouseTriggerButton[] preferred =
        [
            MouseTriggerButton.XButton1,
            MouseTriggerButton.XButton2,
            MouseTriggerButton.Middle
        ];

        return preferred.FirstOrDefault(b => !used.Contains(b));
    }

    private void WarnIfDangerousTrigger(MacroItemViewModel item)
    {
        if (item.IsEnabled && item.TriggerButton == MouseTriggerButton.Left && item.SuppressTriggerButton)
        {
            _dialogService.ShowWarning(
                "Cảnh báo nút chuột trái",
                "Bạn đang gán và chặn nút Chuột trái. Khi bật Lắng nghe, thao tác click bình thường sẽ bị chặn. Dùng phím dừng khẩn cấp hoặc tắt Lắng nghe để khôi phục.");
        }
    }

    private async Task<bool> SaveMacroCoreAsync(MacroItemViewModel item)
    {
        try
        {
            Macro model = item.ToModel();
            await _macroRepository.SaveAsync(model);
            item.UpdatedAt = model.UpdatedAt;
            RefreshMouseSlots();
            StatusText = $"Đã lưu \"{item.Name}\" ({item.Steps.Count} bước).";
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể lưu macro {MacroId}.", item.Id);
            _dialogService.ShowError("Lỗi lưu macro", ex.Message);
            return false;
        }
    }

    private async Task ShowSaveConfirmationAsync()
    {
        int version = ++_saveFeedbackVersion;
        IsSaveConfirmed = true;
        SaveFeedbackText = $"✓ Đã lưu lúc {DateTime.Now:HH:mm:ss}";

        await Task.Delay(2500);
        if (_saveFeedbackVersion == version)
        {
            IsSaveConfirmed = false;
            SaveFeedbackText = string.Empty;
        }
    }

    private async Task ShowSettingsSavedConfirmationAsync()
    {
        int version = ++_settingsFeedbackVersion;
        IsSettingsSaved = true;

        await Task.Delay(2500);
        if (_settingsFeedbackVersion == version)
        {
            IsSettingsSaved = false;
        }
    }

    partial void OnSelectedMacroChanged(MacroItemViewModel? value)
    {
        _saveFeedbackVersion++;
        IsSaveConfirmed = false;
        SaveFeedbackText = string.Empty;
    }

    private void ApplySettingsToUi()
    {
        RecordKeyboard = _settings.RecordKeyboard;
        RecordMouseMoves = _settings.RecordMouseMoves;
        MinimumMoveIntervalMs = _settings.MinimumMoveIntervalMs;
        AutoSave = _settings.AutoSave;
        StartListeningOnLaunch = _settings.StartListeningOnLaunch;
        RecordHotkeyText = _settings.RecordHotkey.ToDisplayString();
        PlayHotkeyText = _settings.PlayHotkey.ToDisplayString();
        EmergencyStopHotkeyText = _settings.EmergencyStopHotkey.ToDisplayString();
        Crosshair.LoadFrom(_settings.Crosshair ?? new CrosshairSettings());
    }

    private void RegisterPersistentHotkeys()
    {
        bool recordOk = _hotkeyManager.TryRegister(RecordHotkeyId, _settings.RecordHotkey, () => _dispatchToUi(ToggleRecord));
        bool playOk = _hotkeyManager.TryRegister(PlayHotkeyId, _settings.PlayHotkey, () => _dispatchToUi(TogglePlay));

        if (!recordOk || !playOk)
        {
            StatusText = "Cảnh báo: Một số phím tắt toàn cục có thể đang bị ứng dụng khác chiếm.";
            _logger.LogWarning("Failed to register global hotkeys (recordOk={RecordOk}, playOk={PlayOk}).", recordOk, playOk);
        }
    }

    private void RegisterEmergencyStopHotkey() =>
        _hotkeyManager.TryRegister(
            EmergencyStopHotkeyId,
            _settings.EmergencyStopHotkey,
            () => _dispatchToUi(() => _ = EmergencyStopAsync()));

    private void UnregisterEmergencyStopHotkey() => _hotkeyManager.Unregister(EmergencyStopHotkeyId);

    private void ToggleRecord()
    {
        if (IsRecording)
        {
            _ = StopRecordAsync();
        }
        else if (IsIdle)
        {
            StartRecord();
        }
    }

    private void TogglePlay()
    {
        if (IsPlaying)
        {
            StopPlay();
        }
        else if (IsIdle && SelectedMacro is not null && SelectedMacro.Steps.Count > 0)
        {
            _ = PlayAsync();
        }
    }

    private void OnRecorderStepCaptured(object? sender, MacroStep step)
    {
        _dispatchToUi(() =>
        {
            if (!IsRecording || SelectedMacro is null)
            {
                return;
            }

            var stepVm = new MacroStepViewModel(step, SelectedMacro.Steps.Count + 1);
            SelectedMacro.Steps.Add(stepVm);
            SelectedStep = stepVm;
            ProgressText = $"{SelectedMacro.Steps.Count} bước đã ghi";
        });
    }

    private void OnMacroTriggered(object? sender, Macro macro)
    {
        _dispatchToUi(() =>
        {
            ExecutionState = MacroExecutionState.Playing;
            RegisterEmergencyStopHotkey();
            StatusText = $"Nút {MacroDisplayHelper.GetTriggerLabel(macro.TriggerButton)} → Đang chạy \"{macro.Name}\"...";
        });
    }

    private void OnTriggerPlaybackProgress(object? sender, PlaybackProgress p) =>
        _dispatchToUi(() => OnPlaybackProgress(p));

    private void OnTriggerPlaybackFinished(object? sender, Macro macro)
    {
        _dispatchToUi(() =>
        {
            UnregisterEmergencyStopHotkey();
            ExecutionState = MacroExecutionState.Idle;
            if (IsListening)
            {
                StatusText = $"Đã chạy xong \"{macro.Name}\". Đang tiếp tục lắng nghe...";
            }
        });
    }

    private void OnPlaybackProgress(PlaybackProgress p)
    {
        if (p.ErrorMessage is not null)
        {
            StatusText = $"Lỗi khi phát macro: {p.ErrorMessage}";
            ProgressText = string.Empty;
            ProgressPercent = 0;
            _logger.LogError("Playback error: {Error}", p.ErrorMessage);
            return;
        }

        if (p.IsCancelled)
        {
            StatusText = "Đã dừng macro.";
            ProgressText = string.Empty;
            ProgressPercent = 0;
            return;
        }

        if (p.IsCompleted)
        {
            StatusText = $"Đã phát xong ({p.CurrentIteration} lần).";
            ProgressText = string.Empty;
            ProgressPercent = 100;
            return;
        }

        string iterationLabel = p.TotalIterations == -1
            ? $"Lần {p.CurrentIteration} (lặp)"
            : $"Lần {p.CurrentIteration}/{p.TotalIterations}";

        ProgressText = $"{iterationLabel} • Bước {p.CurrentStepIndex}/{p.TotalSteps}";
        ProgressPercent = p.TotalSteps > 0 ? p.CurrentStepIndex * 100.0 / p.TotalSteps : 0;
    }

    private static void DefaultDispatch(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            if (dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.BeginInvoke(action);
            }
        }
        else
        {
            action();
        }
    }
}
