using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Profiles;

public sealed class HealthProfileService
{
    public IReadOnlyList<AegisHealthProfile> LoadProfiles()
    {
        return
        [
            Profile(
                AegisHealthProfileKind.GamingStability,
                "Gaming Stability",
                "Prioritizes frame pacing, thermal safety, overlay conflicts, and reversible clean launch planning.",
                new Dictionary<string, double> { ["Gaming"] = 1.35, ["Stability"] = 1.2, ["Startup"] = 1.1 },
                ["Frame pacing", "GPU thermals", "Overlays", "Background apps", "Anti-cheat safety"],
                ["Preview clean launch", "Power plan checkpoint", "Overlay review"]),
            Profile(
                AegisHealthProfileKind.StreamingReadiness,
                "Streaming Readiness",
                "Balances gaming load with network, encoder, overlay, and audio stability.",
                new Dictionary<string, double> { ["Gaming"] = 1.2, ["Memory"] = 1.15, ["System Intelligence"] = 1.1 },
                ["Network stability", "GPU encoder", "Audio services", "Capture overlays"],
                ["Network diagnostics", "Overlay conflict review", "Thermal watch"]),
            Profile(
                AegisHealthProfileKind.DeveloperWorkstation,
                "Developer Workstation",
                "Keeps runtimes, containers, local services, and memory-heavy tools understandable without disabling them blindly.",
                new Dictionary<string, double> { ["Memory"] = 1.25, ["Repair"] = 1.15, ["Startup"] = 1.05 },
                ["Local services", "Runtimes", "Memory pressure", "Disk IO", "Update health"],
                ["Runtime inventory", "Service ownership mapping", "Startup grouping"]),
            Profile(
                AegisHealthProfileKind.OfficeWorkstation,
                "Office Workstation",
                "Prioritizes update health, startup responsiveness, browser stability, and low-risk recommendations.",
                new Dictionary<string, double> { ["Startup"] = 1.2, ["Repair"] = 1.2, ["Memory"] = 1.1 },
                ["Startup speed", "Updates", "Browser workload", "Security posture"],
                ["Safe fixes only", "Update repair workflow", "Browser memory review"]),
            Profile(
                AegisHealthProfileKind.LowEndHardware,
                "Low-End Hardware",
                "Prioritizes RAM pressure, disk contention, startup bloat, and lightweight maintenance.",
                new Dictionary<string, double> { ["Memory"] = 1.35, ["Startup"] = 1.3, ["System Intelligence"] = 1.15 },
                ["RAM savings", "Startup load", "Disk pressure", "Safe cleanup"],
                ["Delayed startup", "Browser sleeping tabs", "Known-safe cleanup preview"]),
            Profile(
                AegisHealthProfileKind.LaptopBattery,
                "Laptop Battery",
                "Prioritizes background load, battery wear, power throttling, and conservative profile changes.",
                new Dictionary<string, double> { ["Startup"] = 1.15, ["Memory"] = 1.1, ["Gaming"] = 0.85 },
                ["Battery wear", "Background activity", "Thermals", "Power profile safety"],
                ["Balanced power plan", "Background app review", "Thermal audit"])
        ];
    }

    public AegisHealthProfile DefaultProfile()
    {
        return LoadProfiles().First(profile => profile.Kind == AegisHealthProfileKind.GamingStability);
    }

    private static AegisHealthProfile Profile(
        AegisHealthProfileKind kind,
        string name,
        string description,
        IReadOnlyDictionary<string, double> weights,
        IReadOnlyList<string> focusAreas,
        IReadOnlyList<string> safeActions)
    {
        return new AegisHealthProfile(kind, name, description, weights, focusAreas, safeActions);
    }
}
