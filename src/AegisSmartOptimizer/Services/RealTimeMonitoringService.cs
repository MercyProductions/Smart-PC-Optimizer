using System.Diagnostics;
using System.Text.Json;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class RealTimeMonitoringService
{
    private readonly AppDataStore _store;
    private readonly ProcessRunner _runner;
    private readonly LoggingService _logger;
    private DateTimeOffset _lastSample = DateTimeOffset.MinValue;
    private long _lastNetworkBytes;

    public RealTimeMonitoringService(AppDataStore store, ProcessRunner runner, LoggingService logger)
    {
        _store = store;
        _runner = runner;
        _logger = logger;
    }

    public async Task<SystemTelemetrySnapshot> CaptureAsync()
    {
        var cpuTask = ReadCpuUsageAsync();
        var memoryTask = ReadMemoryAsync();
        var diskTask = ReadDiskActivityAsync();
        var gpuTask = ReadGpuUsageAsync();
        var thermalTask = ReadThermalsAsync();
        var networkTask = ReadNetworkBytesAsync();
        var processSpikeTask = CountProcessSpikesAsync();
        var serviceFailureTask = CountServiceFailuresAsync();
        var diskWarningsTask = CountDiskHealthWarningsAsync();

        await Task.WhenAll(cpuTask, memoryTask, diskTask, gpuTask, thermalTask, networkTask, processSpikeTask, serviceFailureTask, diskWarningsTask);

        var memory = memoryTask.Result;
        var disk = diskTask.Result;
        var thermals = thermalTask.Result;
        var networkBytes = networkTask.Result;
        var now = DateTimeOffset.Now;
        var seconds = _lastSample == DateTimeOffset.MinValue ? 1 : Math.Max(1, (now - _lastSample).TotalSeconds);
        var networkPerSecond = _lastSample == DateTimeOffset.MinValue ? 0 : Math.Max(0, (networkBytes - _lastNetworkBytes) / seconds);
        _lastSample = now;
        _lastNetworkBytes = networkBytes;

        var snapshot = new SystemTelemetrySnapshot
        {
            CreatedAt = now,
            CpuUsagePercent = cpuTask.Result,
            RamUsagePercent = memory.Percent,
            RamUsedBytes = memory.UsedBytes,
            RamTotalBytes = memory.TotalBytes,
            DiskReadBytesPerSecond = disk.ReadBytesPerSecond,
            DiskWriteBytesPerSecond = disk.WriteBytesPerSecond,
            GpuUsagePercent = gpuTask.Result,
            CpuTemperatureCelsius = thermals.CpuTemperatureCelsius,
            GpuTemperatureCelsius = thermals.GpuTemperatureCelsius,
            FanRpm = thermals.FanRpm,
            NetworkBytesPerSecond = networkPerSecond,
            ProcessSpikeCount = processSpikeTask.Result,
            ServiceFailureCount = serviceFailureTask.Result,
            DiskHealthWarningCount = diskWarningsTask.Result
        };

        await _store.AddTelemetrySnapshotAsync(snapshot);
        return snapshot;
    }

    public async Task<IReadOnlyList<SystemTelemetrySnapshot>> LoadHistoryAsync(int count = 120)
    {
        return (await _store.LoadTelemetryHistoryAsync()).Take(count).ToList();
    }

    private async Task<double> ReadCpuUsageAsync()
    {
        try
        {
            using var counter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            counter.NextValue();
            await Task.Delay(500);
            return Math.Round(counter.NextValue(), 1);
        }
        catch (Exception ex)
        {
            await _logger.WarnAsync($"CPU counter unavailable: {ex.Message}");
            return 0;
        }
    }

    private async Task<(double Percent, long UsedBytes, long TotalBytes)> ReadMemoryAsync()
    {
        const string script = """
            $os = Get-CimInstance Win32_OperatingSystem
            $total = [int64]$os.TotalVisibleMemorySize * 1024
            $free = [int64]$os.FreePhysicalMemory * 1024
            $used = $total - $free
            [pscustomobject]@{ Total=$total; Used=$used; Percent=[math]::Round(($used / $total) * 100, 1) } | ConvertTo-Json
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        try
        {
            using var document = JsonDocument.Parse(result.Output);
            var root = document.RootElement;
            return (root.GetProperty("Percent").GetDouble(), root.GetProperty("Used").GetInt64(), root.GetProperty("Total").GetInt64());
        }
        catch
        {
            return (0, 0, 0);
        }
    }

    private async Task<(double ReadBytesPerSecond, double WriteBytesPerSecond)> ReadDiskActivityAsync()
    {
        try
        {
            using var read = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total");
            using var write = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total");
            read.NextValue();
            write.NextValue();
            await Task.Delay(500);
            return (read.NextValue(), write.NextValue());
        }
        catch (Exception ex)
        {
            await _logger.WarnAsync($"Disk counters unavailable: {ex.Message}");
            return (0, 0);
        }
    }

    private async Task<double> ReadGpuUsageAsync()
    {
        const string script = """
            try {
              $counters = Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction Stop
              [math]::Round((($counters.CounterSamples | Measure-Object CookedValue -Sum).Sum), 1)
            } catch { 0 }
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        return double.TryParse(result.Output.Trim(), out var value) ? Math.Clamp(value, 0, 100) : 0;
    }

    private async Task<(double? CpuTemperatureCelsius, double? GpuTemperatureCelsius, double? FanRpm)> ReadThermalsAsync()
    {
        const string script = """
            $temp = Get-CimInstance -Namespace root/wmi -ClassName MSAcpi_ThermalZoneTemperature -ErrorAction SilentlyContinue | Select-Object -First 1
            $cpu = $null
            if ($temp) { $cpu = [math]::Round(($temp.CurrentTemperature / 10) - 273.15, 1) }
            $fan = Get-CimInstance Win32_Fan -ErrorAction SilentlyContinue | Select-Object -First 1
            [pscustomobject]@{ Cpu=$cpu; Fan=$fan.DesiredSpeed; Gpu=$null } | ConvertTo-Json
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        try
        {
            using var document = JsonDocument.Parse(result.Output);
            var root = document.RootElement;
            return (
                root.TryGetProperty("Cpu", out var cpu) && cpu.ValueKind != JsonValueKind.Null ? cpu.GetDouble() : null,
                root.TryGetProperty("Gpu", out var gpu) && gpu.ValueKind != JsonValueKind.Null ? gpu.GetDouble() : null,
                root.TryGetProperty("Fan", out var fan) && fan.ValueKind != JsonValueKind.Null && fan.TryGetDouble(out var fanValue) ? fanValue : null);
        }
        catch
        {
            return (null, null, null);
        }
    }

    private async Task<long> ReadNetworkBytesAsync()
    {
        const string script = """
            $stats = Get-NetAdapterStatistics -ErrorAction SilentlyContinue
            $total = [int64]0
            foreach ($stat in $stats) {
              $total += [int64]$stat.ReceivedBytes + [int64]$stat.SentBytes
            }
            $total
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        return long.TryParse(result.Output.Trim(), out var value) ? value : 0;
    }

    private static Task<int> CountProcessSpikesAsync()
    {
        return Task.Run(() =>
        {
            var count = 0;
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    if (process.WorkingSet64 > 1024L * 1024 * 1024)
                    {
                        count++;
                    }
                }
                catch
                {
                    // Ignore denied/exited processes.
                }
                finally
                {
                    process.Dispose();
                }
            }

            return count;
        });
    }

    private async Task<int> CountServiceFailuresAsync()
    {
        const string script = """
            $events = Get-WinEvent -FilterHashtable @{LogName='System'; ProviderName='Service Control Manager'; StartTime=(Get-Date).AddHours(-24)} -ErrorAction SilentlyContinue |
              Where-Object { $_.Id -in 7000,7001,7009,7011,7031,7034 }
            @($events).Count
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        return int.TryParse(result.Output.Trim(), out var value) ? value : 0;
    }

    private async Task<int> CountDiskHealthWarningsAsync()
    {
        const string script = """
            $errors = Get-WinEvent -FilterHashtable @{LogName='System'; StartTime=(Get-Date).AddDays(-7)} -ErrorAction SilentlyContinue |
              Where-Object { $_.ProviderName -match 'disk|storahci|stornvme|ntfs' -and $_.LevelDisplayName -match 'Warning|Error|Critical' }
            @($errors).Count
            """;
        var result = await _runner.RunPowerShellAsync(script, 30000);
        return int.TryParse(result.Output.Trim(), out var value) ? value : 0;
    }
}
