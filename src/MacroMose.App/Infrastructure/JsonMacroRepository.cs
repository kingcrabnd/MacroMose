using System.IO;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;
using Microsoft.Extensions.Logging;

namespace MacroMose.App.Infrastructure;

public sealed class JsonMacroRepository : IMacroRepository
{
    private readonly string _macrosDirectory;
    private readonly ILogger<JsonMacroRepository>? _logger;

    public JsonMacroRepository(ILogger<JsonMacroRepository>? logger = null)
        : this(AppPaths.MacrosDirectory, logger)
    {
    }

    public JsonMacroRepository(string macrosDirectory, ILogger<JsonMacroRepository>? logger = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(macrosDirectory);

        _macrosDirectory = macrosDirectory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Macro>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_macrosDirectory))
        {
            return [];
        }

        var macros = new List<Macro>();
        foreach (string file in Directory.EnumerateFiles(_macrosDirectory, "*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                Macro? macro = await AtomicJsonFile.ReadAsync<Macro>(file, cancellationToken).ConfigureAwait(false);
                if (macro is not null)
                {
                    if (macro.Id == Guid.Empty)
                    {
                        macro.Id = Guid.NewGuid();
                    }

                    macro.Steps ??= [];
                    macros.Add(macro);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Không thể đọc file macro: {FilePath}", file);
            }
        }

        return macros
            .OrderByDescending(m => m.UpdatedAt)
            .ThenBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public Task SaveAsync(Macro macro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(macro);

        macro.UpdatedAt = DateTimeOffset.UtcNow;
        return AtomicJsonFile.WriteAsync(GetMacroFilePath(macro.Id), macro, cancellationToken);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string filePath = GetMacroFilePath(id);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    private string GetMacroFilePath(Guid id) => Path.Combine(_macrosDirectory, $"{id:N}.json");
}
