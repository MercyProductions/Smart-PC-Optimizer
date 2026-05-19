namespace Aegis.Shared.Storage;

public sealed class AegisPaths
{
    public AegisPaths(string? root = null)
    {
        Root = string.IsNullOrWhiteSpace(root)
            ? Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Aegis")
            : root;
    }

    public string Root { get; }
    public string Platform => Path.Combine(Root, "Platform");
    public string Modules => Path.Combine(Platform, "Modules");
    public string Telemetry => Path.Combine(Platform, "Telemetry");
    public string Reports => Path.Combine(Platform, "Reports");
    public string Marketplace => Path.Combine(Platform, "Marketplace");
    public string Scheduler => Path.Combine(Platform, "Scheduler");
    public string Settings => Path.Combine(Platform, "Settings");
    public string Rescue => Path.Combine(Platform, "Rescue");
    public string Intelligence => Path.Combine(Platform, "Intelligence");
    public string Events => Path.Combine(Platform, "Events");
    public string Recovery => Path.Combine(Platform, "Recovery");
    public string Visualizations => Path.Combine(Platform, "Visualizations");
    public string Reliability => Path.Combine(Platform, "Reliability");
    public string Automation => Path.Combine(Platform, "Automation");
    public string DiagnosticBundles => Path.Combine(Platform, "DiagnosticBundles");
    public string Devices => Path.Combine(Platform, "Devices");
    public string Maintenance => Path.Combine(Platform, "Maintenance");
    public string Runtime => Path.Combine(Platform, "Runtime");
    public string Notifications => Path.Combine(Platform, "Notifications");
    public string Snapshots => Path.Combine(Platform, "Snapshots");
    public string Learning => Path.Combine(Platform, "Learning");
    public string PluginSdk => Path.Combine(Platform, "PluginSdk");
    public string CommandCenter => Path.Combine(Platform, "CommandCenter");
    public string DeviceModel => Path.Combine(Platform, "DeviceModel");
    public string Analysis => Path.Combine(Platform, "Analysis");
    public string Insights => Path.Combine(Platform, "Insights");
    public string Stability => Path.Combine(Platform, "Stability");
    public string Environment => Path.Combine(Platform, "Environment");
    public string Technician => Path.Combine(Platform, "Technician");
    public string Data => Path.Combine(Platform, "Data");
    public string Architecture => Path.Combine(Platform, "Architecture");
    public string Release => Path.Combine(Platform, "Release");
    public string Tests => Path.Combine(Platform, "Tests");

    public void Ensure()
    {
        Directory.CreateDirectory(Platform);
        Directory.CreateDirectory(Modules);
        Directory.CreateDirectory(Telemetry);
        Directory.CreateDirectory(Reports);
        Directory.CreateDirectory(Marketplace);
        Directory.CreateDirectory(Scheduler);
        Directory.CreateDirectory(Settings);
        Directory.CreateDirectory(Rescue);
        Directory.CreateDirectory(Intelligence);
        Directory.CreateDirectory(Events);
        Directory.CreateDirectory(Recovery);
        Directory.CreateDirectory(Visualizations);
        Directory.CreateDirectory(Reliability);
        Directory.CreateDirectory(Automation);
        Directory.CreateDirectory(DiagnosticBundles);
        Directory.CreateDirectory(Devices);
        Directory.CreateDirectory(Maintenance);
        Directory.CreateDirectory(Runtime);
        Directory.CreateDirectory(Notifications);
        Directory.CreateDirectory(Snapshots);
        Directory.CreateDirectory(Learning);
        Directory.CreateDirectory(PluginSdk);
        Directory.CreateDirectory(CommandCenter);
        Directory.CreateDirectory(DeviceModel);
        Directory.CreateDirectory(Analysis);
        Directory.CreateDirectory(Insights);
        Directory.CreateDirectory(Stability);
        Directory.CreateDirectory(Environment);
        Directory.CreateDirectory(Technician);
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Architecture);
        Directory.CreateDirectory(Release);
        Directory.CreateDirectory(Tests);
    }
}
