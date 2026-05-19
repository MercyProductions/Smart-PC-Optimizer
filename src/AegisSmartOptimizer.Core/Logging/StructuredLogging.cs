using System.Text.Json;
using Microsoft.Data.Sqlite;
using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Logging;

public interface IStructuredLogStore
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task WriteAsync(StructuredLogEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StructuredLogEntry>> ReadRecentAsync(int count, CancellationToken cancellationToken = default);
}

public sealed class AegisStructuredLogger
{
    private readonly IReadOnlyList<IStructuredLogStore> _stores;

    public AegisStructuredLogger(IEnumerable<IStructuredLogStore> stores)
    {
        _stores = stores.ToList();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        foreach (var store in _stores)
        {
            await store.InitializeAsync(cancellationToken);
        }
    }

    public async Task WriteAsync(LogKind kind, string source, OperationSeverity severity, string message, string correlationId = "", IReadOnlyDictionary<string, string>? properties = null, CancellationToken cancellationToken = default)
    {
        var entry = new StructuredLogEntry(
            Guid.NewGuid().ToString("N"),
            DateTimeOffset.Now,
            kind,
            source,
            severity,
            message,
            string.IsNullOrWhiteSpace(correlationId) ? Guid.NewGuid().ToString("N") : correlationId,
            properties ?? new Dictionary<string, string>());

        foreach (var store in _stores)
        {
            await store.WriteAsync(entry, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<StructuredLogEntry>> ReadRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        if (_stores.FirstOrDefault() is not { } store)
        {
            return [];
        }

        return await store.ReadRecentAsync(count, cancellationToken);
    }
}

public sealed class SQLiteStructuredLogStore : IStructuredLogStore
{
    private readonly string _databasePath;

    public SQLiteStructuredLogStore(string databasePath)
    {
        _databasePath = databasePath;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS logs (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                kind TEXT NOT NULL,
                source TEXT NOT NULL,
                severity TEXT NOT NULL,
                message TEXT NOT NULL,
                correlation_id TEXT NOT NULL,
                properties_json TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_logs_created_at ON logs(created_at DESC);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task WriteAsync(StructuredLogEntry entry, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO logs (id, created_at, kind, source, severity, message, correlation_id, properties_json)
            VALUES ($id, $created_at, $kind, $source, $severity, $message, $correlation_id, $properties_json);
            """;
        command.Parameters.AddWithValue("$id", entry.Id);
        command.Parameters.AddWithValue("$created_at", entry.CreatedAt.ToString("O"));
        command.Parameters.AddWithValue("$kind", entry.Kind.ToString());
        command.Parameters.AddWithValue("$source", entry.Source);
        command.Parameters.AddWithValue("$severity", entry.Severity.ToString());
        command.Parameters.AddWithValue("$message", entry.Message);
        command.Parameters.AddWithValue("$correlation_id", entry.CorrelationId);
        command.Parameters.AddWithValue("$properties_json", JsonSerializer.Serialize(entry.Properties));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StructuredLogEntry>> ReadRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        var entries = new List<StructuredLogEntry>();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, created_at, kind, source, severity, message, correlation_id, properties_json
            FROM logs
            ORDER BY created_at DESC
            LIMIT $count;
            """;
        command.Parameters.AddWithValue("$count", count);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var properties = JsonSerializer.Deserialize<Dictionary<string, string>>(reader.GetString(7)) ?? [];
            entries.Add(new StructuredLogEntry(
                reader.GetString(0),
                DateTimeOffset.Parse(reader.GetString(1)),
                Enum.Parse<LogKind>(reader.GetString(2)),
                reader.GetString(3),
                Enum.Parse<OperationSeverity>(reader.GetString(4)),
                reader.GetString(5),
                reader.GetString(6),
                properties));
        }

        return entries;
    }
}

public sealed class JsonSnapshotLogStore : IStructuredLogStore
{
    private readonly string _rootPath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public JsonSnapshotLogStore(string rootPath)
    {
        _rootPath = rootPath;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_rootPath);
        return Task.CompletedTask;
    }

    public async Task WriteAsync(StructuredLogEntry entry, CancellationToken cancellationToken = default)
    {
        var folder = Path.Combine(_rootPath, entry.CreatedAt.ToString("yyyyMMdd"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{entry.CreatedAt:HHmmssfff}-{entry.Kind}-{entry.Id}.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, entry, _jsonOptions, cancellationToken);
    }

    public Task<IReadOnlyList<StructuredLogEntry>> ReadRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<StructuredLogEntry>>([]);
    }
}

public sealed class RotatingFileLogStore : IStructuredLogStore
{
    private readonly string _rootPath;
    private readonly long _maxBytes;

    public RotatingFileLogStore(string rootPath, long maxBytes = 2 * 1024 * 1024)
    {
        _rootPath = rootPath;
        _maxBytes = maxBytes;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_rootPath);
        return Task.CompletedTask;
    }

    public async Task WriteAsync(StructuredLogEntry entry, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(_rootPath, $"{entry.Kind.ToString().ToLowerInvariant()}.log");
        if (File.Exists(path) && new FileInfo(path).Length > _maxBytes)
        {
            var rotated = Path.Combine(_rootPath, $"{entry.Kind.ToString().ToLowerInvariant()}-{DateTimeOffset.Now:yyyyMMddHHmmss}.log");
            File.Move(path, rotated, overwrite: true);
        }

        var line = $"{entry.CreatedAt:O} [{entry.Severity}] {entry.Source}: {entry.Message} ({entry.CorrelationId}){Environment.NewLine}";
        await File.AppendAllTextAsync(path, line, cancellationToken);
    }

    public Task<IReadOnlyList<StructuredLogEntry>> ReadRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<StructuredLogEntry>>([]);
    }
}
