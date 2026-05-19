using System.IO;
using System.Text.Json;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Data;

public sealed class AppDataStore
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public AppDataStore()
    {
        BasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Aegis",
            "SmartOptimizer");

        Directory.CreateDirectory(BasePath);
        Directory.CreateDirectory(LogPath);
        Directory.CreateDirectory(BackupPath);
        Directory.CreateDirectory(ReportPath);
    }

    public string BasePath { get; }
    public string LogPath => Path.Combine(BasePath, "Logs");
    public string BackupPath => Path.Combine(BasePath, "Backups");
    public string ReportPath => Path.Combine(BasePath, "Reports");
    public string DisabledStartupPath => Path.Combine(BasePath, "DisabledStartup");

    private string SettingsFile => Path.Combine(BasePath, "settings.json");
    private string HistoryFile => Path.Combine(BasePath, "history.json");
    private string RollbackFile => Path.Combine(BasePath, "rollback.json");
    private string TimelineFile => Path.Combine(BasePath, "health-timeline.json");
    private string AlertsFile => Path.Combine(BasePath, "smart-alerts.json");
    private string TelemetryFile => Path.Combine(BasePath, "telemetry-history.json");
    private string PluginsFile => Path.Combine(BasePath, "plugins.json");

    public async Task<AppSettings> LoadSettingsAsync()
    {
        var settings = await ReadAsync<AppSettings>(SettingsFile);
        return settings ?? new AppSettings();
    }

    public Task SaveSettingsAsync(AppSettings settings) => WriteAsync(SettingsFile, settings);

    public async Task<List<HistoryRecord>> LoadHistoryAsync()
    {
        return await ReadAsync<List<HistoryRecord>>(HistoryFile) ?? [];
    }

    public async Task AddHistoryAsync(HistoryRecord record)
    {
        var history = await LoadHistoryAsync();
        history.Insert(0, record);
        await WriteAsync(HistoryFile, history.Take(250).ToList());
    }

    public async Task<List<RollbackRecord>> LoadRollbackRecordsAsync()
    {
        return await ReadAsync<List<RollbackRecord>>(RollbackFile) ?? [];
    }

    public async Task AddRollbackRecordAsync(RollbackRecord record)
    {
        var records = await LoadRollbackRecordsAsync();
        records.Insert(0, record);
        await WriteAsync(RollbackFile, records.Take(250).ToList());
    }

    public async Task UpdateRollbackRecordsAsync(List<RollbackRecord> records)
    {
        await WriteAsync(RollbackFile, records);
    }

    public async Task<List<HealthTimelinePoint>> LoadHealthTimelineAsync()
    {
        return await ReadAsync<List<HealthTimelinePoint>>(TimelineFile) ?? [];
    }

    public async Task AddHealthTimelinePointAsync(HealthTimelinePoint point)
    {
        var timeline = await LoadHealthTimelineAsync();
        timeline.Insert(0, point);
        await WriteAsync(TimelineFile, timeline.Take(730).ToList());
    }

    public async Task<List<SmartAlert>> LoadAlertsAsync()
    {
        return await ReadAsync<List<SmartAlert>>(AlertsFile) ?? [];
    }

    public async Task SaveAlertsAsync(List<SmartAlert> alerts)
    {
        await WriteAsync(AlertsFile, alerts.Take(500).ToList());
    }

    public async Task<List<SystemTelemetrySnapshot>> LoadTelemetryHistoryAsync()
    {
        return await ReadAsync<List<SystemTelemetrySnapshot>>(TelemetryFile) ?? [];
    }

    public async Task AddTelemetrySnapshotAsync(SystemTelemetrySnapshot snapshot)
    {
        var history = await LoadTelemetryHistoryAsync();
        history.Insert(0, snapshot);
        await WriteAsync(TelemetryFile, history.Take(1440).ToList());
    }

    public async Task<List<AegisPluginDescriptor>> LoadPluginsAsync()
    {
        return await ReadAsync<List<AegisPluginDescriptor>>(PluginsFile) ?? [];
    }

    public async Task SavePluginsAsync(List<AegisPluginDescriptor> plugins)
    {
        await WriteAsync(PluginsFile, plugins);
    }

    public async Task SaveActionLogAsync(string name, object payload)
    {
        var fileName = $"{DateTimeOffset.Now:yyyyMMdd-HHmmss}-{SanitizeFileName(name)}.json";
        await WriteAsync(Path.Combine(LogPath, fileName), payload);
    }

    private async Task<T?> ReadAsync<T>(string path)
    {
        if (!File.Exists(path))
        {
            return default;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, _jsonOptions);
    }

    private async Task WriteAsync<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, value, _jsonOptions);
    }

    private static string SanitizeFileName(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(c, '-');
        }

        return value.Replace(' ', '-').ToLowerInvariant();
    }
}
