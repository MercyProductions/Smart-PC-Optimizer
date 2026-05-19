using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Workflows;

public sealed class DiagnosticWorkflowEngine
{
    public IReadOnlyList<AegisDiagnosticWorkflow> BuildWorkflows(IEnumerable<AegisRootCauseChain> chains, AegisHealthProfileKind profile)
    {
        var chainList = chains.ToList();
        var workflows = new List<AegisDiagnosticWorkflow>
        {
            BuildHighIdleCpuWorkflow(profile)
        };

        if (chainList.Any(chain => chain.Id.Contains("startup-disk", StringComparison.OrdinalIgnoreCase)))
        {
            workflows.Add(BuildStartupDiskWorkflow(profile));
        }

        if (chainList.Any(chain => chain.Id.Contains("browser-ram", StringComparison.OrdinalIgnoreCase)))
        {
            workflows.Add(BuildMemoryWorkflow(profile));
        }

        if (chainList.Any(chain => chain.Id.Contains("update-service", StringComparison.OrdinalIgnoreCase)))
        {
            workflows.Add(BuildWindowsUpdateWorkflow(profile));
        }

        if (chainList.Any(chain => chain.Id.Contains("driver-bsod", StringComparison.OrdinalIgnoreCase)))
        {
            workflows.Add(BuildDriverWorkflow(profile));
        }

        if (chainList.Any(chain => chain.Id.Contains("gaming-stutter", StringComparison.OrdinalIgnoreCase) || chain.Id.Contains("gpu-thermal", StringComparison.OrdinalIgnoreCase)))
        {
            workflows.Add(BuildGamingWorkflow(profile));
        }

        return workflows
            .OrderByDescending(workflow => workflow.ConfidenceScore)
            .ThenBy(workflow => workflow.Problem)
            .ToList();
    }

    private static AegisDiagnosticWorkflow BuildHighIdleCpuWorkflow(AegisHealthProfileKind profile)
    {
        return new AegisDiagnosticWorkflow(
            "workflow.high-idle-cpu",
            "High idle CPU usage",
            "Trace the load to its owner before suggesting a fix.",
            profile,
            [
                Step(1, "Identify offending process", "Find the process consistently above idle baseline.", "Performance counters and process sample", "Process owner is required before action.", "Show process path, publisher, and resource trend.", false, false),
                Step(2, "Check service ownership", "Determine whether the process belongs to a Windows service.", "Service Control Manager mapping", "Service owner explains why it starts.", "Recommend restart or repair only for the owning service.", false, true),
                Step(3, "Check startup origin", "See whether the process enters at sign-in.", "Registry Run keys and Startup folder", "Startup source determines reversibility.", "Offer disable or delayed launch preview, never delete.", false, true),
                Step(4, "Check scheduled task linkage", "Find recurring triggers that restart the process.", "Task Scheduler logon and idle triggers", "Scheduled trigger can explain recurrence.", "Disable only after confirmation and registry/task backup.", false, true),
                Step(5, "Check Event Viewer", "Look for crash loops or service failures.", "System and Application event logs", "Errors can reveal repair target.", "Suggest the narrow repair workflow for the owning component.", false, false),
                Step(6, "Check thermal impact", "Confirm whether CPU load is causing heat or throttling.", "Thermal telemetry and baseline", "Thermal pressure changes priority.", "Suggest cooling, profile adjustment, or workload review.", false, false)
            ],
            "Target the owner of the CPU load instead of applying broad cleanup.",
            82);
    }

    private static AegisDiagnosticWorkflow BuildStartupDiskWorkflow(AegisHealthProfileKind profile)
    {
        return new AegisDiagnosticWorkflow(
            "workflow.startup-disk-pressure",
            "Slow startup with disk pressure",
            "Group startup causes by source and expected benefit.",
            profile,
            [
                Step(1, "Measure startup timing", "Compare boot estimate with baseline.", "Startup telemetry", "Startup delay is correlated with disk activity.", "Prioritize entries with high impact and low usage.", false, false),
                Step(2, "Map launch sources", "Connect Run keys, Startup folder items, and logon tasks.", "Startup registry, folders, Task Scheduler", "Source controls rollback method.", "Create a checkpoint before disabling anything.", false, true),
                Step(3, "Classify publishers", "Separate Microsoft, security, driver, and third-party entries.", "Publisher and path metadata", "Critical and security entries stay protected.", "Only recommend third-party nonessential items.", false, false),
                Step(4, "Simulate delayed launch", "Estimate boot improvement before changes.", "Startup impact model", "Preview keeps the workflow reversible.", "Show before and after projection.", false, false)
            ],
            "Recommend delayed launch or disable only for confirmed nonessential entries.",
            86);
    }

    private static AegisDiagnosticWorkflow BuildMemoryWorkflow(AegisHealthProfileKind profile)
    {
        return new AegisDiagnosticWorkflow(
            "workflow.browser-memory-pressure",
            "High RAM pressure with browser load",
            "Inspect tabs, extensions, and browser startup before system changes.",
            profile,
            [
                Step(1, "Measure browser memory", "Confirm browser contribution to RAM pressure.", "Process memory sample", "Browser workload is the likely driver.", "Show top memory browser processes.", false, false),
                Step(2, "Check extension/startup behavior", "Find persistent browser background components.", "Startup entries and installed software", "Extensions or background mode may keep RAM high.", "Suggest browser setting review rather than service changes.", false, false),
                Step(3, "Compare idle baseline", "Detect whether memory use is abnormal for this PC.", "Performance baseline", "Baseline separates normal workload from leak risk.", "Create anomaly if RAM exceeds baseline.", false, false)
            ],
            "Suggest browser-specific fixes first and avoid unnecessary Windows service changes.",
            78);
    }

    private static AegisDiagnosticWorkflow BuildWindowsUpdateWorkflow(AegisHealthProfileKind profile)
    {
        return new AegisDiagnosticWorkflow(
            "workflow.windows-update-service-repair",
            "Failed updates with service health warnings",
            "Validate dependencies before clearing update cache.",
            profile,
            [
                Step(1, "Check service state", "Verify Windows Update, BITS, CryptSvc, and Installer health.", "Service Control Manager", "Dependency health determines next repair.", "Restart failed dependencies only with confirmation.", true, true),
                Step(2, "Read event evidence", "Collect update error codes and service crash events.", "Event Viewer", "Error code narrows repair path.", "Show exact error evidence in the report.", false, false),
                Step(3, "Run safe repair shortcuts", "Use SFC and DISM only when corruption indicators exist.", "Repair tools", "System file repair is justified by evidence.", "Require admin and show console output.", true, true),
                Step(4, "Verify update status", "Confirm services and update history after repair.", "Windows Update status", "Verification prevents blind success claims.", "Keep rollback and report artifacts.", false, false)
            ],
            "Repair update dependencies with evidence, then verify the result.",
            88);
    }

    private static AegisDiagnosticWorkflow BuildDriverWorkflow(AegisHealthProfileKind profile)
    {
        return new AegisDiagnosticWorkflow(
            "workflow.driver-bsod-stability",
            "Driver instability with BSOD indicators",
            "Trace crashes to driver class and vendor guidance without auto-downloading drivers.",
            profile,
            [
                Step(1, "Collect crash class", "Group BSOD indicators by driver and bugcheck hint.", "Event Viewer and reliability data", "Crash class shows whether display, storage, network, or security driver is involved.", "Show vendor-neutral guidance only.", false, false),
                Step(2, "Map driver to hardware", "Connect the driver to device inventory.", "System inventory graph", "Device mapping avoids wrong-driver advice.", "Recommend vendor diagnostics and restore point.", false, false),
                Step(3, "Check recent changes", "Look for recent updates or installs around crash time.", "Timeline events", "Change correlation can reveal root cause.", "Suggest rollback only when Windows already exposes rollback support.", false, true)
            ],
            "Treat driver instability as a safety issue, not a cleanup task.",
            84);
    }

    private static AegisDiagnosticWorkflow BuildGamingWorkflow(AegisHealthProfileKind profile)
    {
        return new AegisDiagnosticWorkflow(
            "workflow.gaming-stability-clean-launch",
            "Gaming instability or stutter",
            "Build a reversible clean launch plan from observed conflicts.",
            profile,
            [
                Step(1, "Map game session load", "Identify background apps, overlays, and launchers active during stutter.", "Process telemetry and installed software graph", "Background load can compete with games.", "Preview approved suppression list.", false, true),
                Step(2, "Check thermals", "Confirm GPU and CPU temperature against baselines.", "Thermal telemetry", "Heat changes the recommendation from app suppression to cooling guidance.", "Warn if thermal pressure is the primary risk.", false, false),
                Step(3, "Check security and anti-cheat conflicts", "Avoid suppressing protected or security-related components.", "Service and driver classification", "Protected components must remain untouched.", "Only suggest user-approved noncritical apps.", false, false),
                Step(4, "Create reversible profile switch", "Capture previous power plan and background app list.", "Recovery checkpoint", "Gaming mode must be reversible.", "Create rollback chain before applying profile.", false, true)
            ],
            "Use a targeted, reversible clean launch instead of a broad optimizer pass.",
            83);
    }

    private static AegisDiagnosticWorkflowStep Step(
        int order,
        string name,
        string purpose,
        string evidenceSource,
        string result,
        string suggestedAction,
        bool requiresElevation,
        bool requiresConfirmation)
    {
        return new AegisDiagnosticWorkflowStep(order, name, purpose, evidenceSource, result, suggestedAction, requiresElevation, requiresConfirmation);
    }
}
