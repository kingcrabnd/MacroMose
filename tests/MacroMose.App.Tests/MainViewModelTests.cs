using MacroMose.App.Services;
using MacroMose.App.ViewModels;

namespace MacroMose.App.Tests;

public sealed class MainViewModelTests
{
    private sealed class FakeAppInfoService : IAppInfoService
    {
        public string AppName => "MacroMose Test";
        public string Version => "1.0.0";
    }

    [Fact]
    public void Constructor_SetsTitleAndSubtitleFromService()
    {
        var viewModel = new MainViewModel(new FakeAppInfoService());

        Assert.Equal("MacroMose Test", viewModel.Title);
        Assert.Contains("1.0.0", viewModel.Subtitle);
        Assert.Equal(0, viewModel.ClickCount);
        Assert.False(viewModel.ResetCountCommand.CanExecute(null));
    }

    [Fact]
    public void IncrementAndResetCommands_UpdateClickCountAndCanExecute()
    {
        var viewModel = new MainViewModel(new FakeAppInfoService());

        viewModel.IncrementCountCommand.Execute(null);
        viewModel.IncrementCountCommand.Execute(null);

        Assert.Equal(2, viewModel.ClickCount);
        Assert.True(viewModel.ResetCountCommand.CanExecute(null));

        viewModel.ResetCountCommand.Execute(null);

        Assert.Equal(0, viewModel.ClickCount);
        Assert.False(viewModel.ResetCountCommand.CanExecute(null));
    }
}
