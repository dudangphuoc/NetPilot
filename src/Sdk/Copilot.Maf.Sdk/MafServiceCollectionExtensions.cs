using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Maf.Sdk;

/// <summary>services.AddCopilotMafAgent("support", ctx => ctx.ChatClient.AsAIAgent(…, tools: [.. ctx.Tools]),
/// ["ticket_*"]) — explicit registration, no assembly scanning (AOT).</summary>
public static class MafServiceCollectionExtensions
{
    public static IServiceCollection AddCopilotMafAgent(this IServiceCollection services, string key, Func<MafAgentContext, AIAgent> create, string[] tools,
        int version = 1, string? name = null) =>
        services.AddSingleton(new MafAgentRegistration(key, version, name ?? key, tools, create));
}
