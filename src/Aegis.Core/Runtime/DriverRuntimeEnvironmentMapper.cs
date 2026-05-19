using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Runtime;

public sealed class DriverRuntimeEnvironmentMapper
{
    public IReadOnlyList<AegisRuntimeEnvironmentItem> Map(IReadOnlyDictionary<string, double> signals)
    {
        var items = new List<AegisRuntimeEnvironmentItem>
        {
            Item("runtime.os", AegisRuntimeKind.RuntimeLibrary, "Windows Runtime Environment", Environment.OSVersion.VersionString, "Detected", "Local OS version reported by .NET runtime.", "Use Windows Update status for patch readiness."),
            Item("runtime.dotnet", AegisRuntimeKind.DotNet, ".NET Runtime", Environment.Version.ToString(), "Detected", ".NET runtime used by Aegis.", "Install app-specific .NET runtimes only when a launch blocker reports one."),
            Item("runtime.directx", AegisRuntimeKind.DirectX, "DirectX", Value(signals, "DirectXLevel") > 0 ? $"Feature level {Value(signals, "DirectXLevel"):0.#}" : "Unknown", Value(signals, "DirectXLevel") > 0 ? "Detected" : "Needs Inventory", "DirectX feature level requires graphics inventory for precision.", "Use System Inventory before gaming readiness conclusions."),
            Item("runtime.vulkan", AegisRuntimeKind.Vulkan, "Vulkan", Value(signals, "VulkanSupport") > 0 ? "Supported" : "Unknown", Value(signals, "VulkanSupport") > 0 ? "Detected" : "Needs Inventory", "Vulkan support is advisory until GPU API inventory is populated.", "Do not install runtime packages automatically."),
            Item("runtime.opengl", AegisRuntimeKind.OpenGl, "OpenGL", Value(signals, "OpenGlSupport") > 0 ? "Supported" : "Unknown", Value(signals, "OpenGlSupport") > 0 ? "Detected" : "Needs Inventory", "OpenGL support is advisory until GPU API inventory is populated.", "Use vendor control panel or app diagnostics for exact support."),
            Item("runtime.vcpp", AegisRuntimeKind.VisualCpp, "Visual C++ Redistributables", Value(signals, "VisualCppRuntimeCount") > 0 ? $"{Value(signals, "VisualCppRuntimeCount"):0} packages observed" : "Unknown", Value(signals, "VisualCppRuntimeCount") > 0 ? "Detected" : "Needs Inventory", "Runtime count can help troubleshoot game/dev launch blockers.", "Aegis should recommend official installers only when an app reports a missing runtime."),
            Item("runtime.gpu-api", AegisRuntimeKind.GpuApi, "GPU API Surface", Value(signals, "GpuApiWarningCount") > 0 ? "Warnings present" : "Ready for mapping", Value(signals, "GpuApiWarningCount") > 0 ? "Warning" : "Advisory", "GPU API mapping supports gaming and development readiness.", "Review driver guidance before changing graphics stack."),
            Item("runtime.drivers", AegisRuntimeKind.Driver, "Driver State", Value(signals, "DriverWarningCount") > 0 ? $"{Value(signals, "DriverWarningCount"):0} warnings" : "No warning signals", Value(signals, "DriverWarningCount") > 0 ? "Warning" : "Healthy", "Driver warning count comes from local diagnostics.", "Use vendor diagnostics. Aegis does not auto-download drivers.")
        };

        return items.OrderBy(item => item.Kind).ThenBy(item => item.Name).ToList();
    }

    private static AegisRuntimeEnvironmentItem Item(string id, AegisRuntimeKind kind, string name, string version, string status, string evidence, string guidance)
    {
        return new AegisRuntimeEnvironmentItem(id, kind, name, version, status, evidence, guidance);
    }

    private static double Value(IReadOnlyDictionary<string, double> signals, string metric)
    {
        return signals.TryGetValue(metric, out var value) ? value : 0;
    }
}
