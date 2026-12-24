using System.IO;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;
using Microsoft.Extensions.Logging;

namespace MacroMose.App.Infrastructure;

public sealed class AppSettingsStore : IAppSettingsStore
{
    private readonly string _settingsFilePath;
    private readonly ILogger<AppSettingsStore>? _logger;

    public AppSettingsStore(ILogger<AppSettingsStore>? logger = null)
        : this(AppPaths.SettingsFilePath, logger)
    {
    }

    public AppSettingsStore(string settingsFilePath, ILogger<AppSettingsStore>? logger = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFilePath);

        _settingsFilePath = settingsFilePath;
        _logger = logger;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsFilePath))
        {
            return new AppSettings();
        }

        try
        {
            AppSettings? settings = await AtomicJsonFile.ReadAsync<AppSettings>(_settingsFilePath, cancellationToken)
                .ConfigureAwait(false);

            return settings ?? new AppSettings();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Không thể đọc file cài đặt, dùng cấu hình mặc định: {FilePath}", _settingsFilePath);
            return new AppSettings();
        }
    }

    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return AtomicJsonFile.WriteAsync(_settingsFilePath, settings, cancellationToken);
    }
}
