using MacroMose.App.Core.Engine;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Tests;

public sealed class MacroRecorderTests
{
    [Fact]
    public void StartAndStop_CapturesMixedKeyboardAndMouseWithDelays()
    {
        var mouseHook = new FakeMouseHook();
        var keyboardHook = new FakeKeyboardHook();
        var time = new FakeTimeProvider();
        using var recorder = new MacroRecorder(mouseHook, keyboardHook, time);

        recorder.Start(recordKeyboard: true, recordMouseMoves: false);

        keyboardHook.EmitKey(MacroActionType.KeyDown, 0xA2, timestampMs: 1000); // Left Ctrl
        keyboardHook.EmitKey(MacroActionType.KeyDown, 0xA2, timestampMs: 1020); // OS auto-repeat (should be ignored)
        mouseHook.Emit(MacroActionType.LeftDown, 100, 200, timestampMs: 1050);
        mouseHook.Emit(MacroActionType.LeftUp, 100, 200, timestampMs: 1100);
        keyboardHook.EmitKey(MacroActionType.KeyUp, 0xA2, timestampMs: 1150);

        List<MacroStep> steps = recorder.Stop();

        Assert.False(recorder.IsRecording);
        Assert.Equal(4, steps.Count);
        Assert.Equal(MacroActionType.KeyDown, steps[0].ActionType);
        Assert.Equal(0xA2, steps[0].VirtualKey);
        Assert.Equal(0, steps[0].DelayBeforeMs);

        Assert.Equal(MacroActionType.LeftDown, steps[1].ActionType);
        Assert.Equal(50, steps[1].DelayBeforeMs);

        Assert.Equal(MacroActionType.LeftUp, steps[2].ActionType);
        Assert.Equal(50, steps[2].DelayBeforeMs);

        Assert.Equal(MacroActionType.KeyUp, steps[3].ActionType);
        Assert.Equal(50, steps[3].DelayBeforeMs);
    }

    [Fact]
    public void Start_SkipsMovesWhenDisabledAndPreservesTotalDelay()
    {
        var mouseHook = new FakeMouseHook();
        var keyboardHook = new FakeKeyboardHook();
        var time = new FakeTimeProvider();
        using var recorder = new MacroRecorder(mouseHook, keyboardHook, time);

        recorder.Start(recordKeyboard: true, recordMouseMoves: false);

        mouseHook.Emit(MacroActionType.LeftDown, 10, 20, timestampMs: 500);
        mouseHook.Emit(MacroActionType.Move, 30, 40, timestampMs: 550);
        mouseHook.Emit(MacroActionType.Move, 50, 60, timestampMs: 600);
        mouseHook.Emit(MacroActionType.LeftUp, 50, 60, timestampMs: 650);

        List<MacroStep> steps = recorder.Stop();

        Assert.Equal(2, steps.Count);
        Assert.Equal(MacroActionType.LeftDown, steps[0].ActionType);
        Assert.Equal(MacroActionType.LeftUp, steps[1].ActionType);
        Assert.Equal(150, steps[1].DelayBeforeMs);
    }

    [Fact]
    public void Start_SharesRunningMouseHookWithoutStoppingItOnStop()
    {
        var mouseHook = new FakeMouseHook();
        var keyboardHook = new FakeKeyboardHook();
        var time = new FakeTimeProvider();
        mouseHook.Start();

        using var recorder = new MacroRecorder(mouseHook, keyboardHook, time);
        recorder.Start(recordKeyboard: true, recordMouseMoves: false);
        recorder.Stop();

        Assert.True(mouseHook.IsRunning);
        Assert.False(keyboardHook.IsRunning);
    }
}
