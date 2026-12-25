using MacroMose.App.Core.Models;

namespace MacroMose.App.Core.Abstractions;

public interface IMacroRepository
{
    Task<IReadOnlyList<Macro>> LoadAllAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(Macro macro, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task ExportAsync(Macro macro, string filePath, CancellationToken cancellationToken = default);

    Task<Macro> ImportAsync(string filePath, CancellationToken cancellationToken = default);
}

public interface IAppSettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
