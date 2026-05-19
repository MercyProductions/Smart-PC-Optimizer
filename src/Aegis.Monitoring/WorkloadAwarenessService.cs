using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Monitoring;

public sealed class WorkloadAwarenessService
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public WorkloadAwarenessService(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string WorkloadFile => Path.Combine(_paths.Analysis, "workload-awareness.json");

    public async Task<IReadOnlyList<AegisWorkloadSignal>> DetectAsync(
        IReadOnlyDictionary<string, double> signals,
        CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var workloads = new List<AegisWorkloadSignal>();
        var pressure = Pressure(signals);

        if (Value(signals, "OnBattery") > 0)
        {
            workloads.Add(Signal(AegisWorkloadKind.BatterySaving, "Battery-saving mode", "Power source indicates battery operation.", true, pressure, "Use sparse polling and batch writes.", "Delay maintenance until plugged in."));
        }

        if (Value(signals, "GamingStutterEvents") > 0 || Value(signals, "OverlayConflictCount") > 0)
        {
            workloads.Add(Signal(AegisWorkloadKind.Gaming, "Gaming or launcher activity", "Overlay or stutter signals are present.", true, pressure, "Keep monitoring lightweight and latency-aware.", "Pause cleanup and deep diagnostics until the session ends."));
        }

        if (Value(signals, "StreamingProcessCount") > 0 || Value(signals, "NetworkUploadMbps") > 8)
        {
            workloads.Add(Signal(AegisWorkloadKind.Streaming, "Streaming workload", "Sustained upload or streaming process signals are present.", true, pressure, "Prioritize network stability and avoid disk-heavy scans.", "Use reminders instead of live cleanup."));
        }

        if (Value(signals, "VideoEditorProcessCount") > 0 || Value(signals, "RenderingProcessCount") > 0)
        {
            workloads.Add(Signal(AegisWorkloadKind.VideoEditing, "Editing or rendering workload", "Rendering/editor process signals are present.", true, pressure, "Throttle sampling during export windows.", "Queue maintenance for overnight."));
        }

        if (Value(signals, "DeveloperToolProcessCount") > 0 || Value(signals, "VirtualMachineProcessCount") > 0)
        {
            var kind = Value(signals, "VirtualMachineProcessCount") > 0 ? AegisWorkloadKind.VirtualMachine : AegisWorkloadKind.Development;
            workloads.Add(Signal(kind, kind == AegisWorkloadKind.VirtualMachine ? "Virtual machine workload" : "Development workload", "Developer or virtualization process signals are present.", true, pressure, "Avoid interrupting build, debug, or VM disk activity.", "Delay deep scans and prefer passive recommendations."));
        }

        if (workloads.Count == 0 && Value(signals, "CpuUsagePercent") < 20 && Value(signals, "RamUsagePercent") < 65 && Value(signals, "BackgroundProcessCount") < 110)
        {
            workloads.Add(Signal(AegisWorkloadKind.Idle, "Idle window", "Low CPU, memory, and process pressure indicate a safe maintenance window.", true, pressure, "Normal low-overhead polling is acceptable.", "Safe scans can be queued now."));
        }

        if (workloads.Count == 0)
        {
            workloads.Add(Signal(AegisWorkloadKind.Unknown, "Mixed workload", "No specific workload category reached confidence threshold.", false, pressure, "Use conservative polling.", "Do not start disruptive maintenance without confirmation."));
        }

        await _store.WriteAsync(WorkloadFile, workloads, cancellationToken);
        return workloads;
    }

    private static AegisWorkloadSignal Signal(
        AegisWorkloadKind kind,
        string name,
        string evidence,
        bool active,
        int pressure,
        string monitoring,
        string guidance)
    {
        return new AegisWorkloadSignal(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, kind, name, evidence, active, pressure, monitoring, guidance);
    }

    private static int Pressure(IReadOnlyDictionary<string, double> signals)
    {
        var load = Math.Max(Value(signals, "CpuUsagePercent"), Value(signals, "RamUsagePercent"));
        var disk = 100 - Value(signals, "DiskFreePercent");
        return (int)Math.Clamp(Math.Round(Math.Max(load, disk)), 0, 100);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
