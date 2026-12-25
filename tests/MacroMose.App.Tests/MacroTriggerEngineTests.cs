using MacroMose.App.Core.Engine;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Tests;

public sealed class MacroTriggerEngineTests
{
    [Fact]
    public async Task NoRepeatTrigger_ExecutesOnceAndSuppressesOriginButton()
    {
        var hook = new FakeMouseHook();
        var simulator = new RecordingInputSimulator();
        var time = new FakeTimeProvider();
        using var player = new MacroPlayer(simulator, time);
        using var engine = new MacroTriggerEngine(hook, player);

        var finished = new TaskCompletionSource();
        engine.TriggerPlaybackFinished += (_, _) => finished.TrySetResult();

        var macro = new Macro
        {
            Name = "Side4 Combo",
            IsEnabled = true,
            TriggerButton = MouseTriggerButton.XButton1,
            ActivationMode = TriggerActivationMode.NoRepeat,
            SuppressTriggerButton = true,
            Steps =
            [
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0x41 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0x41 }
            ]
        };

        engine.UpdateBindings([macro]);
        engine.StartListening();

        bool suppressedDown = hook.SimulateTriggerButton(MouseTriggerButton.XButton1, isDown: true);
        bool suppressedUp = hook.SimulateTriggerButton(MouseTriggerButton.XButton1, isDown: false);
        bool otherButtonSuppressed = hook.SimulateTriggerButton(MouseTriggerButton.XButton2, isDown: true);

        await finished.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.True(suppressedDown);
        Assert.True(suppressedUp);
        Assert.False(otherButtonSuppressed);
        Assert.Equal(["KeyDown(65)", "KeyUp(65)"], simulator.Actions);
    }

    [Fact]
    public async Task RepeatWhileHolding_StopsWhenButtonReleased()
    {
        var hook = new FakeMouseHook();
        var simulator = new RecordingInputSimulator();
        var time = new FakeTimeProvider();
        using var player = new MacroPlayer(simulator, time);
        using var engine = new MacroTriggerEngine(hook, player);

        var started = new TaskCompletionSource();
        var finished = new TaskCompletionSource();
        engine.MacroTriggered += (_, _) => started.TrySetResult();
        engine.TriggerPlaybackFinished += (_, _) => finished.TrySetResult();

        var macro = new Macro
        {
            Name = "Hold Repeat",
            IsEnabled = true,
            TriggerButton = MouseTriggerButton.XButton2,
            ActivationMode = TriggerActivationMode.RepeatWhileHolding,
            SuppressTriggerButton = true,
            Steps =
            [
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0x42, DelayBeforeMs = 10 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0x42, DelayBeforeMs = 10 }
            ]
        };

        engine.UpdateBindings([macro]);
        engine.StartListening();

        hook.SimulateTriggerButton(MouseTriggerButton.XButton2, isDown: true);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));

        hook.SimulateTriggerButton(MouseTriggerButton.XButton2, isDown: false);
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.False(player.IsPlaying);
        Assert.Empty(simulator.PressedKeys);
    }
}
