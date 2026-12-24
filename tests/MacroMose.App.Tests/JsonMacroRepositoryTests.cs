using System.IO;
using MacroMose.App.Core.Models;
using MacroMose.App.Infrastructure;

namespace MacroMose.App.Tests;

public sealed class JsonMacroRepositoryTests : IDisposable
{
    private readonly string _tempDirectory;

    public JsonMacroRepositoryTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"MacroMoseTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public async Task SaveLoadExportImportDelete_RoundTripsTriggerAndKeyboardSteps()
    {
        var repository = new JsonMacroRepository(_tempDirectory);
        var macro = new Macro
        {
            Name = "Nút hông 4 - Copy Paste",
            IsEnabled = true,
            TriggerButton = MouseTriggerButton.XButton1,
            ActivationMode = TriggerActivationMode.Toggle,
            SuppressTriggerButton = true,
            RepeatCount = 3,
            PlaybackSpeed = 1.5,
            Steps =
            [
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0xA2, DelayBeforeMs = 0 },
                new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0x43, DelayBeforeMs = 25 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0x43, DelayBeforeMs = 25 },
                new MacroStep { ActionType = MacroActionType.KeyUp, VirtualKey = 0xA2, DelayBeforeMs = 25 }
            ]
        };

        await repository.SaveAsync(macro);

        IReadOnlyList<Macro> loaded = await repository.LoadAllAsync();
        Assert.Single(loaded);
        Assert.Equal(MouseTriggerButton.XButton1, loaded[0].TriggerButton);
        Assert.Equal(TriggerActivationMode.Toggle, loaded[0].ActivationMode);
        Assert.True(loaded[0].SuppressTriggerButton);
        Assert.Equal(4, loaded[0].Steps.Count);
        Assert.Equal(0x43, loaded[0].Steps[1].VirtualKey);

        string exportPath = Path.Combine(_tempDirectory, "exported", "sample.json");
        await repository.ExportAsync(macro, exportPath);
        Assert.True(File.Exists(exportPath));

        Macro imported = await repository.ImportAsync(exportPath);
        Assert.NotEqual(macro.Id, imported.Id);
        Assert.Equal(macro.Name, imported.Name);
        Assert.Equal(macro.TriggerButton, imported.TriggerButton);

        await repository.DeleteAsync(macro.Id);
        Assert.Empty(await repository.LoadAllAsync());
    }

    [Fact]
    public async Task SaveAsync_ConcurrentWritesToSameMacro_SucceedsWithoutTempFileCollision()
    {
        var repository = new JsonMacroRepository(_tempDirectory);
        Guid macroId = Guid.NewGuid();

        Task[] saves = Enumerable.Range(1, 10)
            .Select(i => repository.SaveAsync(new Macro
            {
                Id = macroId,
                Name = $"Concurrent {i}",
                Steps =
                [
                    new MacroStep { ActionType = MacroActionType.KeyDown, VirtualKey = 0x41, DelayBeforeMs = i }
                ]
            }))
            .ToArray();

        await Task.WhenAll(saves);

        IReadOnlyList<Macro> loaded = await repository.LoadAllAsync();
        Assert.Single(loaded);
        Assert.Equal(macroId, loaded[0].Id);
        Assert.Empty(Directory.EnumerateFiles(_tempDirectory, "*.tmp"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
