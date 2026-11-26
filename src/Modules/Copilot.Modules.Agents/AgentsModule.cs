using Copilot.Harness;
using Copilot.Modules.Agents.Catalog;
using Copilot.Modules.Agents.Generated;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

[assembly: HarnessModule(typeof(Copilot.Modules.Agents.AgentsModule), "agents", ModuleLayer.Foundation)]

namespace Copilot.Modules.Agents;

/// <summary>Module agents (H06): versioned manifests (draft → published) and prompt templates per workspace; the
/// database-backed IAgentCatalog (built-in code agents as fallback).</summary>
public sealed class AgentsModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<ITemplateRenderer, TemplateRenderer>();
        services.AddSingleton<IAgentCatalog, DbAgentCatalog>();
        services.AddSingleton<Environments.DbRunEnvironments>();
        services.AddSingleton<IRunEnvironments>(sp => sp.GetRequiredService<Environments.DbRunEnvironments>());
        services.AddGeneratedHandlers();
    }
}
