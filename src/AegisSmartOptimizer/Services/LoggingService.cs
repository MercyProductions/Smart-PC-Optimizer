using System.IO;
using AegisSmartOptimizer.Data;

namespace AegisSmartOptimizer.Services;

public sealed class LoggingService
{
    private readonly AppDataStore _store;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public LoggingService(AppDataStore store)
    {
        _store = store;
    }

    public async Task InfoAsync(string message) => await WriteAsync("INFO", message);
    public async Task WarnAsync(string message) => await WriteAsync("WARN", message);
    public async Task ErrorAsync(string message, Exception? exception = null)
    {
        var details = exception is null ? message : $"{message}{Environment.NewLine}{exception}";
        await WriteAsync("ERROR", details);
    }

    private async Task WriteAsync(string level, string message)
    {
        var line = $"{DateTimeOffset.Now:O} [{level}] {message}{Environment.NewLine}";
        var file = Path.Combine(_store.LogPath, $"{DateTimeOffset.Now:yyyy-MM-dd}.log");

        await _lock.WaitAsync();
        try
        {
            await File.AppendAllTextAsync(file, line);
        }
        finally
        {
            _lock.Release();
        }
    }
}
