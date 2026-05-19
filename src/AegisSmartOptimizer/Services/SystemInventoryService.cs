using System.Text.Json;
using AegisSmartOptimizer.Models;

namespace AegisSmartOptimizer.Services;

public sealed class SystemInventoryService
{
    private readonly ProcessRunner _runner;

    public SystemInventoryService(ProcessRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<InventoryItem>> BuildAsync()
    {
        var items = new List<InventoryItem>();
        items.AddRange(await QueryCimAsync("CPU", "Win32_Processor", "Name", "Manufacturer", "NumberOfCores"));
        items.AddRange(await QueryCimAsync("GPU", "Win32_VideoController", "Name", "AdapterCompatibility", "DriverVersion"));
        items.AddRange(await QueryCimAsync("RAM", "Win32_PhysicalMemory", "PartNumber", "Manufacturer", "Capacity"));
        items.AddRange(await QueryCimAsync("Motherboard", "Win32_BaseBoard", "Product", "Manufacturer", "SerialNumber"));
        items.AddRange(await QueryCimAsync("BIOS", "Win32_BIOS", "Name", "Manufacturer", "SMBIOSBIOSVersion"));
        items.AddRange(await QueryCimAsync("Storage", "Win32_DiskDrive", "Model", "Manufacturer", "Status"));
        items.AddRange(await QueryCimAsync("Drivers", "Win32_PnPSignedDriver", "DeviceName", "DriverProviderName", "DriverVersion", 80));
        items.AddRange(await QueryInstalledAppsAsync());
        items.AddRange(await QueryRuntimeLibrariesAsync());
        items.Add(await QueryGraphicsApiAsync("DirectX", "dxdiag availability", "Use dxdiag for full feature-level validation."));
        items.Add(await QueryGraphicsApiAsync("Vulkan/OpenGL", "driver-dependent", "Use GPU vendor tools for detailed support matrix."));
        return items;
    }

    private async Task<IEnumerable<InventoryItem>> QueryCimAsync(string category, string className, string nameProperty, string vendorProperty, string versionProperty, int take = 40)
    {
        var script = $"Get-CimInstance {className} -ErrorAction SilentlyContinue | Select-Object -First {take} {nameProperty},{vendorProperty},{versionProperty},Status | ConvertTo-Json -Depth 3";
        var result = await _runner.RunPowerShellAsync(script, 60000);
        return ParseItems(category, result.Output, nameProperty, vendorProperty, versionProperty);
    }

    private static IEnumerable<InventoryItem> ParseItems(string category, string output, string nameProperty, string vendorProperty, string versionProperty)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(output);
            var elements = document.RootElement.ValueKind == JsonValueKind.Array
                ? document.RootElement.EnumerateArray().ToList()
                : new List<JsonElement> { document.RootElement };
            return elements.Select(item => new InventoryItem
            {
                Category = category,
                Name = Get(item, nameProperty),
                Vendor = Get(item, vendorProperty),
                Version = Get(item, versionProperty),
                Status = Get(item, "Status"),
                Detail = $"{vendorProperty}: {Get(item, vendorProperty)}"
            }).Where(i => !string.IsNullOrWhiteSpace(i.Name)).ToList();
        }
        catch
        {
            return [];
        }
    }

    private async Task<IEnumerable<InventoryItem>> QueryInstalledAppsAsync()
    {
        const string script = """
            $paths = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*','HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*','HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
            Get-ItemProperty $paths -ErrorAction SilentlyContinue |
              Where-Object DisplayName |
              Select-Object -First 120 DisplayName,Publisher,DisplayVersion |
              ConvertTo-Json -Depth 2
            """;
        var result = await _runner.RunPowerShellAsync(script, 60000);
        return ParseItems("Installed applications", result.Output, "DisplayName", "Publisher", "DisplayVersion");
    }

    private async Task<IEnumerable<InventoryItem>> QueryRuntimeLibrariesAsync()
    {
        var items = new List<InventoryItem>();
        var dotnet = await _runner.RunAsync("dotnet.exe", "--list-runtimes", 30000);
        foreach (var line in dotnet.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Take(40))
        {
            items.Add(new InventoryItem { Category = ".NET runtimes", Name = line, Status = "Detected" });
        }

        const string vcScript = """
            $keys = 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64','HKLM:\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes\x64'
            foreach ($key in $keys) { if (Test-Path $key) { Get-ItemProperty $key | Select-Object Version,Installed | ConvertTo-Json } }
            """;
        var vc = await _runner.RunPowerShellAsync(vcScript, 30000);
        items.Add(new InventoryItem { Category = "Visual C++ runtimes", Name = "Microsoft Visual C++ 2015-2022", Detail = vc.Output.Trim(), Status = string.IsNullOrWhiteSpace(vc.Output) ? "Not detected" : "Detected" });
        return items;
    }

    private static Task<InventoryItem> QueryGraphicsApiAsync(string name, string version, string detail)
    {
        return Task.FromResult(new InventoryItem { Category = "Graphics APIs", Name = name, Version = version, Detail = detail, Status = "Guidance" });
    }

    private static string Get(JsonElement item, string property)
    {
        return item.TryGetProperty(property, out var value) ? value.ToString() : string.Empty;
    }
}
