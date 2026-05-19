using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;
using Microsoft.Data.Sqlite;

namespace Aegis.Data;

public sealed class PlatformDataStore
{
    private readonly AegisPaths _paths;

    public PlatformDataStore(AegisPaths paths)
    {
        _paths = paths;
    }

    public string DatabasePath => Path.Combine(_paths.Data, "aegis-platform.db");

    public async Task<AegisDataStoreDescriptor> EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        Directory.CreateDirectory(_paths.Data);
        await using var connection = new SqliteConnection($"Data Source={DatabasePath}");
        await connection.OpenAsync(cancellationToken);

        var migrations = new List<AegisDataMigration>();
        await ApplyAsync(connection, 1, "create_core_tables", CreateCoreTablesSql(), migrations, cancellationToken);
        await ApplyAsync(connection, 2, "create_reliability_tables", CreateReliabilityTablesSql(), migrations, cancellationToken);
        await ApplyAsync(connection, 3, "create_release_tables", CreateReleaseTablesSql(), migrations, cancellationToken);
        await ApplyAsync(connection, 4, "create_autonomous_operations_tables", CreateAutonomousOperationsTablesSql(), migrations, cancellationToken);

        var tables = await LoadTablesAsync(connection, cancellationToken);
        return new AegisDataStoreDescriptor(
            "aegis-platform",
            "SQLite",
            DatabasePath,
            migrations.Max(migration => migration.Version),
            migrations,
            tables,
            tables.Contains("metrics", StringComparer.OrdinalIgnoreCase) && tables.Contains("repair_history", StringComparer.OrdinalIgnoreCase) && tables.Contains("autonomous_decisions", StringComparer.OrdinalIgnoreCase) ? "Healthy" : "Needs migration");
    }

    private static async Task ApplyAsync(
        SqliteConnection connection,
        int version,
        string name,
        string sql,
        List<AegisDataMigration> migrations,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
        migrations.Add(new AegisDataMigration(version, name, AegisMigrationStatus.Applied, DateTimeOffset.Now, Checksum(sql), "Idempotent migration executed."));
    }

    private static async Task<IReadOnlyList<string>> LoadTablesAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        var tables = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    private static string CreateCoreTablesSql()
    {
        return """
            CREATE TABLE IF NOT EXISTS metrics (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                source TEXT NOT NULL,
                metric TEXT NOT NULL,
                value REAL NOT NULL,
                unit TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS health_history (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                score INTEGER NOT NULL,
                summary TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS platform_logs (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                level TEXT NOT NULL,
                category TEXT NOT NULL,
                message TEXT NOT NULL
            );
            """;
    }

    private static string CreateReliabilityTablesSql()
    {
        return """
            CREATE TABLE IF NOT EXISTS trend_data (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                metric TEXT NOT NULL,
                baseline REAL NOT NULL,
                current REAL NOT NULL,
                severity TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS recommendations (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                priority TEXT NOT NULL,
                title TEXT NOT NULL,
                reversible INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS repair_history (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                workflow TEXT NOT NULL,
                status TEXT NOT NULL,
                rollback_id TEXT NOT NULL
            );
            """;
    }

    private static string CreateReleaseTablesSql()
    {
        return """
            CREATE TABLE IF NOT EXISTS device_snapshots (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                snapshot_kind TEXT NOT NULL,
                path TEXT NOT NULL,
                checksum TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS release_validation (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                channel TEXT NOT NULL,
                result TEXT NOT NULL,
                notes TEXT NOT NULL
            );
            """;
    }

    private static string CreateAutonomousOperationsTablesSql()
    {
        return """
            CREATE TABLE IF NOT EXISTS workload_signals (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                workload_kind TEXT NOT NULL,
                evidence TEXT NOT NULL,
                pressure_score INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS autonomous_decisions (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                decision_kind TEXT NOT NULL,
                reason TEXT NOT NULL,
                requires_confirmation INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS behavior_insights (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                title TEXT NOT NULL,
                prediction TEXT NOT NULL,
                confidence_score INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS root_cause_cases (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                probable_cause TEXT NOT NULL,
                confidence_score INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS aging_signals (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                area TEXT NOT NULL,
                risk_score INTEGER NOT NULL,
                forecast TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS smart_priorities (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                title TEXT NOT NULL,
                priority_score INTEGER NOT NULL,
                requires_confirmation INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS technician_artifacts (
                id TEXT PRIMARY KEY,
                created_at TEXT NOT NULL,
                artifact_kind TEXT NOT NULL,
                local_path TEXT NOT NULL,
                contains_personal_data INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS offline_capabilities (
                id TEXT PRIMARY KEY,
                capability TEXT NOT NULL,
                available_offline INTEGER NOT NULL,
                cloud_dependency TEXT NOT NULL
            );
            """;
    }

    private static string Checksum(string value)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
    }
}
