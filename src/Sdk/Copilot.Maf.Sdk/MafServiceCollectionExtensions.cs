using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Maf.Sdk;

public static class MafServiceCollectionExtensions
{
    public static IServiceCollection AddCopilotMafAgent(this IServiceCollection services, string key, Func<MafAgentContext, AIAgent> create, string[] tools,
        int version = 1, string? name = null) =>
        services.AddSingleton(new MafAgentRegistration(key, version, name ?? key, tools, create));
}
