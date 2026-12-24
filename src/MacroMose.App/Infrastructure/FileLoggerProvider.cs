using System.IO;
using Microsoft.Extensions.Logging;

namespace MacroMose.App.Infrastructure;

/// <summary>
/// Simple thread-safe daily rolling file logger writing to %AppData%\MacroMose\logs\.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _logsDirectory;
    private readonly object _writeLock = new();

    public FileLoggerProvider(string? logsDirectory = null)
    {
        _logsDirectory = string.IsNullOrWhiteSpace(logsDirectory) ? AppPaths.LogsDirectory : logsDirectory;
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, _logsDirectory, _writeLock);

    public void Dispose()
    {
    }

    private sealed class FileLogger(string categoryName, string logsDirectory, object writeLock) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string message = formatter(state, exception);
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{logLevel}] {categoryName}: {message}";
            if (exception is not null)
            {
                line = $"{line}{Environment.NewLine}{exception}";
            }

            lock (writeLock)
            {
                try
                {
                    Directory.CreateDirectory(logsDirectory);
                    string filePath = Path.Combine(logsDirectory, $"macromose-{DateTime.Now:yyyyMMdd}.log");
                    File.AppendAllText(filePath, line + Environment.NewLine);
                }
                catch
                {
                    // Swallow logging I/O errors so the desktop app never crashes due to logging.
                }
            }
        }
    }
}
