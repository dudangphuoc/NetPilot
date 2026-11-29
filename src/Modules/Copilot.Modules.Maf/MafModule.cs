using Copilot.Harness;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Maf.MafModule), "maf", ModuleLayer.Foundation)]

namespace Copilot.Modules.Maf;

public sealed class MafModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<MafRegistry>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<MafLoop>(sp));
        services.AddSingleton<IAgentEngine>(sp => ActivatorUtilities.CreateInstance<MafEngine>(sp));
        services.AddSingleton<Remote.RunnerCallbacks>();
        services.AddSingleton<Remote.PluginHostCore>();
        if (configuration["Maf:Runner:Url"] is { Length: > 0 } url)
        {
            services.AddSingleton<Remote.IMafRunnerClient>(_ => new Remote.GrpcMafRunnerClient(new Uri(url), configuration["Maf:Runner:Token"] ?? ""));
            services.AddHostedService<Remote.RunnerAgentLoader>();
        }
    }
}
