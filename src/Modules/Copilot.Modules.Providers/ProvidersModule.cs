using System.ClientModel;
using Copilot.Harness;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI;

[assembly: HarnessModule(typeof(Copilot.Modules.Providers.ProvidersModule), "providers", ModuleLayer.Foundation)]

namespace Copilot.Modules.Providers;

/// <summary>Module providers. P0: one OpenAI-compatible connection from configuration (BYOK in P1).</summary>
public sealed class ProvidersModule : IHarnessModule
{
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Providers:Default");
        var endpoint = section["Endpoint"] ?? "http://localhost:11434/v1";
        var model = section["Model"] ?? "tev1:0.8b";
        var apiKey = section["ApiKey"] ?? "none";
        var reasoning = section["ReasoningEffort"];
        services.AddSingleton<IChatClient>(sp =>
            new OpenAIClient(new ApiKeyCredential(apiKey), new OpenAIClientOptions { Endpoint = new Uri(endpoint) })
                .GetChatClient(model)
                .AsIChatClient()
                .AsBuilder()
                .Use(inner => reasoning is null ? inner : new ReasoningEffortChatClient(inner, reasoning))
                .Build(sp));
    }
}
