using MacroMose.App.Core.Engine;
using MacroMose.App.Core.Models;
using MacroMose.App.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace MacroMose.App.Tests;

public sealed class MainViewModelTests
{
    private static MainViewModel CreateViewModel(
        FakeMouseHook? mouseHook = null,
        FakeKeyboardHook? keyboardHook = null,
        RecordingInputSimulator? simulator = null,
        InMemoryMacroRepository? repository = null,
        FakeDialogService? dialogs = null)
    {
        FakeMouseHook hook = mouseHook ?? new FakeMouseHook();
        FakeKeyboardHook kbHook = keyboardHook ?? new FakeKeyboardHook();
        var time = new FakeTimeProvider();
        var recorder = new MacroRecorder(hook, kbHook, time);
        var player = new MacroPlayer(simulator ?? new RecordingInputSimulator(), time);
        var triggerEngine = new MacroTriggerEngine(hook, player, () => !recorder.IsRecording);

        return new MainViewModel(
            recorder,
            player,
            triggerEngine,
            new FakeHotkeyManager(),
            repository ?? new InMemoryMacroRepository(),
            new InMemorySettingsStore(),
            dialogs ?? new FakeDialogService(),
            new FakeAppInfoService(),
            new CrosshairViewModel(new FakeCrosshairOverlayService()),
            NullLogger<MainViewModel>.Instance,
            dispatchToUi: action => action());
    }

    [Fact]
    public async Task CreateDuplicateAndDeleteMacro_UpdatesCollection()
    {
        var repository = new InMemoryMacroRepository();
        var dialogs = new FakeDialogService { ConfirmResult = true };
        MainViewModel vm = CreateViewModel(repository: repository, dialogs: dialogs);

        await vm.InitializeAsync();
        Assert.Empty(vm.Macros);

        await vm.CreateMacroCommand.ExecuteAsync(null);
        Assert.Single(vm.Macros);
        Assert.Equal(MouseTriggerButton.XButton1, vm.SelectedMacro!.TriggerButton);

        await vm.DuplicateMacroCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.Macros.Count);
        Assert.False(vm.SelectedMacro.IsEnabled); // Cloned macro starts disabled to avoid trigger conflict

        await vm.DeleteMacroCommand.ExecuteAsync(null);
        Assert.Single(vm.Macros);
    }

    [Fact]
    public async Task QuickAddCommands_AddKeyComboAndMouseClickAndAssignKey()
    {
        MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        await vm.CreateMacroCommand.ExecuteAsync(null);

        vm.AddKeyComboCommand.Execute(null);
        Assert.Equal(2, vm.SelectedMacro!.Steps.Count);
        Assert.Equal(MacroActionType.KeyDown, vm.SelectedMacro.Steps[0].ActionType);
        Assert.Equal(MacroActionType.KeyUp, vm.SelectedMacro.Steps[1].ActionType);

        vm.BeginStepKeyCapture(vm.SelectedMacro.Steps[0]);
        vm.ApplyCapturedStepKey(0x20); // Space
        Assert.Equal(0x20, vm.SelectedMacro.Steps[0].VirtualKey);
        Assert.Equal("Space", vm.SelectedMacro.Steps[0].KeyDisplayText);

        vm.AddMouseClickCommand.Execute(null);
        Assert.Equal(4, vm.SelectedMacro.Steps.Count);
    }

    [Fact]
    public async Task ApplyCapturedHotkey_RejectsDuplicateRecordAndPlayHotkey()
    {
        var dialogs = new FakeDialogService();
        MainViewModel vm = CreateViewModel(dialogs: dialogs);
        await vm.InitializeAsync();

        await vm.ApplyCapturedHotkeyAsync(HotkeySlot.Play, HotkeyGesture.DefaultRecord);

        Assert.Single(dialogs.Warnings);
        Assert.Equal(HotkeyGesture.DefaultPlay.ToDisplayString(), vm.PlayHotkeyText);
    }

    [Fact]
    public async Task Recording_StreamsCapturedStepsLiveBeforeStop()
    {
        var mouseHook = new FakeMouseHook();
        var keyboardHook = new FakeKeyboardHook();
        MainViewModel vm = CreateViewModel(mouseHook: mouseHook, keyboardHook: keyboardHook);
        await vm.InitializeAsync();

        vm.StartRecordCommand.Execute(null);
        Assert.True(vm.IsRecording);
        Assert.NotNull(vm.SelectedMacro);

        var twoStepsAppeared = new TaskCompletionSource();
        vm.SelectedMacro!.Steps.CollectionChanged += (_, _) =>
        {
            if (vm.SelectedMacro.Steps.Count >= 2)
            {
                twoStepsAppeared.TrySetResult();
            }
        };

        keyboardHook.EmitKey(MacroActionType.KeyDown, 0x41, timestampMs: 100);
        mouseHook.Emit(MacroActionType.LeftDown, 300, 400, timestampMs: 150);

        await twoStepsAppeared.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(2, vm.SelectedMacro.Steps.Count);
        Assert.Equal(MacroActionType.KeyDown, vm.SelectedMacro.Steps[0].ActionType);
        Assert.Equal(0x41, vm.SelectedMacro.Steps[0].VirtualKey);
        Assert.Equal(MacroActionType.LeftDown, vm.SelectedMacro.Steps[1].ActionType);
        Assert.Equal(300, vm.SelectedMacro.Steps[1].X);
        Assert.Equal(400, vm.SelectedMacro.Steps[1].Y);

        await vm.StopRecordCommand.ExecuteAsync(null);
        Assert.False(vm.IsRecording);
        Assert.Equal(2, vm.SelectedMacro.Steps.Count);
    }

    [Fact]
    public async Task PrimaryStatusAction_TogglesListeningAndReflectsStateInButtonText()
    {
        MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        Assert.False(vm.IsListening);
        Assert.Equal("○ Bật / Tắt macro", vm.MainStatusButtonText);

        await vm.PrimaryStatusActionCommand.ExecuteAsync(null);
        Assert.True(vm.IsListening);
        Assert.Contains("(Bật)", vm.MainStatusButtonText);

        await vm.PrimaryStatusActionCommand.ExecuteAsync(null);
        Assert.False(vm.IsListening);
        Assert.Equal("○ Bật / Tắt macro", vm.MainStatusButtonText);
    }

    [Fact]
    public async Task SaveMacroCommand_ShowsSaveConfirmationFeedback()
    {
        MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();
        await vm.CreateMacroCommand.ExecuteAsync(null);

        Assert.False(vm.IsSaveConfirmed);
        Assert.Equal("Lưu macro", vm.SaveButtonText);

        await vm.SaveMacroCommand.ExecuteAsync(null);

        Assert.True(vm.IsSaveConfirmed);
        Assert.Equal("✓ Đã lưu", vm.SaveButtonText);
        Assert.Contains("Đã lưu", vm.SaveFeedbackText);
    }

    [Fact]
    public async Task SelectMouseButton_CreatesOrSelectsMacroAndSwitchesToEditorTab()
    {
        MainViewModel vm = CreateViewModel();
        await vm.InitializeAsync();

        Assert.Equal(0, vm.SelectedTabIndex);
        Assert.False(vm.XButton1Slot.HasMacro);

        // Clicking XButton1 on mouse diagram creates a new macro for XButton1 and switches to Tab 1
        await vm.SelectMouseButtonCommand.ExecuteAsync(MouseTriggerButton.XButton1);

        Assert.Equal(1, vm.SelectedTabIndex);
        Assert.NotNull(vm.SelectedMacro);
        Assert.Equal(MouseTriggerButton.XButton1, vm.SelectedMacro!.TriggerButton);
        Assert.True(vm.SelectedMacro.SuppressTriggerButton);
        Assert.True(vm.XButton1Slot.HasMacro);

        // Back button returns to mouse diagram
        vm.BackToMouseViewCommand.Execute(null);
        Assert.Equal(0, vm.SelectedTabIndex);

        // Clicking Left mouse button does not suppress normal Left clicks by default for safety
        await vm.SelectMouseButtonCommand.ExecuteAsync(MouseTriggerButton.Left);
        Assert.Equal(1, vm.SelectedTabIndex);
        Assert.Equal(MouseTriggerButton.Left, vm.SelectedMacro!.TriggerButton);
        Assert.False(vm.SelectedMacro.SuppressTriggerButton);

        // Clicking XButton1 again selects the existing XButton1 macro instead of creating a duplicate
        int countBefore = vm.Macros.Count;
        await vm.SelectMouseButtonCommand.ExecuteAsync(MouseTriggerButton.XButton1);
        Assert.Equal(countBefore, vm.Macros.Count);
        Assert.Equal(MouseTriggerButton.XButton1, vm.SelectedMacro.TriggerButton);
    }
}
