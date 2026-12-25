using MacroMose.App.Core.Engine;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Tests;

public sealed class MacroPlayerTests
{
    [Fact]
    public async Task PlayAsync_ExecutesKeyboardAndMouseComboWithExactDelays()
    {
        var simulator = new RecordingInputSimulator();
        var time = new FakeTimeProvider();
        using var player = new MacroPlayer(simulator, time);

        var macro = new Macro
        {
            Name = "Ctrl+C then Click",
            RepeatCount = 1,
            Steps =
            [
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0xA2, DelayBeforeMs = 0 },
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0x43, DelayBeforeMs = 40 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0x43, DelayBeforeMs = 40 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0xA2, DelayBeforeMs = 40 },
                new MacroStep { ActionType = MacroActionType.LeftDown, X = 0, Y = 0, DelayBeforeMs = 60 },
                new MacroStep { ActionType = MacroActionType.LeftUp, X = 0, Y = 0, DelayBeforeMs = 40 },
                new MacroStep { ActionType = MacroActionType.RightDown, X = null, Y = null, DelayBeforeMs = 20 },
                new MacroStep { ActionType = MacroActionType.RightUp, X = null, Y = null, DelayBeforeMs = 20 }
            ]
        };

        await player.PlayAsync(macro);

        Assert.Equal(
            [
                "KeyDown(162)", "KeyDown(67)", "KeyUp(67)", "KeyUp(162)",
                "Move(0,0)", "MouseDown(Left)", "MouseUp(Left)",
                "MouseDown(Right)", "MouseUp(Right)"
            ],
            simulator.Actions);

        Assert.Equal([40.0, 40.0, 40.0, 60.0, 40.0, 20.0, 20.0], time.WaitedMilliseconds);
        Assert.Empty(simulator.PressedKeys);
        Assert.Empty(simulator.PressedMouseButtons);
    }

    [Fact]
    public async Task PlayAsync_ReleasesHeldKeyAndMouseButtonWhenCancelled()
    {
        var simulator = new RecordingInputSimulator();
        var time = new FakeTimeProvider();
        using var cts = new CancellationTokenSource();
        using var player = new MacroPlayer(simulator, time);

        time.OnWait = _ => cts.Cancel();

        var macro = new Macro
        {
            Name = "Held combo cancelled",
            RepeatCount = 1,
            Steps =
            [
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0xA0, DelayBeforeMs = 0 },
                new MacroStep { ActionType = MacroActionType.LeftDown, X = 10, Y = 20, DelayBeforeMs = 0 },
                new MacroStep { ActionType = MacroActionType.Move, X = 300, Y = 400, DelayBeforeMs = 500 },
                new MacroStep { ActionType = MacroActionType.LeftUp, X = 300, Y = 400, DelayBeforeMs = 50 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0xA0, DelayBeforeMs = 50 }
            ]
        };

        await player.PlayAsync(macro, cancellationToken: cts.Token);

        Assert.Empty(simulator.PressedKeys);
        Assert.Empty(simulator.PressedMouseButtons);
        Assert.Contains("KeyUp(160)", simulator.Actions);
        Assert.Contains("MouseUp(Left)", simulator.Actions);
    }

    [Fact]
    public async Task PlayAsync_InfiniteRepeatStopsWhenStopIsCalled()
    {
        var simulator = new RecordingInputSimulator();
        var time = new FakeTimeProvider();
        using var player = new MacroPlayer(simulator, time);

        int actionCount = 0;
        simulator.OnAction = () =>
        {
            actionCount++;
            if (actionCount >= 5)
            {
                player.Stop();
            }
        };

        var macro = new Macro
        {
            Name = "Infinite Key",
            RepeatCount = -1,
            Steps =
            [
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0x20, DelayBeforeMs = 0 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0x20, DelayBeforeMs = 0 }
            ]
        };

        await player.PlayAsync(macro);

        Assert.False(player.IsPlaying);
        Assert.Empty(simulator.PressedKeys);
    }
}
