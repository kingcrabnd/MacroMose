using MacroMose.App.Core.Models;
using MacroMose.App.ViewModels;

namespace MacroMose.App.Tests;

public sealed class CrosshairViewModelTests
{
    [Fact]
    public void ToggleMoveResetAndCustomize_AppliesSettingsToOverlay()
    {
        var overlay = new FakeCrosshairOverlayService();
        var vm = new CrosshairViewModel(overlay);

        vm.LoadFrom(new CrosshairSettings
        {
            IsEnabled = false,
            Size = 10,
            Shape = CrosshairShape.Plus,
            OffsetX = 0,
            OffsetY = 0
        });

        Assert.False(vm.IsEnabled);
        Assert.Equal(10, vm.Size);
        Assert.Equal(CrosshairShape.Plus, vm.Shape);

        vm.ToggleEnabledCommand.Execute(null);
        Assert.True(vm.IsEnabled);
        Assert.True(overlay.LastApplied!.IsEnabled);

        vm.MoveUpCommand.Execute(null);
        vm.MoveRightCommand.Execute(null);
        vm.MoveRightCommand.Execute(null);
        Assert.Equal(2, vm.OffsetX);
        Assert.Equal(-1, vm.OffsetY);
        Assert.Equal(2, overlay.LastApplied.OffsetX);
        Assert.Equal(-1, overlay.LastApplied.OffsetY);

        vm.ResetPositionCommand.Execute(null);
        Assert.Equal(0, vm.OffsetX);
        Assert.Equal(0, vm.OffsetY);

        vm.Size = 99;
        Assert.Equal(40, vm.Size);

        vm.SelectColorCommand.Execute("#22C55E");
        Assert.Equal("#22C55E", vm.ColorHex);
        Assert.Equal("#22C55E", overlay.LastApplied.ColorHex);
    }
}
