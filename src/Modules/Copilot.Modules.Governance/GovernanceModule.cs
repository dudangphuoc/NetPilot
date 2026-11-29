using Copilot.Harness;
using Copilot.Modules.Governance.Generated;
using Copilot.Modules.Governance.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: HarnessModule(typeof(Copilot.Modules.Governance.GovernanceModule), "governance", ModuleLayer.Foundation)]

namespace Copilot.Modules.Governance;

public sealed class GovernanceModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(sp => new GovernanceReader(sp.GetRequiredService<IServiceScopeFactory>(), sp.GetService<IRunEnvironments>()));
        services.AddSingleton<IPolicyVersions>(sp => sp.GetRequiredService<GovernanceReader>());
        services.AddSingleton<AuditLog>();
        services.AddSingleton<IToolMiddleware, GovernanceToolMiddleware>();
        services.AddSingleton<IRunMiddleware, KillSwitchRunMiddleware>();
        services.AddGeneratedHandlers();
    }
}
