using AegisSmartOptimizer.Core.Engine;
using AegisSmartOptimizer.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateDefaultBuilder(args)
    .UseWindowsService(options => options.ServiceName = "Aegis Core Service")
    .ConfigureServices(services =>
    {
        services.AddSingleton(_ =>
        {
            var root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Aegis",
                "SmartOptimizer");
            return AegisOperationsOrchestrator.CreateDefault(root);
        });
        services.AddHostedService<AegisCoreWorker>();
    });

await builder.Build().RunAsync();
