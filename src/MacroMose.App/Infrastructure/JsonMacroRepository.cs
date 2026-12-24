using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;
using Microsoft.Extensions.Logging;

namespace MacroMose.App.Infrastructure;

public sealed class JsonMacroRepository : IMacroRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks =
        new(StringComparer.OrdinalIgnoreCase);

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
                await using FileStream stream = File.OpenRead(file);
                Macro? macro = await JsonSerializer.DeserializeAsync<Macro>(stream, JsonOptions, cancellationToken)
                    .ConfigureAwait(false);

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

    public async Task SaveAsync(Macro macro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(macro);

        Directory.CreateDirectory(_macrosDirectory);
        macro.UpdatedAt = DateTimeOffset.UtcNow;

        string targetPath = GetMacroFilePath(macro.Id);
        await WriteAtomicallyAsync(macro, targetPath, cancellationToken).ConfigureAwait(false);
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

    public async Task ExportAsync(Macro macro, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(macro);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await WriteAtomicallyAsync(macro, filePath, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Macro> ImportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        await using FileStream stream = File.OpenRead(filePath);
        Macro macro = await JsonSerializer.DeserializeAsync<Macro>(stream, JsonOptions, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidDataException("File JSON không chứa dữ liệu macro hợp lệ.");

        macro.Steps ??= [];
        macro.Name = string.IsNullOrWhiteSpace(macro.Name)
            ? Path.GetFileNameWithoutExtension(filePath)
            : macro.Name;

        if (macro.Id == Guid.Empty || File.Exists(GetMacroFilePath(macro.Id)))
        {
            macro.Id = Guid.NewGuid();
        }

        macro.UpdatedAt = DateTimeOffset.UtcNow;
        return macro;
    }

    private string GetMacroFilePath(Guid id) => Path.Combine(_macrosDirectory, $"{id:N}.json");

    private static async Task WriteAtomicallyAsync(Macro macro, string targetPath, CancellationToken cancellationToken)
    {
        string fullPath = Path.GetFullPath(targetPath);
        SemaphoreSlim fileLock = FileLocks.GetOrAdd(fullPath, _ => new SemaphoreSlim(1, 1));
        await fileLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        string tempPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (FileStream stream = new(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, macro, JsonOptions, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Ignore temp cleanup failure.
            }

            throw;
        }
        finally
        {
            fileLock.Release();
        }
    }
}
