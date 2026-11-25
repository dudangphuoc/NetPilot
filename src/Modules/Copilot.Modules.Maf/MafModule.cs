using Copilot.Harness;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Maf.MafModule), "maf", ModuleLayer.Foundation)]

namespace Copilot.Modules.Maf;

/// <summary>Module maf (H14, C-19): MAF agents registered with Copilot.Maf.Sdk run in-process through Copilot's run
/// model; the engine routes them, everything else goes to AgentLoop.</summary>
public sealed class MafModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<MafRegistry>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<MafLoop>(sp));
        services.AddSingleton<IAgentEngine>(sp => ActivatorUtilities.CreateInstance<MafEngine>(sp));
    }
}
