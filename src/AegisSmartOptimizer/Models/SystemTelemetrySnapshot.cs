using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class SystemTelemetrySnapshot
{
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public double CpuUsagePercent { get; init; }
    public double RamUsagePercent { get; init; }
    public long RamUsedBytes { get; init; }
    public long RamTotalBytes { get; init; }
    public double DiskReadBytesPerSecond { get; init; }
    public double DiskWriteBytesPerSecond { get; init; }
    public double GpuUsagePercent { get; init; }
    public double? GpuTemperatureCelsius { get; init; }
    public double? CpuTemperatureCelsius { get; init; }
    public double? FanRpm { get; init; }
    public double NetworkBytesPerSecond { get; init; }
    public int ProcessSpikeCount { get; init; }
    public int ServiceFailureCount { get; init; }
    public int DiskHealthWarningCount { get; init; }

    public string RamUsedDisplay => Formatters.FormatBytes(RamUsedBytes);
    public string RamTotalDisplay => Formatters.FormatBytes(RamTotalBytes);
    public string DiskActivityDisplay => $"{Formatters.FormatBytes((long)DiskReadBytesPerSecond)}/s read, {Formatters.FormatBytes((long)DiskWriteBytesPerSecond)}/s write";
    public string NetworkDisplay => $"{Formatters.FormatBytes((long)NetworkBytesPerSecond)}/s";
    public string CpuTempDisplay => CpuTemperatureCelsius is null ? "Unavailable" : $"{CpuTemperatureCelsius:0.#} C";
    public string GpuTempDisplay => GpuTemperatureCelsius is null ? "Unavailable" : $"{GpuTemperatureCelsius:0.#} C";
    public string FanDisplay => FanRpm is null ? "Unavailable" : $"{FanRpm:0} RPM";
}
