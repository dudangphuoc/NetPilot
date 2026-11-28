using Copilot.Harness;
using Copilot.Modules.Providers.Connections;
using Copilot.Modules.Providers.Decisions;
using Copilot.Modules.Providers.Generated;
using Copilot.Modules.Providers.Runtime;
using Copilot.Security;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

[assembly: HarnessModule(typeof(Copilot.Modules.Providers.ProvidersModule), "providers", ModuleLayer.Foundation)]

namespace Copilot.Modules.Providers;

/// <summary>Module providers (H03): BYOK connections with an owner, SecretBox, key resolution, fallback, circuit,
/// RPM quota, usage; chat (OpenAI-compatible + Anthropic) and decision (TypeSafe) protocols, tool `decide`.</summary>
public sealed class ProvidersModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(SecretBox.Parse(configuration["Security:SecretKeys"]));
        services.TryAddSingleton(new ProviderHttp(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }));
        services.AddSingleton<CircuitBreaker>();
        services.AddSingleton<RateGate>();
        services.AddSingleton<UsageRecorder>();
        services.AddSingleton<ConnectionResolver>();
        services.AddSingleton<ChatClientFactory>();
        services.AddSingleton<IChatClient>(sp => new ByokChatClient(sp.GetRequiredService<ConnectionResolver>(), sp.GetRequiredService<ChatClientFactory>(),
            sp.GetRequiredService<CircuitBreaker>(), sp.GetRequiredService<RateGate>(), sp.GetRequiredService<UsageRecorder>(), Default(sp, configuration)));
        services.AddSingleton(new DecisionSettings(double.TryParse(configuration["Providers:Decision:CharsPerToken"], System.Globalization.CultureInfo.InvariantCulture, out var cpt) ? cpt : 2.5));
        services.AddSingleton<IDecisionService, DecisionService>();
        services.AddSingleton<AITool>(sp => new DecideTool(sp.GetRequiredService<IDecisionService>()));
        services.AddScoped<ConnectionAccess>();
        AddConnectors(services, configuration);
        services.AddGeneratedHandlers();
    }

    /// <summary>Account connectors (C-36): GitHub device flow always (the UI shows whether it is available), the sidecar
    /// client only when Connectors:Copilot:Url is set; scenarios register their own IConnectorClient first.</summary>
    private static void AddConnectors(IServiceCollection services, IConfiguration configuration)
    {
        var options = Connectors.GitHubOptions.From(configuration);
        services.TryAddSingleton(options);
        services.AddSingleton<Connectors.GitHubDeviceFlow>();
        services.AddSingleton<Connectors.GitHubTokenSource>();
        if (options.SidecarUrl is { } url) services.TryAddSingleton<Connectors.IConnectorClient>(_ => new Connectors.GrpcConnectorClient(url, options.SidecarToken));
    }

    /// <summary>Instance default from configuration (Providers:Default), used only when the database has no
    /// connection the caller may use — the dev / hello-harness path.</summary>
    private static IChatClient? Default(IServiceProvider sp, IConfiguration configuration)
    {
        var section = configuration.GetSection("Providers:Default");
        if (section["Endpoint"] is not { Length: > 0 } endpoint) return null;
        var client = sp.GetRequiredService<ChatClientFactory>().OpenAi(endpoint, section["ApiKey"] ?? "none", section["Model"] ?? "default");
        return section["ReasoningEffort"] is { } effort ? new ReasoningEffortChatClient(client, effort, section["Model"] ?? "") : client;
    }
}
